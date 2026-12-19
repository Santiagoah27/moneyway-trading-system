"""Report only. All reservations are chronological session replay results."""
import hashlib
import json
from collections import Counter
from datetime import datetime
from summarize_structural_exit import ROOT, counts, economy, identity, stats


def delay(start, end):
    if start and end:
        return int((datetime.fromisoformat(end) - datetime.fromisoformat(start)).total_seconds() / 60)


def timing(row):
    study = row["comparison"]
    wait = study["wait"] or {}
    locked = (wait.get("frozen") or {}).get("confirmedAtUtc")
    relation = (study["nextRelation"] or {}).get("pivot", {}).get("confirmedAtUtc")
    return dict(crossTrigger=delay(row["crossing"], row["trigger"]),
                triggerZone=delay(row["trigger"], row["fvg"]), zoneSignal=delay(row["fvg"], row["at"]),
                signalRelation=delay(row["at"], relation), signalLocked=delay(row["at"], locked),
                lockedFresh=delay(locked, wait.get("fresh")), waiting=delay(row["at"], wait.get("fresh")),
                crossFresh=delay(row["crossing"], wait.get("fresh")))


def pick(row, i):
    study = row["comparison"]
    retry = (study["wait"] or {}).get("decision")
    return retry if i == 1 and retry else study["initial"][i]


def summarize(rows, i):
    blocked = [r for r in rows if not pick(r, 0)["pivot"]]
    available = [r for r in blocked if pick(r, i)["pivot"]]
    actual = [r for r in rows if pick(r, i)["geometry"]]
    added = [r for r in actual if not pick(r, 0)["geometry"]]
    changed = [r for r in actual if pick(r, 0)["geometry"] and pick(r, i)["pivot"] != pick(r, 0)["pivot"]]
    return dict(population=counts(rows), blocked=counts(blocked), alternative=counts(available),
                geometry=counts(actual), resolvedGeometry=counts(r for r in actual if r["resolved"]),
                added=[identity(r) for r in added], changed=[identity(r) for r in changed],
                removed=[identity(r) for r in rows if pick(r, 0)["geometry"] and not pick(r, i)["geometry"]],
                distances={k: stats(pick(r, i)["geometry"][k] for r in actual)
                           for k in ("riskPoints", "rewardPoints", "rewardToRisk")})


def waiting(rows):
    blocked = [r for r in rows if r["comparison"]["wait"]]
    times = [timing(r) for r in blocked]
    pending = [r for r in blocked if r["pendingExtreme"] is not None]
    confirmed = [r for r in pending if r["comparison"]["pendingResult"]]
    active = [r for r in confirmed if r["comparison"]["earliest"] < r["comparison"]["wait"]["at"]]
    return dict(pending=counts(pending), confirmed=counts(confirmed), beforeTerminal=counts(active),
                uncontested=counts(r for r in active if not r["comparison"]["wait"]["peers"]),
                reasons=Counter(r["comparison"]["wait"]["reason"] for r in blocked),
                locked=counts(r for r in blocked if r["comparison"]["wait"]["frozen"]),
                fresh=counts(r for r in blocked if r["comparison"]["wait"]["fresh"]),
                times={k: stats(t[k] for t in times if t[k] is not None) for k in times[0]},
                branches=[dict(key=r["key"], **timing(r)) for r in blocked])


def main():
    raw = (ROOT / "nasdaq-stop-synchronization-v1.ndjson").read_text(encoding="utf8")
    days = [json.loads(line) for line in raw.splitlines()]
    assert len(days) == len({d["day"] for d in days}) == 64
    groups = {k: [r for d in days for r in d["inventory"] if r["arm"] == k] for k in "AB"}
    result = dict(sha256=hashlib.sha256(raw.encode()).hexdigest())
    for arm, rows in groups.items():
        assert len(rows) == len({identity(r) for r in rows})
        result[arm] = dict(waiting=waiting(rows), policies={
            sl: dict(**summarize(rows, i), economy=economy(days, arm + sl)) for i, sl in enumerate("ABCD")})
    result["EA"] = economy(days, "EA")
    assert [x["gross"] for x in result["EA"]["trades"] if x["day"] == "2026-08-14"] == [-1]
    assert result["B"]["waiting"]["pending"]["branches"] == 5
    assert result["B"]["policies"]["A"]["blocked"] == dict(branches=6, events=4, candidates=6, dates=4)
    for day in days:
        for r in day["inventory"]:
            c = r["comparison"]
            assert not c["canonicalAdmissionPermitted"] and not c["entryAuthorized"]
            assert all(s["known"] <= r["at"] and (not s["lost"] or s["lost"] <= r["at"]) for s in r["stops"])
            for i in range(4):
                x = pick(r, i)
                assert not x["pivot"] or x["pivot"]["confirmedAtUtc"] <= x["at"]
                if x["geometry"]:
                    g = x["geometry"]
                    assert x["target"]["ids"] and g["stop"] == x["pivot"]["price"]
                    assert g["target"] == x["target"]["price"]
                    assert g["rewardPoints"] > 0 and g["riskPoints"] > 0
                    assert abs(g["rewardToRisk"] - g["rewardPoints"] / g["riskPoints"]) < 1e-8
            w = c["wait"]
            if w:
                assert r["stopReason"] == "AllBroken"
                assert not w["decision"] or (not w["peers"] and r["resolved"] and w["decision"]["pivot"] == w["frozen"])
                if w["fresh"]:
                    assert r["at"] < w["frozen"]["confirmedAtUtc"] <= w["pullback"] < w["fresh"]
            if r["key"].startswith("20260720/AH") and r["arm"] == "B":
                g = pick(r, 0)["geometry"]
                assert not r["resolved"] and r["at"][11:16] == "14:57"
                assert (g["entryReference"], g["stop"], g["target"], g["riskPoints"], g["rewardPoints"]) == (
                    28731, 28892.1, 28697.7, 161.1, 33.3)
        for s in day["results"]:
            x = s["outcome"]
            if not x or not x["entryUtc"]:
                continue
            if s["arm"] != "EA":
                options = [pick(r, "ABCD".index(s["arm"][1])) for r in day["inventory"]
                           if r["resolved"] and r["arm"] == s["arm"][0]]
                frozen, = [v for v in options if v["geometry"] and v["at"] == x["availableAtUtc"]
                           and v["pivot"]["id"] == x["stopPivotId"] and v["target"]["ids"] == x["targetReferenceIds"]]
                assert (frozen["pivot"]["price"], frozen["target"]["price"]) == (x["stop"], x["target"])
                assert delay(frozen["at"], x["entryUtc"]) == 1
    for date, arm, expected in [
            ("2026-10-02", "AA", (30920.1, 31049.3, 30882.6, 0.290248)),
            ("2026-10-07", "BA", (31042.7, 30976.6, 31097.3, 0.826021))]:
        x, = [s["outcome"] for d in days if d["day"] == date for s in d["results"] if s["arm"] == arm]
        assert (x["entryPrice"], x["stop"], x["target"], round(x["grossR"], 6)) == expected
    print(json.dumps(result, sort_keys=True, separators=(",", ":"), allow_nan=False))


if __name__ == "__main__":
    main()
