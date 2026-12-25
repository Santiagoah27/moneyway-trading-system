"""Paired analysis of conditional research ledgers. No acquisition or raw quote access."""
import argparse
import csv
import io
import json
from collections import defaultdict
from datetime import datetime, timedelta
from decimal import Decimal as D, localcontext
from statistics import median

from tools.research.seal_nasdaq_profit_protection import (
    BASE, DIR, digest, encoded, prior_rows, require,
)

SCOPE = "7938cde42bf67712f5113f554503e6c4873376314302b6904efe4ab7b87f2f2d"
WINDOWS = {"AuditedWindow": "1100", "Research": "1130"}
SPLITS = {"D25": D(".25"), "D50": D(".50"), "D75": D(".75")}
CONVERSIONS = {"2024-05-17", "2024-10-22", "2025-03-17", "2025-03-25", "2025-06-27",
               "2025-10-08", "2025-10-17"}


def decode(raw):
    return json.loads(raw, parse_float=D)


def sessions(plan, mode):
    if mode == "development":
        left, right = [(BASE / f"development-{i}.json").read_bytes() for i in (1, 2)]
        rows = decode(left)
        require(left == right and len(rows) == 75 and len({r["day"] for r in rows}) == 75
                and all(r["approval"] == "Development" for r in rows), "Development replay mismatch")
        yield from rows
        return
    if mode == "p1":
        output = BASE / "results"
        summary = decode((output / "summary/complete.json").read_bytes())
        approval = digest((BASE / "owner-approval.json").read_bytes())
        require(summary["scope"] == SCOPE and summary["approval"]["recordSha256"] == approval
                and summary["passes"] == 2 and len(summary["hashes"]) == 583, "P1 binding")
        previous = {}
    for i, pin in enumerate(plan["sessions"]):
        day, group = pin["day"], pin["cohort"]
        controls = prior_rows(group, day)
        require(digest(controls) == pin["rowsSha256"], day)
        if mode == "archive":
            yield {"day": day, "controls": decode(controls)}
            continue
        one, two = [(output / group / f"pass-{n}/session-{day}.json").read_bytes() for n in (1, 2)]
        data = decode(one)
        record = data["session"]
        require(one == two and digest(one.split(b',"session":', 1)[1][:-1]) == data["hash"] == summary["hashes"][i]
                and record["day"] == day and record["cohort"] == group and record["approval"] == approval
                and record["previous"] == previous.get(group) and record["controls"] == decode(controls), day)
        previous[group] = data["hash"]
        yield record


def outcome(row):
    return row["source"]["slot"]["outcome"] or {}


def identity(row):
    source = row["source"]
    slot = source["slot"]
    return (source["packet"], slot["reserved"], tuple(slot["keys"]), slot["convergence"],
            *(outcome(row).get(k) for k in ("realignmentId", "direction", "entryUtc", "entryPrice",
                                           "stopPivotId", "stop", "entryEvidenceCloseUtc")))


def classify(first, last):
    a, b = outcome(first), outcome(last)
    if not last["source"]["opened"]:
        require(not first["source"]["opened"], "Unexpected A-only entry")
        return "None"
    if not first["source"]["opened"]:
        return "BOnly"
    require(identity(first) == identity(last), "Different A/B entry")
    if None in (a["grossR"], b["grossR"]):
        return "Censored"
    if a["grossR"] < 0 and b["grossR"] < 0:
        return "BothLoss"
    if a["target"] == b["target"]:
        return "SameWin"
    if a["grossR"] > 0 and b["grossR"] < 0:
        return "Conversion"
    require(b["grossR"] > a["grossR"] > 0, "Unexpected exit combination")
    return "Extension"


def realization(near, far, fraction):
    if near is None or far is None:
        return None
    return fraction * near + (1 - fraction) * far


def minutes(start, end):
    return None if not end else int((datetime.fromisoformat(end) - datetime.fromisoformat(start)).total_seconds() / 60)


