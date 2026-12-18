"""Verify and summarize the paired objective replay. No economic or strategy evaluation."""
import hashlib
import json
from collections import Counter
from pathlib import Path
from statistics import median

ROOT = Path(__file__).resolve().parents[2] / "docs/research"
NAME = "nasdaq-session-target-v1"


def read(name):
    return [json.loads(line) for line in (ROOT / (name + ".ndjson")).read_text(encoding="utf8").splitlines()]


def stats(items):
    values = [round(x, 6) for x in items if x is not None]
    return [len(values), min(values), round(median(values), 6), max(values)] if values else [0, None, None, None]


def tracking(row, arm):
    return row["paths"][arm]["price"] is not None


def timing(row, path):
    hit = path["contact"]
    if not hit:
        return "NoObservedContact"
    if not row["confirm"] or hit <= row["confirm"]:
        return "BeforeOrAtConfirmation" if row["confirm"] else "NoConfirmation"
    if not path["branches"]:
        return "NoProgression"
    if all(hit > b["asOfUtc"] for b in path["branches"]):
        return "AfterLimit"
    if not any(b["fvg"] and b["fvg"] < hit for b in path["branches"]):
        return "AwaitingFvg"
    return "AwaitingM1"


def family(row, path):
    return "+".join(sorted({x["sourceTimeframe"] for x in row["levels"] if x["id"] in path["ids"]}))


def contact_status(row, path):
    if not path["contact"]:
        return "NoObservedContact"
    if path["veto"]:
        return "SameCutUnresolved" if path["contact"] == row["confirm"] else "CancelledBeforeConfirmation"
    if not row["confirm"]:
        return "SameCutUnresolved" if row["stop"] == "TargetOrderUnresolved" else "NoConfirmedPath"
    if not path["branches"]:
        return "NoAdmittedBranch"
    if any(b["state"] == "ActiveTargetReached" and b["asOfUtc"] == path["contact"] for b in path["branches"]):
        return "CancelledAtContact"
    return "AfterDocumentaryLimit"


def summarize(rows, i):
    selected = [r for r in rows if tracking(r, i)]
    paths = [r["paths"][i] for r in rows]
    branches = [b for p in paths for b in p["branches"]]
    stages = {}
    for name in ("fvg", "pullback", "aligned", "geometry"):
        def keys(arm):
            return {(r["key"], b["marketEventId"], b["referenceKey"]) for r in rows
                    for b in r["paths"][arm]["branches"] if b[name]}
        current, baseline = keys(i), keys(0)
        stages[name] = dict(branches=len(current), candidates=len({k[0] for k in current}),
                            events=len({k[1] for k in current}), added=sorted(current - baseline),
                            removed=sorted(baseline - current))
    return dict(n=len(rows), chosen=len(selected), statuses=Counter(p["status"] for p in paths),
                dates=len({r["at"][:10] for r in selected}),
                datedPrices=len({(r["at"][:10], r["paths"][i]["price"]) for r in selected}),
                distinctEvents=len({b["marketEventId"] for b in branches}),
                protectionEvents={status: len({b["marketEventId"] for b in branches if b["protection"] == status})
                                  for status in ("StructuralTargetConsumed", "ActiveStructuralStopUnavailable",
                                                 "DocumentaryGeometry")},
                source=Counter(family(r, r["paths"][i]) for r in selected),
                changed=sum(r["paths"][0]["ids"] != r["paths"][i]["ids"] for r in rows),
                switched=sum(tracking(r, 0) and r["paths"][0]["ids"] != r["paths"][i]["ids"] for r in selected),
                selection=stats(p["distance"] for p in paths), confirmation=stats(p["atConfirmation"] for p in paths),
                documentary=stats(b["distance"] for b in branches), veto=sum(p["veto"] for p in paths),
                contacts=Counter(timing(r, r["paths"][i]) for r in selected),
                atContact=Counter(contact_status(r, r["paths"][i]) for r in selected),
                stages=stages, terminal=Counter(b["state"] for b in branches),
                protection=Counter(b["protection"] for b in branches if b["protection"]),
                withoutTarget=sum(b["state"] == "TargetNotEstablished" and not b["aligned"] for b in branches),
                unknownStop=sum(b["protection"] == "ActiveStructuralStopUnavailable" and p["price"] is not None
                                for p in paths for b in p["branches"]),
                noTp=sum(b["protection"] in ("StructuralTargetConsumed", "StructuralTargetUnavailable")
                         and p["price"] is not None for p in paths for b in p["branches"]))


