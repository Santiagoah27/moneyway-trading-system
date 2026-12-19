"""Summarize sealed V2 Development replays. Never synthesize orders from branch counts."""
from collections import Counter, defaultdict
from datetime import datetime
from hashlib import sha256
import json
from pathlib import Path

from summarize_structural_exit import economy, stats

ROOT = Path(__file__).resolve().parents[2] / "docs/research"
BASE = "nasdaq-integrated-development-v2"
STAGES = ("confirmed", "resolved", "fvg", "pullback", "aligned", "geometry", "attempt")


def read(file, checksum=None):
    data = (ROOT / file).read_text(encoding="utf8")
    digest = sha256(data.encode()).hexdigest()
    if checksum:
        assert checksum == digest
    return digest, [json.loads(line) for line in data.splitlines()]


def by_day(records):
    index = {d["day"]: d for d in records}
    assert len(index) == len(records) == 64
    return index


def minutes(start, end):
    return int((datetime.fromisoformat(end) - datetime.fromisoformat(start)).total_seconds() / 60)


def classify(row):
    if row["attempt"]:
        return row["result"]
    return "ReservationUnavailable" if row["geometry"] else row["terminal"]


def outcome(arm):
    return arm["outcome"] or {}


def entry(arm):
    return outcome(arm).get("entryUtc")


def bucket(days, code):
    rows = [r for d in days for r in d[code]["rows"]]
    funnel = {"crossing": len(rows), "objective": sum(r["objective"]["price"] is not None for r in rows),
              **{k: sum(bool(r[k]) for r in rows) for k in STAGES}}
    funnel["protected"] = sum(bool(r["stop"]) for r in rows)
    funnel["pricedTarget"] = sum(bool(r["tp"] and r["tp"]["price"] is not None) for r in rows)
    funnel["objectiveOnResolved"] = sum(bool(r["objective"]["ids"] and r["resolved"]) for r in rows)
    series = []
    stops = defaultdict(set)
    deepest = Counter()
    signals = []
    for d in days:
        arm = d[code]
        series.append(dict(day=d["day"], results=[dict(arm=code, outcome=arm["outcome"],
                           reservation=dict(reservedAtUtc=arm["reserved"]), reason=arm["reason"])]))
        for r in arm["rows"]:
            if not (r["attempt"] and entry(arm)):
                stops[classify(r)].add(d["day"])
        if not entry(arm):
            stage = next((k for k in reversed(STAGES) if any(r[k] for r in arm["rows"])), None)
            deepest[stage or ("crossing" if arm["rows"] else "none")] += 1
        else:
            r, = [r for r in arm["rows"] if r["attempt"]]
            x = outcome(arm)
            assert x["stopPivotId"] == r["stop"]["id"] and x["targetReferenceIds"] == r["tp"]["ids"]
            assert r["geometry"]["stop"] == x["stop"] and r["geometry"]["target"] == x["target"]
            assert minutes(r["aligned"], entry(arm)) == 1 and r["aligned"] == arm["reserved"]
            signals.append(dict(day=d["day"], key=r["key"], planned=r["geometry"]["rewardToRisk"],
                                    episode=r["episode"], window=r["window"], preparation=r["preparation"],
                                    triggerValidity=r["triggerValidity"], excursion=arm["excursion"],
                                    duration=minutes(entry(arm), x["exitEvidenceCloseUtc"]) if x["exitEvidenceCloseUtc"] else None))
    financial = economy(series, code)
    financial.update(perSession=financial["gross"] / len(days) if financial["resolved"] else None,
                     signals=signals, net=None, costs=None)
    reasons = Counter(classify(r) for r in rows)
    return dict(sessions=len(days), funnel=funnel,
                dates={k: sum(any(r[k] for r in d[code]["rows"]) for d in days) for k in ("crossing", *STAGES)},
                planned=stats(r["geometry"]["rewardToRisk"] for r in rows if r["geometry"]),
                objectiveStates=Counter(r["objective"]["status"] for r in rows),
                preparation=Counter(r["preparation"] for r in rows),
                episode=Counter(r["episode"] for r in rows),
                daysWithUnsupportedPreparation=len({r["key"][:8] for r in rows if r["preparation"] != "DirectionSupported"}),
                blockers={k: [reasons[k], len(v)] for k, v in sorted(stops.items())},
                abstentionByLastStage=deepest, economy=financial)