def local(value):
    return (datetime.fromisoformat(value) - timedelta(hours=5)).strftime("%H:%M") if value else None


def compare_engine(base, arm):
    left, right = base["source"]["opened"], arm["source"]["opened"]
    if not (left and right):
        return "V4Only" if left else "V5Only" if right else "Neither"
    if identity(base) != identity(arm):
        return "DifferentEntry"
    return "SameTarget" if outcome(base)["target"] == outcome(arm)["target"] else "DifferentTarget"


def closed_sum(values):
    actual = [x for x in values if x is not None]
    return sum(actual, D(0)) if actual else None


def metrics(rows):
    positions = [r for r in rows if r["opened"]]
    realized = [r["r"] for r in positions if r["r"] is not None]
    gains = [r for r in realized if r > 0]
    losses = [r for r in realized if r < 0]
    total = closed_sum(realized)
    equity = peak = worst = D(0)
    streak = longest = 0
    for row in positions:
        r = row["r"]
        streak = streak + 1 if r is not None and r < 0 else 0
        longest = max(longest, streak)
        if r is not None:
            equity += r
            peak = max(peak, equity)
            worst = max(worst, peak - equity)
    complete = [r for r in rows if r["covered"] and (not r["opened"] or r["r"] is not None)]
    n = len(realized)
    count = len(positions)
    observed = sum(r["covered"] for r in rows)
    mean = total / n if n else None
    best = max(realized) if n else None
    deviation = (sum((r - mean) ** 2 for r in realized) / (n - 1)).sqrt() if n > 1 else None
    return dict(sessions=len(rows), covered=observed, candidates=sum(r["candidates"] for r in rows),
                positions=count, frequency=D(count) / observed if observed else None, wins=len(gains),
                losses=len(losses), flat=realized.count(0), incomplete=count - n,
                ambiguous=sum(r["ambiguous"] for r in positions), grossR=total, meanR=mean,
                observedSessions=len(complete), perSessionR=total / len(complete) if n else None,
                pf=sum(gains, D(0)) / abs(sum(losses)) if losses else None, maxDrawdown=worst if n else None,
                longestLosses=longest, bestR=best, withoutBestR=total - best if n > 1 else None,
                bestShareOfWins=max(gains) / sum(gains) if gains else None,
                partialCount=sum(r["partial"] is not None for r in positions),
                realizedPartial=closed_sum(r["partial"] for r in positions),
                costCapacityR=mean if n and mean > 0 else None, netR=None, sampleSdR=deviation,
                descriptiveSE=deviation / D(n).sqrt() if deviation is not None else None)

