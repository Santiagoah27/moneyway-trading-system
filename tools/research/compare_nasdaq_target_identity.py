"""Read only double-replayed ledgers. Publish target, opportunity and paired lifecycle diagnostics."""
import argparse
import json
from collections import defaultdict
from decimal import Decimal as D, localcontext

from tools.research.seal_nasdaq_target_identity import (
    ARMS, BASE, CLOCKS, DIR, digest, encoded, pinned, publish, released, require, risk,
)

prior = risk.prior
SCOPE = "35e551bc5e2f82f4e6e9d39874edf4ab6bd7465de84c66df65dd60274295d23e"
DEVELOPMENT = "2fe346c8fa0ca5a8ff24b23819a5aba687ffeb00f73871400f172dcaf6b2a15e"
MAIN = "P1T1-B"
MANAGED = ("B1", "B2", "D50", "D+B1", "D+B2")
FIELDS = ("reservation", "keys", "convergence", "attempt", "side", "entry", "price", "pivot", "stop", "entryProof")


def evidence(mode, plan):
    if mode == "development":
        left, right = [(BASE / f"development-{i}.json").read_bytes() for i in (1, 2)]
        old = pinned(risk.BASE / "development-1.json", DEVELOPMENT, True)
        records = prior.decode(left)
        require(left == right and len(records) == 75 and len({r["day"] for r in records}) == 75, "Development")
        for record, control in zip(records, prior.decode(old), strict=True):
            require(record["approval"] == "Development" and record["day"] == control["day"], "Day")
            yield record, control
        return
    require(mode == "p1", "Population")
    root = BASE / "results"
    owner = digest((BASE / "owner-approval.json").read_bytes())
    summary = prior.decode((root / "summary/complete.json").read_bytes())
    require(summary["scope"] == SCOPE and summary["approval"]["recordSha256"] == owner and
            summary["passes"] == 2 and len(summary["hashes"]) == 583, "Binding")
    previous = {}
    for pin, sha, control in zip(plan["sessions"], summary["hashes"], (r for r, _ in risk.evidence('p1', plan)), strict=True):
        day, group = pin["day"], pin["cohort"]
        a, b = [(root / group / f"pass-{p}/session-{day}.json").read_bytes() for p in (1, 2)]
        result = prior.decode(a)
        record = result["session"]
        require(a == b and digest(a.split(b',"session":', 1)[1][:-1]) == result["hash"] == sha and
                record["approval"] == owner and record["cohort"] == group and record["day"] == day and
                record["previous"] == previous.get(group) and record["controlsSha256"] == pin["riskSha256"], day)
        previous[group] = sha
        yield record, control


def difference(after, before):
    return None if after is None or before is None else after - before


def label(slot):
    return slot["outcome"] or {}


def join(items):
    return "|".join(items)


def leg_row(arm, slot, candidates, exit_record=None):
    t = label(slot)
    opened = t.get("entryUtc") is not None
    managed = arm.removeprefix("Off-") in MANAGED
    require(bool(exit_record) == (managed and opened), "Missing or unexpected management")
    signed = 1 if t.get("direction") == "Bullish" else -1
    risk_points = signed * (t["entryPrice"] - t["stop"]) if opened else None
    reward = signed * (t["target"] - t["entryPrice"]) if opened else None
    if opened:
        require(risk_points > 0 and reward > 0 and slot["reserved"] == t["availableAtUtc"]
                and prior.minutes(slot["reserved"], t["entryUtc"]) == 1, "Opening or geometry")
    x = exit_record or {}
    legs = x.get("legs", [])
    if legs:
        require(len(legs) in (1, 2) and sum(l["volume"] for l in legs) == 1
                and all(l["volume"] > 0 for l in legs), "Risk conservation")
        if any(l["r"] is None for l in legs):
            require(x["grossR"] is None, "Censored leg")
        else:
            require(abs(D(x["grossR"]) - sum(l["volume"] * l["r"] for l in legs)) < D("1e-23"), "Weighted R")
    result = x.get("grossR", t.get("grossR")) if opened else None
    status = x.get("status", t.get("status", slot["reason"]))
    return dict(arm=arm, candidates=candidates, covered=True, reservation=slot["reserved"], keys=join(slot["keys"]),
                convergence=slot["convergence"], attempt=t.get("realignmentId"), side=t.get("direction"),
                opened=opened, entry=t.get("entryUtc"), price=t.get("entryPrice"), entryProof=t.get("entryEvidenceCloseUtc"),
                stop=t.get("stop"), pivot=t.get("stopPivotId"), target=t.get("target"),
                targetIds=join(t.get("targetReferenceIds", [])), risk=risk_points, reward=reward,
                rewardRisk=D(reward) / risk_points if opened else None, status=status, reason=t.get("reason", slot["reason"]),
                activation=x.get("activation"), exitPivot=x.get("pivot"), legs=len(legs) or int(opened),
                details=join(f'{l["volume"]}:{l["status"]}:{l["through"]}:{l["reason"]}' for l in legs),
                through=x.get("through", t.get("exitEvidenceCloseUtc")), partial=x.get("partialRealized"),
                ambiguous=status == "Unresolved" or any(l["status"] == "Unresolved" for l in legs), r=result)