def compare(days, left, right):
    session_counts, candidate_counts, records = Counter(), Counter(), {}
    for day in days:
        a, b = day[left], day[right]
        changes = {}
        flags = set()
        for x, y in zip(a["rows"], b["rows"], strict=True):
            for k in ("key", "known", "anchors", "active", "confirmed", "claims", "resolved", "episode"):
                assert x[k] == y[k]
            if left + right == "AB":
                assert x["objective"] == y["objective"]
            delta = []
            ox, oy = x["objective"], y["objective"]
            if ox != oy:
                delta.append("objective")
                if bool(ox["ids"]) != bool(oy["ids"]):
                    delta.append("addedObjective" if oy["ids"] else "lostObjective")
                elif ox["price"] != oy["price"] or ox["ids"] != oy["ids"]:
                    delta.append("objectiveIdentity")
                else:
                    delta.append("objectiveStatusOrTime")
            for k in ("fvg", "pullback", "aligned", "stop", "tp", "geometry", "attempt", "terminal", "result"):
                u, v = x[k], y[k]
                if k == "tp":
                    u, v = [{n: z[n] for n in ("ids", "state", "price")} if z else None for z in (u, v)]
                if u != v:
                    delta.append(k)
                    if k in ("geometry", "aligned", "attempt") and bool(u) != bool(v):
                        delta.append(("added" if v else "lost") + k.title())
            if classify(x) == classify(y) and not (x["attempt"] and entry(a)):
                candidate_counts["unchangedBlocker"] += 1
            if not delta:
                candidate_counts["unchanged"] += 1
                continue
            assert delta[0] in ("objective", "tp", "attempt", "result"), delta
            if delta[0] == "objective":
                at = min(t for t in [ox["selectedAt"], oy["selectedAt"]] if t)
            elif delta[0] == "tp":
                at = x["aligned"] or y["aligned"]
            else:
                at = min(t for t in [a["reserved"], b["reserved"]] if t)
            changes[x["key"]] = dict(at=at, fields=delta, before=classify(x), after=classify(y))
            candidate_counts.update(delta)
            flags.update(delta)
        if a["reserved"] != b["reserved"]:
            flags.add("newReservation" if not a["reserved"] else "lostReservation" if not b["reserved"] else "movedReservation")
        if entry(a) != entry(b):
            flags.add("newEntry" if not entry(a) else "lostEntry" if not entry(b) else
                      "earlierEntry" if entry(b) < entry(a) else "laterEntry")
        if a["outcome"] != b["outcome"]:
            flags.add("outcome")
        if a["reason"] != b["reason"]:
            flags.add("reason")
        if not flags:
            flags.add("unchanged")
        session_counts.update(flags)
        def summary(z):
            return dict(brackets=sum(bool(x["geometry"]) for x in z["rows"]),
                        reserved=z["reserved"], entry=entry(z), reason=z["reason"],
                        gross=outcome(z).get("grossR"))
        records[day["day"]] = dict(first=min((c["at"] for c in changes.values()), default=None),
                                   changes=changes, flags=sorted(flags), before=summary(a), after=summary(b))
    return dict(candidates=candidate_counts, sessions=session_counts, dates=records)


