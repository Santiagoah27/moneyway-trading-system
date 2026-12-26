"""Recompute candidate and position tables from two matched, bounded replay ledgers."""
import argparse
import json
from collections import defaultdict
from decimal import Decimal as D, localcontext
from statistics import mean

from tools.research import audit_nasdaq_entry_mechanisms as attribution
from tools.research.audit_nasdaq_entry_mechanisms import BASE, DIR, digest, prior, require, seal
from tools.research.seal_nasdaq_entry_risk import encoded

SCOPE = "0556a5e24133a5bbd1442849fd379ff17ee61f461f063759268a781d1deefcb7"
DEVELOPMENT = "d64d7fb2a310865c66225f17b9da297a6734d33fb3bc36e1a4827545a844c85d"
PAIRS = {"F2-A": "A1", "F2-B": "A2", "G1-A": "A1", "G1-B": "A2", "G1+B1": "B1", "G1+B2": "B2"}
CLOCKS = {"persist": "B1/P0T0", "early": "B1/P1T0", "joint": "B1/P1T1", "withoutSC": "Control/P1T1"}


def evidence(mode, plan):
    if mode == "development":
        left, right = [(BASE / f"development-{i}.json").read_bytes() for i in (1, 2)]
        old = attribution.pinned(seal.BASE / "development-1.json", DEVELOPMENT, True)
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
    for pin, sha, control in zip(plan["sessions"], summary["hashes"], prior.sessions(plan, "p1"), strict=True):
        day, group = pin["day"], pin["cohort"]
        a, b = [(root / group / f"pass-{p}/session-{day}.json").read_bytes() for p in (1, 2)]
        result = prior.decode(a)
        record = result["session"]
        require(a == b and digest(a.split(b',"session":', 1)[1][:-1]) == result["hash"] == sha and
                record["approval"] == owner and record["cohort"] == group and record["day"] == day and
                record["previous"] == previous.get(group) and record["controlsSha256"] == pin["profitSha256"], day)
        previous[group] = sha
        yield record, control


def difference(after, before):
    return None if after is None or before is None else after - before


def average(values):
    observed = [D(x) for x in values if x is not None]
    return mean(observed) if observed else None


def metrics(rows):
    base = prior.metrics(rows)
    positions = [r for r in rows if r["opened"]]
    resolved = [r for r in positions if r["r"] is not None]
    points = prior.closed_sum(r["points"] for r in resolved)
    n = len(resolved)
    c = base["candidates"]
    return dict(base, positionPerCandidate=D(len(positions)) / c if c else None,
                knownRPerEligible=base["grossR"] / len(rows) if n else None,
                earlyExits=sum(r["action"] is not None for r in positions),
                avgGain=average(r["r"] for r in resolved if r["r"] > 0),
                avgLoss=average(r["r"] for r in resolved if r["r"] < 0),
                rewardRisk=average(r["rewardRisk"] for r in positions),
                meanMfe=average(r["mfe"] for r in positions), meanMae=average(r["mae"] for r in positions),
                meanRisk=average(r["risk"] for r in positions), points=points,
                constantPointCostCapacity=base["grossR"] / sum(1 / r["risk"] for r in resolved)
                if n and base["grossR"] > 0 else None)


def pair(key, category, base, trial):
    require(all(base[k] == trial[k] for k in ["entry", "price", "key", "buy", "target"]), "Changed opening")
    delta = difference(trial["grossR"], base["grossR"])
    before, after = base["grossR"], trial["grossR"]
    return dict(key, category=category, arm=trial["arm"], control=base["arm"], setup=base["key"],
                stopChange=trial["stopId"] != base["stopId"], risk0=base["risk"], risk1=trial["risk"],
                volumeRatio=trial["volumeRatio"], r0=before, r1=after, delta=delta,
                pointDelta=difference(trial["points"], base["points"]), time0=base["through"],
                time1=trial["through"], lost=trial["lossAt"], phase=trial["phase"],
                minutesToLoss=prior.minutes(trial["entry"], trial["lossAt"]),
                early=trial["action"] is not None, action=trial["action"], fill=trial["fill"],
                improved=delta is not None and delta > 0, worse=delta is not None and delta < 0,
                winner=before is not None and before > 0, winRetained=delta is not None and before > 0 and after > 0,
                winLost=delta is not None and before > 0 >= after, winCensored=before is not None and before > 0 and after is None,
                fullLossSaved=delta is not None and before <= -1 < after,
                lossAvoided=delta is not None and before < 0 <= after,
                lossReduced=delta is not None and before < after < 0,
                sacrificed=-delta if delta is not None and delta < 0 and before > 0 else None)