def series(rows, selected, mode, tables):
    by_arm = defaultdict(list)
    paired = defaultdict(list)
    engine = defaultdict(list)
    for record in rows:
        day = record["day"]
        window = WINDOWS[selected]
        controls = [r for r in record["controls"] if r["source"]["window"] == selected]
        v4, a, b = controls
        category = classify(a, b)
        key = dict(window=window, day=day)
        trace = None if mode == "archive" else next(w for w in record["windows"] if w["window"] == selected)
        audit = trace and trace["management"]
        if trace:
            require(bool(audit) == b["source"]["opened"] and bool(trace["incident"]) == (category == "BOnly"), day)
        aa, bb = outcome(a), outcome(b)
        ar, br = aa.get("grossR"), bb.get("grossR")
        pair = category not in ("None", "BOnly")
        eligible = pair and aa["target"] != bb["target"]
        results = {}
        for label, row in zip(("V4", "A1", "A2"), controls):
            x = outcome(row)
            r = x.get("grossR")
            results[label] = (row, r, None, x.get("status") == "Unresolved")
            if row["source"]["opened"]:
                path = row["path"]
                tables["paths"].append(dict(**key, arm=label, category=category if label != "V4" else "External",
                    key=row["key"], direction=x["direction"], trigger=row["trigger"], entry=local(x["entryUtc"]),
                    through=local(path["through"]), minutes=path["minutes"], state=x["status"], r=r,
                    risk=row["source"]["priceRisk"], reward=abs(x["target"] - x["entryPrice"]) / row["source"]["priceRisk"],
                    mfeR=path["mfeR"], maeR=path["maeR"], mfeEnvelopeR=path["mfeEnvelope"] / row["source"]["priceRisk"],
                    maeEnvelopeR=path["maeEnvelope"] / row["source"]["priceRisk"], reason=x["reason"]))
        for label, f in SPLITS.items():
            partial = f * ar if eligible and aa["status"] == "TakeProfit" else None
            results[label] = (b, realization(ar, br, f) if eligible else br, partial,
                              (eligible and aa["status"] == "Unresolved") or bb.get("status") == "Unresolved")
        if trace:
            for label in ("B1", "B2", "C", "D+B1", "D+B2"):
                results[label] = (b, None, None, False)
        if audit:
            c = audit["context"]
            require(audit["risk"] == b["source"]["priceRisk"] and audit["key"] == b["key"] and
                    audit["entry"] == bb["entryUtc"] and audit["netR"] is None and
                    not (audit["brokerExecution"] or audit["canonicalAdmissionPermitted"]), day)
            tables["context"].append(dict(**key, category=category, entry=local(audit["entry"]), side=c["side"],
                signal=local(c["signal"]), h4=c["h4"], trigger=c["trigger"], liquidity=c["liquidity"],
                continuation=bool(c["continuation"]), stopAge=minutes(c["stopConfirmed"], c["signal"]),
                plannedA=c["rewardA"], plannedB=c["rewardB"], separation=c["separation"],
                distanceA=abs(audit["a"] - audit["price"]) if pair else None, distanceB=abs(audit["b"] - audit["price"]),
                barriers=len(c["barriers"]), localM5=len(c["betweenM5"]), choice=c["selection"],
                applied=c["selection"] if eligible else "B", hitA=local(audit["hitA"]), hitB=local(audit["hitB"]),
                simultaneous=audit["sameMinute"], returnToEntry=local(audit["firstReturn"]),
                postAMinR=audit["worstAfterAInR"], advancing=audit["newExtremes"], opposing=audit["opposingBodies"],
                m5Gap=local(audit["missingM5"]), marks=len(audit["structure"]),
                protectiveMarks=sum(m["supportsEntry"] for m in audit["structure"])))
            for mark in audit["structure"]:
                if mark["extensions"] or mark["confirmed"] == mark["at"]:
                    tables["pivots"].append(dict(**key, category=category, observed=local(mark["at"]),
                        active=mark["pivot"], confirmed=local(mark["confirmed"]), protective=mark["supportsEntry"],
                        extensions=",".join(mark["extensions"]) or None))
            for event in audit["exits"]:
                label, r = event["arm"], event["grossR"]
                legs = event["legs"]
                require(sum(l["volume"] for l in legs) == 1 and len(legs) in (1, 2), day)
                if label in SPLITS:
                    expected = results[label][1]
                    require(r == expected or (r is not None and expected is not None and abs(r - expected) < D("1e-24")), day)
                if not eligible:
                    require(r == br and len(legs) == 1, day)
                if label == "C":
                    require(r == (ar if eligible and c["selection"] == "A" else br), day)
                if label in ("D+B1", "D+B2"):
                    twin = next(x for x in audit["exits"] if x["arm"] == label[2:])
                    final = twin["grossR"]
                    target = realization(ar, final, D(".50")) if eligible else br
                    require(event["activation"] == twin["activation"] and
                            (r == target or (r is not None and target is not None and abs(r - target) < D("1e-24"))), day)
                if event["activation"]:
                    require(audit["hitA"] is not None and event["activation"] >= audit["hitA"], day)
                    if label.endswith("B2"):
                        require(event["activation"] > audit["hitA"] and any(m["supportsEntry"] and
                                m["at"] == event["activation"] and m["pivot"] == event["pivot"]
                                for m in audit["structure"]), day)
                results[label] = (b, r, event["partialRealized"], event["status"] == "Unresolved")
                tables["management"].append(dict(**key, category=category, arm=label, grossR=r,
                    status=event["status"], lower=event["lower"], upper=event["upper"],
                    firstVolume=legs[0]["volume"], firstR=legs[0]["r"], firstAt=local(legs[0]["through"]),
                    realized=event["partialRealized"], lastR=legs[-1]["r"], final=local(event["through"]),
                    reason=legs[-1]["reason"], activation=local(event["activation"]),
                    toActivation=minutes(audit["entry"], event["activation"]),
                    fromContact=minutes(audit["hitA"], event["activation"]) if audit["hitA"] else None,
                    held=minutes(audit["entry"], event["through"]), pivot=event["pivot"]))
        if category != "None":
            tables["pairs"].append(dict(**key, category=category, reservation=local(b["source"]["slot"]["reserved"]),
                entry=local(bb["entryUtc"]), incident=a["source"]["slot"]["reason"] if not pair else None,
                deltaBA=br - ar if pair and None not in (br, ar) else None,
                **{name: info[1] for name, info in results.items() if name != "V4"}))
        for label, (row, r, partial, ambiguous) in results.items():
            source = row["source"]
            item = dict(day=day, covered=source["unavailable"] is None, candidates=source["candidates"],
                        opened=source["opened"], r=r, partial=partial, ambiguous=ambiguous)
            by_arm[label].append(item)
            if label != "V4" and pair:
                paired[label].append((category, ar, br, item))
        for name, row in (("A1", a), ("A2", b)):
            kind = compare_engine(v4, row)
            if kind != "Neither":
                l, r = outcome(v4).get("grossR"), outcome(row).get("grossR")
                both = kind not in ("V4Only", "V5Only")
                delta = r - l if both and None not in (l, r) else None
                tables["lifecycle"].append(dict(**key, arm=name, group=kind, v4=l, v5=r, commonDelta=delta,
                    v4key=v4["key"], v5key=row["key"], v4reason=v4["source"]["slot"]["reason"],
                    v5reason=row["source"]["slot"]["reason"]))
                engine[name, kind].append((l, r, delta))

    for (label, kind), values in engine.items():
        left, right, diffs = zip(*values)
        tables["attribution"].append(dict(window=window, arm=label, group=kind, n=len(values),
            v4=closed_sum(left), v5=closed_sum(right), resolvedDifference=closed_sum(diffs),
            pairedResolved=sum(v is not None for v in diffs)))
    for label, values in by_arm.items():
        for year in ["All"] + sorted({r["day"][:4] for r in values}):
            subset = [r for r in values if year == "All" or r["day"].startswith(year)]
            tables["metrics"].append(dict(window=window, arm=label, year=year, **metrics(subset)))
    for label, values in paired.items():
        available = [(g, a, b, i["r"]) for g, a, b, i in values if None not in (a, b, i["r"])]
        conversions = [(b, r) for g, _, b, r in available if g == "Conversion"]
        extensions = [(b, r) for g, _, b, r in available if g == "Extension"]
        winners = [(b, r) for _, _, b, r in available if b > 0]
        tables["paired"].append(dict(window=window, arm=label, common=len(values), resolved=len(available),
            censored=len(values) - len(available), grossR=closed_sum(r for _, _, _, r in available),
            vsA=closed_sum(r - a for _, a, _, r in available), vsB=closed_sum(r - b for _, _, b, r in available),
            conversions=len(conversions), fullLossReduced=sum(r > b for b, r in conversions),
            lossAvoided=sum(r >= 0 for b, r in conversions), recoveredR=closed_sum(r - b for b, r in conversions),
            winnersKept=sum(r > 0 for _, r in winners), winnersLost=sum(r <= 0 for _, r in winners),
            fullExtensions=sum(r == b for b, r in extensions), reducedExtensions=sum(0 < r < b for b, r in extensions),
            forfeitedExtensions=sum(r <= 0 for _, r in extensions), forgoneR=closed_sum(b - r for b, r in extensions)))