def lifecycle(w, old):
    clocks = {x["policy"]: x for x in w["clocks"]}
    require(len(clocks) == len(w["clocks"]) and list(clocks) == CLOCKS, "Clock matrix")
    require(w["candidates"] == len(old["candidates"]) and not any(w[k] for k in
            ("brokerExecution", "entryAuthorized", "canonicalAdmissionPermitted")) and w["netR"] is None, "Authority")
    rows = {"V4": leg_row("V4", w["v4"], w["candidates"])}
    for clock, c in clocks.items():
        for target in "AB":
            key = clock + "-" + target
            rows[key] = leg_row(key, c[target.lower()], w["candidates"])
        if clock not in ("Off", "P1T1"):
            continue
        exits = {r["arm"]: r for r in c["management"] or []}
        distinct = (rows[clock + "-A"]["opened"] and
                    rows[clock + "-A"]["target"] != rows[clock + "-B"]["target"])
        for name in MANAGED if clock == "P1T1" else MANAGED[-2:]:
            key = name if clock == "P1T1" else "Off-" + name
            r = rows[key] = leg_row(key, c["b"], w["candidates"], exits.get(name))
            if not distinct:
                require(r["legs"] <= 1 and r["activation"] is None and r["r"] == rows[clock + "-B"]["r"],
                        "Manufactured intermediate objective")
    require(set(rows) == set(ARMS), "Missing variants")
    controls = {x["arm"]: x for x in old["exits"]}
    for arm, source in [("P1T1-A", "A1"), (MAIN, "A2"), ("V4", "V4"), *((m, m) for m in MANAGED)]:
        x = controls.get(source, {})
        require(rows[arm]["opened"] == bool(x) and rows[arm]["r"] == x.get("grossR"), arm)
    return rows


def compare(base, trial, extended):
    both = base["opened"] and trial["opened"]
    same = both and all(base[k] == trial[k] for k in FIELDS)
    lost = base["opened"] and not same
    added = trial["opened"] and not same
    a, b = base["r"], trial["r"]
    delta = difference(b, a) if same else None
    winner = a is not None and a > 0
    verdict = ("Shared" if same else "Replaced" if both else "Removed" if lost else "New" if added else "Neither")
    return dict(control=base["arm"], arm=trial["arm"], change=verdict, shared=same, added=added, removed=lost,
                lostWinners=lost and winner, lostLosers=lost and a is not None and a < 0,
                lostUnknown=lost and a is None, preservedWinners=same and winner and b is not None and b > 0,
                censoredWinner=same and winner and b is None, sacrificedWinner=same and winner and b is not None and b <= 0,
                reservationChanged=(base["keys"], base["reservation"]) != (trial["keys"], trial["reservation"]),
                otherTarget=same and base["target"] != trial["target"],
                otherIds=same and base["targetIds"] != trial["targetIds"],
                extension=extended, positiveExtension=extended and same and b is not None and b > 0,
                reducedExtension=extended and same and b is not None and 0 < b < a,
                forfeitedExtension=extended and (lost or b is not None and b <= 0),
                censoredExtension=extended and same and b is None,
                fullExtension=extended and same and b is not None and b >= a,
                unresolved=same and delta is None, r0=a, r1=b, delta=delta, newR=b if added else None,
                removedR=a if lost else None)


def paired(block):
    totals = {k: sum(x[k] for x in block) for k, v in block[0].items() if type(v) is bool}
    sums = {k: prior.closed_sum(x[k] for x in block) for k in ("r0", "r1", "delta", "newR", "removedR")}
    return dict(n=len(block), **totals, **sums, differenceOfKnownSums=difference(sums["r1"], sums["r0"]))