def paired(rows):
    counts = {k: sum(r[k] for r in rows) for k in ("stopChange", "early", "improved", "worse", "winner",
              "winRetained", "winLost", "winCensored", "fullLossSaved", "lossAvoided", "lossReduced")}
    return dict(kept=len(rows), added=0, eliminated=0, losersRemoved=0,
                unresolved=sum(r["delta"] is None for r in rows), **counts,
                delta=prior.closed_sum(r["delta"] for r in rows),
                points=prior.closed_sum(r["pointDelta"] for r in rows),
                sacrificed=prior.closed_sum(r["sacrificed"] for r in rows))


def trace(key, c):
    e, s = c["e1"] or {}, c["signal"] or {}
    result = dict(key, **{k: v for k, v in c.items() if k not in ("e1", "signal")})
    for field in ("signal", "triggerId", "pullback", "attempt", "protection", "stop", "stopId", "objective"):
        result[field] = s.get(field)
    for field in ("attempt", "start", "pivot", "confirmed", "level", "range", "at", "close", "stopId",
                  "stop", "sameAttempt", "indicative", "evidence", "openRisk", "rewardA", "rewardB", "limitation"):
        result["e1_" + field] = e.get(field)
    for arm in ("a", "b"):
        selection = e.get(arm, {})
        result["e1_" + arm] = selection.get("price")
        result["e1_" + arm + "Ids"] = ",".join(selection.get("ids", []))
    result["minutesEarlier"] = prior.minutes(e["at"], s["signal"]) if e and s else None
    return result


def position(key, w, category, b, tables):
    p = w["position"]
    c = next(x for x in w["candidates"] if x["key"] == p["key"])
    signal = c["signal"]
    refs = p["references"]
    pivot = next(r["pivot"] for r in refs if r["pivot"]["id"] == p["stopId"])
    for r in refs:
        tables["stops"].append(dict(key, setup=p["key"], **r["pivot"], previous=",".join(r["previous"]),
                                   chosen=r["pivot"]["id"] == p["stopId"], lost=r["lost"],
                                   blocker=r["blocker"], independent=r["independent"]))
    tables["positions"].append(dict(key, category=category, setup=p["key"], trigger=c["trigger"],
        side="BUY" if b["buy"] else "SELL", entry=p["entry"], price=p["price"], bR=b["grossR"],
        reservation=p["reservation"], anchor=c["anchor"], crossing=c["crossing"], triggerAt=c["triggerAt"],
        pullback=signal["pullback"], persistent=signal["persistent"], atRange=p["range"],
        fromTake=p["fromTake"], fromTrigger=p["fromTrigger"], consumed=p["beforeEntryMfe"],
        e1Improvement=p["e1Improvement"], retest=p["retest"]["state"], touch=p["retest"]["contact"],
        preAnchor=pivot["extremeOpenUtc"] < c["anchor"], preTake=pivot["confirmedAtUtc"] <= c["crossing"],
        byTrigger=pivot["confirmedAtUtc"] <= c["triggerAt"], stop=pivot["price"], risk=p["risk"],
        confirmed=pivot["confirmedAtUtc"], current=sum(r["blocker"] is None for r in refs),
        invalid=sum(r["lost"] is not None for r in refs), f2=p["f2"], hitA=p["hitA"], hitB=p["hitB"],
        **p["invalidation"]))

def clocks(key, w, controls, tables):
    steps = {x["policy"]: x["slot"] for x in w["clocks"]}
    require(set(steps) == set(CLOCKS.values()) and steps["B1/P1T1"] == controls[1]["source"]["slot"], "Clocks")
    result = dict(key, mechanism=attribution.classify(*controls))
    slots = {"v4": controls[0]["source"]["slot"], **{label: steps[k] for label, k in CLOCKS.items()},
             "far": controls[-1]["source"]["slot"]}
    for label, slot in slots.items():
        outcome = slot["outcome"] or {}
        for suffix, value in (("Reserved", slot["reserved"]), ("Keys", ",".join(slot["keys"])),
                              ("Entry", outcome.get("entryUtc")), ("RiskStop", outcome.get("stopPivotId")),
                              ("Reason", slot["reason"]), ("R", outcome.get("grossR"))):
            result[label + suffix] = value
    tables["ablation"].append(result)