def main():
    days = read(NAME)
    rows = [r for t in days for r in t["inventory"]]
    originals = read("nasdaq-integrated-development-v1-sessions")
    candidates = {c["candidateId"]: c for t in originals for c in t["candidates"]}
    sc = [x for t in read("nasdaq-sc-invalidation-v1") for x in t["affected"]]
    arb = [x for t in read("nasdaq-arbitration-resolution-v1") for x in t["affected"] if x["resolution"]["independent"]]
    assert len(days) == 64 and len(rows) == len(candidates) == 136
    assert set(candidates) == {r["key"] for r in rows}
    assert sum(c["equality"] for c in candidates.values()) == 47
    assert {r["key"] for r in rows if r["independent"]} == {x["key"] for x in arb}
    assert sum(r["resolved"] for r in rows) == 46
    assert sum(bool(r["confirm"]) for r in rows) == 74
    sets = dict(sc24={x["key"] for x in sc if x["status"] == "TargetReachedBeforeSelection"},
                blocked13={x["key"] for x in sc if x["control"]["state"] == "TargetNotEstablished"},
                arb15={x["key"] for x in arb if x["target"]["status"] == "TargetReachedBeforeSelection"})
    assert list(map(len, sets.values())) == [24, 13, 15]
    earlier = {r["key"] for r in rows if r["historical"] and r["historical"] < r["at"]}
    assert sets["blocked13"] <= sets["sc24"] <= earlier
    assert sets["arb15"] <= {r["key"] for r in rows if r["historical"]}
    assert len(earlier) == 48
    audit = {}
    for r in rows:
        assert [p["arm"] for p in r["paths"]] == list("ABCDE")
        if r["historical"]:
            prior = [l for l in r["levels"] if l["id"] in r["considered"]]
            assert min(l["contact"] for l in prior if l["contact"]) == r["historical"]
        audit[r["key"]] = {p["arm"]: contact_status(r, p) for p in r["paths"] if p["price"] is not None}
        for p in r["paths"]:
            if p["price"] is not None:
                assert p["ids"] and p["selectedAtUtc"] >= r["at"]
                assert not p["contact"] or p["contact"] > p["selectedAtUtc"]
            if p["veto"]:
                assert not p["branches"]
            assert all(l["availableAtUtc"] <= r["at"] for l in r["levels"])
            if p["arm"] == "E":
                assert p["ids"] == r["paths"][0]["ids"]
                if p["diagnostic"]:
                    assert not p["price"] and r["historical"][11:16] <= "13:30"
            if p["price"] is not None:
                assert any(l["id"] in p["ids"] and l["price"] == p["price"] for l in r["levels"])
                assert all(not b["aligned"] or not p["contact"] or b["aligned"] < p["contact"]
                           for b in p["branches"])
            if p["arm"] in "BCD" and p["ids"]:
                assert p["selectedAtUtc"] == r["at"]
                for key in p["ids"]:
                    level, = [l for l in r["levels"] if l["id"] == key]
                    assert level["status"] == "Intact" and level["favorable"]
                    assert level["availableAtUtc"] <= r["at"]
    result = dict(sha256=hashlib.sha256((ROOT / (NAME + ".ndjson")).read_text(encoding="utf8").encode()).hexdigest(),
                  contactByCandidate=audit,
                  historicalKeys=sorted(earlier),
                  historicalAfterOpen=sorted(r["key"] for r in rows if r["historical"] and r["historical"][11:16] > "13:30"),
                  fvgOutsideProgression=sorted(r["key"] for r in rows if candidates[r["key"]]["fvg"]
                                               and not any(b["fvg"] for b in r["paths"][0]["branches"])),
                  cohorts={k: sorted(s) for k, s in sets.items()},
                  crossingMinutes=len({r["at"] for r in rows}),
                  scBlockers={p: Counter(b["protection"] or b["state"] for r in rows if r["key"] in sets["blocked13"]
                                         for b in r["paths"][i]["branches"] if b["kind"] == "StructuralChange")
                              for i, p in enumerate("ABCDE")},
                  overlap={k: {n: len(s & group) for n, group in sets.items()} for k, s in sets.items()},
                  union=len(set.union(*sets.values())),
                  historical=Counter("BeforeCreation" if r["historical"] < r["at"] else
                                     "SameMinute" if r["historical"] == r["at"] else "ToAnchor" for r in rows if r["historical"]),
                  inventory={frame: Counter(l["status"] for r in rows for l in r["levels"] if l["sourceTimeframe"] == frame)
                             for frame in ("1h", "H1", "H4")})
    sets.update(comparable={r["key"] for r in rows if r["selection"]}, consumed=earlier,
                primary={r["key"] for r in rows if r["resolved"]}, shared={r["key"] for r in rows if r["independent"]},
                all=set(candidates))
    for name, keys in sets.items():
        group = [r for r in rows if r["key"] in keys]
        result[name] = {p: summarize(group, i) for i, p in enumerate("ABCDE")}
        result[name]["alternatives"] = sorted(r["key"] for r in group if any(tracking(r, i) for i in (1, 2, 3)))
    result["results"] = {}
    for i, arm in enumerate("ABCDE"):
        reserved = {d["day"]: d["results"][i] for d in days if (d["results"][i]["reservation"] or {}).get("reservedAtUtc")}
        result["results"][arm] = reserved
    assert len(result["results"]["A"]) == 2
    assert result["primary"]["A"]["stages"]["aligned"]["branches"] == 11
    assert len(result["fvgOutsideProgression"]) == 4
    assert len(result["consumed"]["alternatives"]) == 26
    assert len(result["blocked13"]["alternatives"]) == 7
    assert result["scBlockers"]["B"] == result["scBlockers"]["D"] == {
        "ActiveStructuralStopUnavailable": 3, "StructuralTargetConsumed": 4, "TargetNotEstablished": 6}
    assert result["primary"]["A"]["stages"]["geometry"]["branches"] == 3
    assert result["shared"]["A"]["stages"]["aligned"]["branches"] == 1
    assert result["sha256"] == "b34d1394bacb702ec7ca664801c183c9a605fdac43c8d270688815e0560d711a"
    assert result["results"]["E"]["2026-07-31"]["reason"] == "ConflictingSetupEvidence"
    assert result["results"]["E"]["2026-08-14"]["outcome"]["grossR"] == -1
    for arm in "ABCDE":
        oct2 = result["results"][arm]["2026-10-02"]["outcome"]
        assert (oct2["entryPrice"], oct2["stop"], oct2["target"]) == (30920.1, 31049.3, 30882.6)
        assert result["results"][arm]["2026-08-24"]["reason"] == "ConflictingSetupEvidence"
        july, = [r for r in rows if r["key"].startswith("20260720/AH")]
        paths = next(p for p in july["paths"] if p["arm"] == arm)
        assert paths["price"] == 28640.5
        assert {b["protection"] or b["state"] for b in paths["branches"]} == {
            "StructuralTargetConsumed", "TriggerContextInvalidated"}
    print(json.dumps(result, separators=(",", ":"), sort_keys=True))


if __name__ == "__main__":
    main()