def contrasts():
    for base in ("V4", MAIN):
        for arm in ARMS:
            if base != arm:
                yield base, arm
    for c in CLOCKS:
        yield c + "-A", c + "-B"
    for s in "AB":
        for left, right in zip(CLOCKS, CLOCKS[1:]):
            yield left + "-" + s, right + "-" + s
        yield "Off-" + s, "P1T1-" + s
    for arm in MANAGED[-2:]:
        yield "Off-B", "Off-" + arm
        yield "Off-" + arm, arm
        yield "D50", arm
        yield arm[2:], arm


def classify(rows, old):
    v, a, b = [rows[k] for k in ("V4", "P1T1-A", MAIN)]
    if v["opened"] and b["opened"]:
        require(a["opened"] and all(v[k] == a[k] == b[k] for k in FIELDS) and v["target"] == a["target"],
                "Control entries differ")
        return "TargetOnly" if v["target"] != b["target"] else "Unchanged"
    if v["opened"]:
        return "SCOriginVeto" if b["reason"] == "Invalidated" else "OtherLoss"
    if not b["opened"]:
        return "NoOpening"
    p = old["position"]
    c = next(x for x in old["candidates"] if x["key"] == p["key"])
    if a["opened"]:
        return "Persistence" if c["signal"]["persistent"] else "OtherAddition"
    require(a["reason"] == "TargetTouchedBeforeModeledEntry", "Unexplained opening")
    return "PersistenceAndTargetGate" if c["signal"]["persistent"] else "TargetGate"


def inventory(tables, key, c, interpretation, signal):
    s = signal["source"]
    stamp = dict(key, policy=c["policy"], setup=s["key"])
    first, at, stop = s["first"], s["signal"], signal["stop"]
    a, b = signal["a"]["selection"], signal["b"]["selection"]
    buy = signal["buy"]
    sign = 1 if buy else -1
    t = label(c["b"])
    opening = t.get("entryUtc") if s["key"] in c["b"]["keys"] else None
    price = t.get("entryPrice") if opening else None
    near, far = a["price"], b["price"]
    if price is not None:
        require(s["signal"] == c["b"]["reserved"] and price == signal["delayedOpen"] and
                t["target"] == far and t["stop"] == s["stop"], "Unbound position")
    if far != near:
        require(near is not None and sign * (far - near) > 0 and signal["b"]["basis"] == "Extension",
                "Unexpected precedence")
    for ref in signal["inventory"]:
        level = ref["level"]
        uid = level["id"]
        tables["references"].append(dict(stamp, at=at, id=uid, frame=level["frame"], price=level["price"],
            relation=ref["relation"], dual=ref["dual"], parents=join(ref["parents"]),
            sources=join(level["sources"]), formed=level["origin"], available=level["known"],
            favorable=level["favorable"], status=level["status"], firstContact=level["firstContact"],
            eligibleExtension=level["extension"], fromSignal=sign * (level["price"] - s["close"]),
            fromEntry=sign * (level["price"] - price) if price is not None else None,
            first=uid in signal["firstIds"], session=uid in s["references"],
            selectedA=uid in a["ids"], selectedB=uid in b["ids"], between=uid in signal["b"]["intermediate"]))
    result = dict(stamp, **{k: v for k, v in s.items() if k not in ("key", "references", "categories", "blockers")},
        sessionIds=join(s["references"]), categories=join(s["categories"]), blockers=join(s["blockers"]),
        **{k: v for k, v in signal.items() if k not in
           ("source", "revisions", "firstIds", "stop", "stopParents", "a", "b", "inventory")},
        revisions=join(signal["revisions"]), firstIds=join(signal["firstIds"]), stopParents=join(signal["stopParents"]),
        formed=stop["extremeOpenUtc"], pivotInWait=first <= stop["extremeOpenUtc"] < at,
        pivotBeforeAnchor=stop["extremeOpenUtc"] < signal["anchor"],
        fromFirst=prior.minutes(first, at), timeToFirstProtection=prior.minutes(first, signal["arrival"]),
        secondAttempt=s["attempt"] != signal["initialAttempt"],
        correctionAfterFirst=s["pullback"] >= first, previousFormation=stop["extremeOpenUtc"] < first,
        afterArrival=prior.minutes(signal["arrival"], at) if signal["arrival"] else None,
        a=near, aIds=join(a["ids"]), ruleA=signal["a"]["basis"], b=far, bIds=join(b["ids"]),
        ruleB=signal["b"]["basis"], bypassed=join(signal["b"]["intermediate"]), changed=near != far,
        entry=opening, price=price, interpretation=interpretation)
    tables["signals"].append(result)
    return result