def describe(tables):
    groups = defaultdict(list)
    for row in tables.get("context", []):
        groups[row["window"], row["category"]].append(row)
    for (window, group), rows in groups.items():
        def mid(key):
            entries = [row[key] for row in rows if row[key] is not None]
            return median(entries) if entries else None

        tables["descriptive"].append(dict(window=window, group=group, n=len(rows),
            buy=sum(row["side"] == "Buy" for row in rows),
            sc=sum(row["trigger"] == "StructuralChange" for row in rows),
            continuation=sum(row["continuation"] for row in rows),
            barrier=sum(row["barriers"] > 0 for row in rows),
            appliedA=sum(row["applied"] == "A" for row in rows),
            medianA=mid("plannedA"), medianB=mid("plannedB"), medianSeparation=mid("separation"),
            medianStopAge=mid("stopAge"), medianLocal=mid("localM5"),
            h4=",".join(sorted(row["h4"] for row in rows)),
            liquidity=",".join(sorted(row["liquidity"] for row in rows))))


def check_controls(tables):
    for window, expected in (("1100", ((40, 22, 16, "1.3472"), (55, 29, 24, "-5.6634"), (63, 28, 33, "-8.2978"))),
                             ("1130", ((41, 23, 16, "1.9836"), (57, 30, 25, "-6.0270"), (66, 29, 35, "-9.6615")))):
        rows = {r["arm"]: r for r in tables["metrics"] if r["window"] == window and r["year"] == "All"}
        for name, (n, w, l, total) in zip(("V4", "A1", "A2"), expected):
            m = rows[name]
            require((m["sessions"], m["positions"], m["wins"], m["losses"], m["incomplete"]) == (583, n, w, l, 2)
                    and round(m["grossR"], 4) == D(total), f"Control {window}/{name}: {m}")
        pairs = [r for r in tables["pairs"] if r["window"] == window]
        require({r["day"] for r in pairs if r["category"] == "Conversion"} == CONVERSIONS, "Conversions")
        require(sum(r["category"] == "Extension" for r in pairs) == 5, "Extensions")
        require(sum(r["category"] == "BOnly" for r in pairs) == (8 if window == "1100" else 9), "Divergences")