def audit(days):
    _, control = read("nasdaq-integrated-development-v1-sessions.ndjson",
                      "57798ddb0c7323a9b572ae87ad34a3071587b7ae9ec7cc406b067e1acfe9bacb")
    _, tps = read("nasdaq-structural-tp-v1.ndjson",
                  "0de37e48cdb813488ac9ba0854e36a8a5dc7d5e709316454d157b1e392eaf7e9")
    _, sl = read("nasdaq-stop-synchronization-v1.ndjson",
                 "9e1441a0a871123139810d45d676af25a7f645f7f6ff7179f8102a4f7dea709c")
    _, equality = read("nasdaq-structural-equality-audit-v1.ndjson",
                       "80f491a2dfdc740a639dfa527ad599cc3c2493a5e3b1a95ad24f2480d483106f")
    v1, tp, stop = map(by_day, (control, tps, sl))
    equal = {x["candidateId"] for x in equality}
    assert len(equal) == 47
    assert {"20260703", "20260708", "20260814", "20261006"} <= {k[:8] for k in equal}
    missing = {r["key"]: r["resolved"] for d in sl for r in d["inventory"]
               if r["arm"] == "B" and r["stopReason"] == "AllBroken"}
    assert len(missing) == 6
    for k in "ABC":
        rows = {r["key"]: r for d in days for r in d[k]["rows"]}
        assert len(rows) == 136
        assert equal == {r["key"] for r in rows.values() if r["terminal"] == "StructuralAvailabilityUnavailable"}
        assert not rows[next(key for key in rows if key.startswith("20260720/AH"))]["resolved"]
        if k == "C":
            for key, resolved in missing.items():
                r = rows[key]
                assert r["resolved"] == resolved and not r["geometry"] and not r["attempt"]
                assert not resolved or r["terminal"] == "ActiveStructuralStopUnavailable"
    for d in days:
        date = d["day"]
        assert d["controls"] == v1[date]["controls"] and max(d["controls"]) < 15
        assert d["horizon"] == v1[date]["horizon"]
        for k, code in zip("ABC", ("AA", "AB", "BB"), strict=True):
            arm = d[k]
            frozen, = [x for x in tp[date]["results"] if x["arm"] == code]
            assert (frozen["reservation"] or {}).get("reservedAtUtc") == arm["reserved"], (date, k)
            assert frozen["outcome"] == arm["outcome"], (date, k)
            assert arm["reserved"] is None or frozen["reason"] == arm["reason"]
            for r in arm["rows"]:
                if r["geometry"]:
                    assert r["resolved"] and r["aligned"] < date + "T16:30"
                    assert r["stop"]["confirmedAtUtc"] <= r["aligned"] and r["tp"]["ids"]
                    assert r["objective"]["contact"] is None or r["objective"]["contact"] > r["aligned"]
                    assert r["geometry"]["riskPoints"] > 0 and r["geometry"]["rewardPoints"] > 0
        if date == "2026-08-14":
            loss, = [x for x in stop[date]["results"] if x["arm"] == "EA"]
            assert loss["outcome"]["grossR"] == -1
        if date == "2026-10-02":
            assert round(outcome(d["A"])["grossR"], 6) == 0.290248
        if date == "2026-10-07":
            assert round(outcome(d["B"])["grossR"], 6) == 0.826021


def main():
    digest, records = read(BASE + ".ndjson")
    days = [dict(d, **{a["arm"]: a for a in d["arms"]}) for d in records]
    assert len(by_day(days)) == 64
    assert Counter(d["day"][:7] for d in days) == {"2026-07": 21, "2026-08": 21, "2026-10": 22}
    audit(days)
    result = dict(sha256=digest, arms={k: bucket(days, k) for k in "ABC"},
                  months={m: {k: bucket([d for d in days if d["day"].startswith(m)], k) for k in "ABC"}
                          for m in ("2026-07", "2026-08", "2026-10")},
                  paired={pair: compare(days, *pair) for pair in ("AB", "BC", "AC")})
    print(json.dumps(result, sort_keys=True, separators=(",", ":"), allow_nan=False))


if __name__ == "__main__":
    main()