def trace(tables, key, w, old, rows, mechanism):
    for case in w["vetoes"]:
        detail = dict(key, **{k: v for k, v in case.items() if k not in ("b1", "b2")})
        for policy in ("b1", "b2"):
            cut = case[policy]
            event = next((e for e in cut["events"] if e["observedAtUtc"] == cut["lost"]), {})
            for k in ("lost", "state", "collision", "recovered"):
                detail[policy + k.title()] = cut[k]
            for k in ("evidenceId", "extreme", "close", "interaction"):
                detail[policy + k.title()] = event.get(k)
        tables["vetoes"].append(dict(detail, v4R=rows["V4"]["r"]))
    for p in w["attempts"]:
        for event in p["events"]:
            x = event.get("stop") or {}
            tables["waiting"].append(dict(key, setup=p["key"], trigger=p["triggerId"], first=p["first"],
                terminal=p["terminal"], at=event["asOfUtc"], minute=event["minute"], attempt=event["attempt"],
                close=event["close"], status=event["status"], support=event["support"], validity=event["validity"],
                blockers=join(event["vetoes"]), arrival=event["arrival"], stopId=x.get("id"),
                pivot=x.get("price"), confirmed=x.get("confirmedAtUtc"), aligned=event["aligned"]))
    for candidate in old["candidates"]:
        tables["opportunities"].append(dict(key, **{k: v for k, v in candidate.items() if k not in ("e1", "signal")}))
    selected = None
    for c in w["clocks"]:
        for signal in c["decisions"]:
            result = inventory(tables, key, c, mechanism, signal)
            if c["policy"] == "P1T1" and old["position"] and old["position"]["key"] == result["setup"]:
                selected = result
    far, a, v = rows[MAIN], rows["P1T1-A"], rows["V4"]
    if far["opened"]:
        require(selected and selected["entry"] == far["entry"], "Lost trace")
        if not a["opened"]:
            require(selected["waitingContactA"] and not selected["waitingContactB"], "Contact drift")
    if not (far["opened"] or v["opened"]):
        return
    s = selected or {}
    detail = {k: s.get(k) for k in (
        "triggerId", "trigger", "anchor", "zone", "initialState", "first", "initialAttempt", "firstClose",
        "firstTarget", "arrival", "firstStop", "stopChanges", "formed", "pivotBeforeAnchor", "protection",
        "attempt", "pullback", "signal", "fromFirst", "timeToFirstProtection", "afterArrival", "early", "joint",
        "favorableDuringWait", "favorableBeforeOpen", "waitingContactA", "waitingContactB", "continuity",
        "sessionState", "objective", "a", "aIds", "aOrigin", "b", "bIds", "bOrigin", "ruleB", "bypassed")}
    opening = far if far["opened"] else v
    tables["attribution"].append(dict(key, mechanism=mechanism, setup=opening["keys"], side=opening["side"],
        entry=opening["entry"], price=opening["price"], sl=opening["stop"], risk=opening["risk"], **detail,
        v4=v["target"], v4Ids=v["targetIds"], v4R=v["r"], nearR=a["r"], farR=far["r"],
        direct=rows["D+B1"]["r"], structural=rows["D+B2"]["r"], paired=difference(far["r"], v["r"]),
        aReason=a["reason"], bReason=far["reason"], v4Reason=v["reason"]))