def build(mode):
    with localcontext() as ctx:
        ctx.prec = 48
        content = encoded()
        require(digest(content) == SCOPE, "Frozen plan changed")
        records = list(sessions(decode(content), mode))
        tables = defaultdict(list)
        for w in WINDOWS:
            series(records, w, mode, tables)
        describe(tables)
        if mode != "development":
            check_controls(tables)
        return tables


def render(rows):
    def value(v):
        if v is None:
            return "ND"
        if isinstance(v, D):
            return format(v, ".8f")
        return str(v)
    text = io.StringIO()
    writer = csv.writer(text, delimiter="\t", lineterminator="\n")
    writer.writerow(rows[0])
    for row in rows:
        require(list(row) == list(rows[0]), "Inconsistent columns")
        writer.writerow(value(x) for x in row.values())
    return text.getvalue().encode("utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=["archive", "development", "p1"])
    parser.add_argument("--write", action="store_true")
    args = parser.parse_args()
    tables = build(args.mode)
    for name, rows in sorted(tables.items()):
        data = render(rows)
        dest = DIR / f"{args.mode}-{name}.tsv"
        if args.write and not dest.exists():
            with dest.open("xb") as out:
                out.write(data)
        require(dest.read_bytes().replace(b"\r\n", b"\n") == data, dest.name)
        print(dest.name, len(rows), digest(data))


if __name__ == "__main__":
    main()
