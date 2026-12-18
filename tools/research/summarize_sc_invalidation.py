"""Summarize pinned Development observations only. No replay, ranking or economic simulation."""
import hashlib
import json
from collections import Counter
from datetime import datetime
from pathlib import Path
from statistics import median

ROOT = Path(__file__).resolve().parents[2] / "docs/research"
BASE = "nasdaq-sc-invalidation-v1"
ARMS = "abcde"


def load(name):
    return [json.loads(line) for line in (ROOT / (name + ".ndjson")).read_text(encoding="utf8").splitlines()]


def minutes(start, end):
    return int((datetime.fromisoformat(end) - datetime.fromisoformat(start)).total_seconds() / 60)


def stats(values):
    data = [v for v in values if v is not None]
    return [len(data), min(data), median(data), max(data)] if data else [0, None, None, None]


def phase(at, creation, sc):
    if not at:
        return "NoContact"
    if at < creation:
        return "BeforeCreation"
    if at == creation:
        return "CreationBar"
    return "ThroughSC" if at <= sc else "AfterSC"


def relation(event, at):
    if event is None:
        return "NoInvalidation"
    return "Before" if event < at else "At" if event == at else "Later"


def describe(x, outcome):
    control = x["control"]
    cuts = {t["at"]: t for t in x["timeline"]}
    sc = x["trigger"]["availableAtUtc"]
    creation = x["crossing"]["availableAtUtc"]
    start = x["crossing"]["candle"]["openTimeUtc"]
    assert sc == min(cuts)
    hit = (x["contact"] or {}).get("availableAtUtc")
    selected = (x["selected"] or {}).get("selectedAtUtc")
    times = dict(creation=creation, sc=sc, fvg=control["fvg"], pullback=control["pullback"],
                 realignment=control["realignment"], decision=control["realignment"] if control["geometry"] else None,
                 end=max(cuts))
    if times["decision"]:
        assert outcome["availableAtUtc"] == times["decision"]
        assert control["geometry"]["target"] == outcome["target"] and control["geometry"]["stop"] == outcome["stop"]
        assert minutes(times["decision"], outcome["entryUtc"]) == 1 and datetime.fromisoformat(outcome["entryUtc"]).minute % 5
        times["entry"] = outcome["entryUtc"]  # same closed M5 prefix, no look-ahead

    def session(at):
        if hit and hit <= at:
            return "Touched"
        return "Tracking" if selected and selected <= at else "NotSelected"

    def structural(r, at):
        if r["availableAtUtc"] > at:
            return "UnknownPivot"
        return "TouchedPivot" if r["contact"] and r["contact"] <= at else "ObservablePivot"

    data = {}
    for stage, at in times.items():
        if at is None:
            continue
        cut = cuts[times["decision"] if stage == "entry" else at] if stage != "creation" else None
        through = times["decision"] if stage == "entry" else at
        data[stage] = dict(session=session(through), retrospective=[structural(r, through) for r in x["structural"]],
                           states=[cut[p]["state"] for p in ARMS] if cut else None)
    return dict(key=x["key"], phase=phase(hit, creation, sc),
                beforeWindow=bool(hit and hit[11:16] <= "13:30"),
                pivotPhase=[phase(r["contact"], creation, sc) for r in x["structural"]],
                stages=data, times=times,
                delays={a + "-" + b: minutes(t, times[b]) if t and times.get(b) else None
                        for a, t, b in [("cross", start, "sc"), ("sc", sc, "fvg"), ("fvg", times["fvg"], "realignment"),
                                        ("cross", start, "decision"), ("cross", start, "entry"), ("sc", sc, "entry")]},
                invalidationMinutes=[minutes(sc, t) if (t := cuts[max(cuts)][p]["invalidatedAt"]) else None for p in ARMS])


def summarize(rows):
    stages = {}
    for stage in ("creation", "sc", "fvg", "pullback", "realignment", "decision", "entry", "end"):
        group = [r for r in rows if stage in r["stages"]]
        items = [r["stages"][stage] for r in group]
        stages[stage] = dict(n=len(items), session=Counter(v["session"] for v in items),
                             retrospective=Counter(p for v in items for p in v["retrospective"]))
        if stage != "creation":
            for i, p in enumerate(ARMS):
                stages[stage][p] = dict(states=Counter(v["states"][i] for v in items),
                                        timing=Counter(relation(r["invalidationMinutes"][i],
                                                                minutes(r["times"]["sc"], r["times"][stage])) for r in group))
    return dict(n=len(rows), stages=stages, phase=Counter(r["phase"] for r in rows),
                pivotPhase=Counter(p for r in rows for p in r["pivotPhase"]),
                beforeWindow=sum(r["beforeWindow"] for r in rows),
                delays={k: stats(r["delays"][k] for r in rows) for k in rows[0]["delays"]},
                invalidation={p: stats(r["invalidationMinutes"][i] for r in rows) for i, p in enumerate(ARMS)})