def series(records, name, window, tables):
    arms, pairs = defaultdict(list), defaultdict(list)
    calendar = ["All", *sorted({r["day"][:4] for r, _ in records})]
    for r, old in records:
        key = dict(day=r["day"], window=window)
        w, control = [next(x for x in item["windows"] if x["window"] == name) for item in (r, old)]
        rows = lifecycle(w, control)
        mechanism = classify(rows, control)
        trace(tables, key, w, control, rows, mechanism)
        a, b = rows["P1T1-A"], rows[MAIN]
        extended = (a["r"] is not None and b["r"] is not None and b["r"] > a["r"] > 0 and
                    a["target"] != b["target"])
        daily = dict(key, cohort=r["cohort"], mechanism=mechanism, candidates=w["candidates"])
        for arm, row in rows.items():
            daily[arm] = "Opened" if row["opened"] else row["reason"]
            if row["opened"] or row["reservation"] is not None:
                tables["slots"].append(dict(key, **row))
            arms[arm].append(dict(key, **row))
        tables["calendar"].append(daily)
        for base, trial in contrasts():
            item = dict(key, mechanism=mechanism, **compare(rows[base], rows[trial], base == MAIN and extended))
            pairs[base, trial].append(item)
            if item["change"] != "Neither" or item["reservationChanged"]:
                tables["pairs"].append(item)
    for year in calendar:
        def block(sequence):
            return [x for x in sequence if year == "All" or x["day"].startswith(year)]
        for arm in ARMS:
            m = prior.metrics(block(arms[arm]))
            tables["metrics"].append(dict(window=window, year=year, arm=arm, **m,
                knownRPerEligible=m["grossR"] / m["covered"] if m["grossR"] is not None else None,
                positionsPerCandidate=D(m["positions"]) / m["candidates"] if m["candidates"] else None))
        for (base, trial), sequence in pairs.items():
            tables["paired"].append(dict(window=window, year=year, control=base, arm=trial, **paired(block(sequence))))
    for group in sorted({x["mechanism"] for x in pairs["V4", MAIN]}):
        for arm in ARMS:
            subset = [row for row, case in zip(arms[arm], pairs["V4", MAIN], strict=True)
                      if case["mechanism"] == group]
            m = prior.metrics(subset)
            tables["groups"].append(dict(window=window, mechanism=group, arm=arm,
                **{k: m[k] for k in ("sessions", "positions", "wins", "losses", "flat", "incomplete",
                                    "grossR", "meanR", "pf", "bestR", "withoutBestR")}))
    for base, trial in (("V4", MAIN), ("P1T1-A", MAIN), (MAIN, "D+B1"), (MAIN, "D+B2"), ("Off-B", MAIN)):
        rows = pairs[base, trial]
        for group in sorted({x["mechanism"] for x in rows}):
            tables["effects"].append(dict(window=window, control=base, arm=trial, mechanism=group,
                **paired([x for x in rows if x["mechanism"] == group])))


def check_exposed(tables):
    frozen = {(x["day"], x["window"]): x for x in released(DIR, "baseline")}
    actual = {(x["day"], x["window"]): x for x in tables["attribution"] if x["mechanism"] != "Unchanged"}
    require(set(actual) == set(frozen), "Missing or new cases")
    for key, x in actual.items():
        f = frozen[key]
        require(x["mechanism"] == f["mechanism"] and f["key"] in x["setup"].split("|"), "Mechanism")
        if f["mechanism"] == "TargetOnly":
            require(x["v4"] == x["a"] and x["v4Ids"] == x["aIds"] and x["b"] != x["a"] and
                    x["ruleB"] == "Extension", "Changed V4 identity")
        for k, j in (("v4R", "v4"), ("nearR", "near"), ("farR", "far"), ("price", "price"),
                     ("sl", "sl"), ("direct", "protectedDirect"), ("structural", "protectedStructural")):
            require(x[k] is None if f[j] == "ND" else abs(x[k] - D(f[j])) < D("1e-8"), f"{key}/{k}")
    expected = {(x["day"], x["window"]) for x in frozen.values() if x["mechanism"] == "SCOriginVeto"}
    require({(x["day"], x["window"]) for x in tables["vetoes"] if x["b1Lost"]} == expected, "SC-B1")
    previous = {(x["window"], x["year"], x["arm"]): x for x in released(risk.DIR, "p1-metrics")}
    for m in tables["metrics"]:
        arm = {MAIN: "A2", "P1T1-A": "A1"}.get(m["arm"], m["arm"])
        if arm in ("V4", "A1", "A2", *MANAGED):
            old = previous[m["window"], str(m["year"]), arm]
            for k in ("positions", "wins", "losses", "flat", "incomplete", "grossR"):
                require(m[k] is None if old[k] == "ND" else abs(m[k] - D(old[k])) < D("1e-8"), k)


def build(mode):
    with localcontext() as ctx:
        ctx.prec = 48
        content = encoded()
        require(digest(content) == SCOPE and pinned(DIR / "manifest.json", SCOPE) == content, "Plan")
        plan = json.loads(content)
        pinned(DIR / "baseline.tsv", plan["attribution"])
        records = list(evidence(mode, plan))
        tables = defaultdict(list)
        for name, window in prior.WINDOWS.items():
            series(records, name, window, tables)
        if mode == "p1":
            check_exposed(tables)
        return tables


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=["development", "p1"])
    parser.add_argument("--write", action="store_true")
    args = parser.parse_args()
    for name, rows in sorted(build(args.mode).items()):
        publish(DIR / f"{args.mode}-{name}.tsv", prior.render(rows), args.write)


if __name__ == "__main__":
    main()