def summarize_clocks(window, tables):
    block = [r for r in tables["ablation"] if r["window"] == window]
    for left, right in (("v4", "persist"), ("persist", "early"), ("early", "joint"),
                        ("withoutSC", "joint"), ("joint", "far")):
        old = [r for r in block if r[left+"Entry"]]
        new = [r for r in block if r[right+"Entry"]]
        added = [r for r in new if not r[left+"Entry"]]
        dropped = [r for r in old if not r[right+"Entry"]]
        shared = [r for r in old if r[right+"Entry"]]
        changed = [r for r in shared if any(r[left+s] != r[right+s] for s in ("Keys", "Entry", "RiskStop"))]
        tables["steps"].append(dict(window=window, before=left, after=right, original=len(old), now=len(new),
            added=len(added), lost=len(dropped), shared=len(shared), changed=len(changed),
            oldR=prior.closed_sum(r[left+"R"] for r in old), newR=prior.closed_sum(r[right+"R"] for r in new),
            addedR=prior.closed_sum(r[right+"R"] for r in added), droppedR=prior.closed_sum(r[left+"R"] for r in dropped),
            commonDelta=prior.closed_sum(difference(r[right+"R"], r[left+"R"]) for r in shared),
            unresolvedShared=sum(None in (r[left+"R"], r[right+"R"]) for r in shared)))


def series(records, name, window, plan, tables):
    groups = defaultdict(list)
    years = sorted({r["day"][:4] for r, _ in records})
    for r, old in records:
        key = dict(day=r["day"], window=window)
        w = next(x for x in r["windows"] if x["window"] == name)
        controls = [x for x in old["controls"] if x["source"]["window"] == name]
        a, b = controls[1:]
        category = prior.classify(a, b)
        frozen = next(x["management"] for x in old["windows"] if x["window"] == name)
        require(not w["brokerExecution"] and not w["canonicalAdmissionPermitted"] and w["netR"] is None, "Safety")
        require(len(w["candidates"]) == b["source"]["candidates"] and b["source"]["unavailable"] is None,
                f"Coverage {key}")
        clocks(key, w, controls, tables)
        tables["candidates"].extend(trace(key, c) for c in w["candidates"])
        exits = {t["arm"]: t for t in w["exits"]}
        require(len(exits) == len(w["exits"]) and set(exits) <= set(plan["arms"]), "Duplicate or unknown arm")
        for label, control in zip(("V4", "A1", "A2"), controls, strict=True):
            require((label in exits) == control["source"]["opened"], "Selection drift")
            if label in exits:
                require(exits[label]["grossR"] == prior.outcome(control)["grossR"], "Outcome drift")
        if frozen:
            position(key, w, category, exits["A2"], tables)
            for x in frozen["exits"]:
                if x["arm"] in plan["arms"]:
                    require(x["grossR"] == exits[x["arm"]]["grossR"], "Management drift")
        for arm, ref in PAIRS.items():
            require((arm in exits) == (ref in exits), "Frequency change")
            if arm in exits:
                tables["pairs"].append(pair(key, category, exits[ref], exits[arm]))
        for arm in plan["arms"]:
            t = exits.get(arm, {})
            if t:
                tables["exits"].append(dict(key, category=category, **t))
            groups[arm].append(dict(day=r["day"], covered=True, candidates=len(w["candidates"]), opened=bool(t),
                r=t.get("grossR"), ambiguous="OrderUnknown" in t.get("reason", ""), partial=t.get("partial"),
                **{k: t.get(k) for k in ("risk", "rewardRisk", "action", "points", "mfe", "mae")}))
    summarize_clocks(window, tables)
    for arm, series_rows in groups.items():
        for year in ["All", *years]:
            block = [x for x in series_rows if year == "All" or x["day"].startswith(year)]
            tables["metrics"].append(dict(window=window, year=year, arm=arm, **metrics(block)))
        if arm in PAIRS:
            comparisons = [x for x in tables["pairs"] if x["window"] == window and x["arm"] == arm]
            categories = sorted({x["category"] for x in comparisons})
            for group in ["All", *categories]:
                values = [x for x in comparisons if group == "All" or x["category"] == group]
                tables["paired"].append(dict(window=window, arm=arm, category=group, **paired(values)))


def build(mode):
    with localcontext() as ctx:
        ctx.prec = 48
        content = encoded()
        require(digest(content) == SCOPE, "Frozen protocol")
        plan = json.loads(content)
        records = list(evidence(mode, plan))
        tables = defaultdict(list)
        for name, window in prior.WINDOWS.items():
            series(records, name, window, plan, tables)
        if mode == "p1":
            prior.check_controls(dict(metrics=tables["metrics"], pairs=tables["positions"]))
            require(sum(r["category"] == "BothLoss" and r["window"] == "1100"
                        for r in tables["positions"]) == 24, "Paired losses")
        return tables


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=["development", "p1"])
    parser.add_argument("--write", action="store_true")
    args = parser.parse_args()
    tables = build(args.mode)
    for name, rows in sorted(tables.items()):
        data = prior.render(rows)
        dest = DIR / f"{args.mode}-{name}.tsv"
        if args.write and not dest.exists():
            with dest.open("xb") as out:
                out.write(data)
        require(dest.read_bytes().replace(b"\r\n", b"\n") == data, dest.name)
        print(dest.name, len(rows), digest(data))


if __name__ == "__main__":
    main()