def main():
    days = load(BASE)
    digest = hashlib.sha256((ROOT / (BASE + ".ndjson")).read_text(encoding="utf8").encode()).hexdigest()
    assert digest == "6e7e4e03e27693b4d55acbf02508521b0248637300180ed15cb902cb8146c0a2"
    frozen = {t["day"]: t for t in load("nasdaq-integrated-development-v1-sessions")}
    shared = {x["key"]: x for t in load("nasdaq-arbitration-resolution-v1")
              for x in t["affected"] if x["resolution"]["shared"]}
    directions = {p["candidateId"]: p["observations"] for t in load("nasdaq-directional-models-v1-paired")
                  for p in t["paired"]}
    branches = [x for t in days for x in t["affected"]]
    assert len(frozen) == 64 and len(directions) == 136 and len(days) == 30
    assert len(branches) == len({x["key"] for x in branches}) == 41
    assert set(shared) == {x["key"] for x in branches if not x["resolved"]}
    events, rows, confirmations, sessions = {}, [], [], {}
    retained = {p: [] for p in ARMS}
    for t in days:
        baseline = frozen[t["day"]]
        assert len(t["peers"]) + len(t["affected"]) == len(baseline["candidates"])
        for reservation in t["reservations"]:
            ids = reservation["ids"]
            if ids:
                assert len(ids) == 1 and reservation["reservation"]["reservedAtUtc"] == baseline["integrated"]["reservedAtUtc"]
                assert len(reservation["reservation"]["firstCandidateIds"]) == 1
                retained[reservation["arm"].lower()].extend(ids)
            else:
                assert not (reservation["reservation"] or {}).get("firstCandidateIds")
        sessions[t["day"]] = {p: Counter(x["timeline"][-1][p]["state"] for x in t["affected"]) for p in ARMS}
        for x in t["affected"]:
            key = x["key"]
            if key in shared:
                paths = {(r["marketEventId"], r["referenceKey"]): r["final"] for r in shared[key]["paths"]}
                assert paths.pop((x["marketEventId"], x["referenceKey"])) == x["control"]
                for r in x["siblings"]:
                    assert paths.pop((r["marketEventId"], r["referenceKey"])) == r["result"]
                assert not paths
            else:
                assert not x["siblings"]
            confirmation, = [o for o in directions[key] if o["stage"] == "Confirmation"]
            assert confirmation["t"] == x["trigger"]["availableAtUtc"]
            confirmations.append(confirmation["arms"])
            row = describe(x, baseline["integrated"]["outcome"])
            rows.append(row)
            prior, _ = events.setdefault(x["marketEventId"], (x, row))
            for field in ("referenceKey", "active", "timeline", "control", "structural", "contact"):
                assert prior[field] == x[field]
            if row["times"]["creation"] < events[x["marketEventId"]][1]["times"]["creation"]:
                events[x["marketEventId"]] = (x, row)
    assert len(events) == 34
    assert retained["e"] == ["20261002/LH/M1/1790959380"]
    result = dict(sha256=digest,
                  allBranches=summarize(rows), uniqueEvents=summarize([r for x, r in events.values()]),
                  terminal=Counter(x["control"]["state"] for x in branches),
                  siblingTerminal=Counter(s["result"]["state"] for x in branches for s in x["siblings"]),
                  directions={k: Counter(o[k] for o in confirmations) for k in confirmations[0]},
                  reserved=retained, rows=rows, sessions=sessions,
                  eventIndex={k: r["key"] for k, (_, r) in events.items()})
    for label, subset in [("original", True), ("shared", False)]:
        result[label] = summarize([r for r, x in zip(rows, branches) if x["resolved"] == subset])
    print(json.dumps(result, separators=(",", ":"), sort_keys=True))


if __name__ == "__main__":
    main()
