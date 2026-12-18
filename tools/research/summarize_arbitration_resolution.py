"""Verify joins against frozen evidence and summarize branch observations, without simulating trades."""
from collections import Counter
from hashlib import sha256
import json
from pathlib import Path
import sys

DOCS = Path("docs/research")
BASE = "nasdaq-arbitration-resolution-v1"
TIED = "TriggerArbitrationUnresolved"


def load(name, seal):
    text = (DOCS / (name + ".ndjson")).read_text(encoding="utf-8")
    assert sha256(text.encode()).hexdigest() == seal
    return {row["day"]: row for row in map(json.loads, text.splitlines())}


def counts(candidates):
    branches = [p for c in candidates for p in c["paths"]]
    result = dict(candidates=len(candidates), days=len({c["key"][:8] for c in candidates}),
                  branches=len(branches), terminal=Counter(p["final"]["state"] for p in branches),
                  assertions=Counter(p["kind"] for p in branches for _ in p["assertions"]),
                  events=Counter(p["kind"] for p in branches),
                  targets=Counter(c["target"]["status"] for c in candidates))
    for field in ("fvg", "pullback", "realignment", "invalidated", "geometry"):
        ids = [c["key"] for c in candidates for p in c["paths"] if p["final"][field]]
        result[field] = dict(branches=len(ids), candidates=len(set(ids)), days=len({k[:8] for k in ids}))
    return result


def main():
    days = load(BASE, "4cdb4ed18fe27903aa9cc2f1a3693a564d32a89d76e3f4b4fe3771fb5f2d6cc2")
    study = load("nasdaq-integrated-development-v1-sessions", "57798ddb0c7323a9b572ae87ad34a3071587b7ae9ec7cc406b067e1acfe9bacb")
    stages = load("nasdaq-directional-models-v1-stages", "86cc50a87d6e155c20fee8076a5526d1fec0f968cd800c359ebc32ebaaa1a0af")
    directions = load("nasdaq-directional-models-v1-paired", "04429def04e407b4b567d46df7d8e6671f0cd4449f41c9297ac80370669ecb6b")
    assert set(days) == {d for d, s in study.items() if any(c["stop"] == TIED for c in s["candidates"])}
    assert sum(c["equality"] for s in study.values() for c in s["candidates"]) == 47
    assert sum(c["resolved"] for s in study.values() for c in s["candidates"]) == 46
    assert sum(c["confirmed"] for s in study.values() for c in s["candidates"]) == 74
    assert study["2026-10-02"]["integrated"]["outcome"]["status"] == "TakeProfit"
    sessions = {}
    for day, session in days.items():
        baseline = study[day]
        assert not session["reserved"] and session["outcome"] is None
        assert baseline["integrated"]["reservedAtUtc"] is None
        assert session["trace"] == stages[day]["trace"] and session["hash"] == stages[day]["packet"]
        original = {c["candidateId"]: c for c in baseline["candidates"]}
        affected = session["affected"]
        assert sorted(original) == sorted(c["key"] for c in affected + session["peers"])
        diagnostics = {}
        for c in affected:
            key = c["key"]
            assert original[key]["stop"] == TIED and original[key]["crossing"] == c["crossing"]["candle"]["openTimeUtc"]
            stage = stages[day]["rows"][key]
            assert c["asOfUtc"] == stage["confirm"] == c["evaluatedM5"]["candle"]["closeTimeUtc"]
            assert c["crossing"]["availableAtUtc"] < c["asOfUtc"]
            assert c["anchor"]["availableAtUtc"] <= c["asOfUtc"]
            claims = [a for p in c["paths"] for a in p["assertions"]]
            assert sorted(a["confirmationId"] for a in claims) == sorted(stage["claims"])
            assert all(a["availableAtUtc"] == c["asOfUtc"] for a in claims)
            paired = next(r for r in directions[day]["paired"] if r["candidateId"] == key)
            diagnostic = next(o for o in paired["observations"] if o["stage"] == "Confirmation")
            assert diagnostic["t"] == c["asOfUtc"] and diagnostic["arms"]["E"] == "Bypass"
            diagnostics[key] = diagnostic["arms"]
            for path in c["paths"]:
                final = path["final"]
                assert not final["geometry"]
                times = [final[field] for field in ("fvg", "pullback", "realignment") if final[field]]
                assert times == sorted(times) and all(c["asOfUtc"] < t for t in times)
                assert not final["invalidated"] or all(t < final["invalidated"] for t in times)
                if final["realignment"]:
                    assert c["target"]["status"] == "Tracking"
        independent = [c for c in affected if c["resolution"]["independent"]]
        sessions[day] = dict(peers=len(session["peers"]), affected=len(affected),
                             shared=sum(c["resolution"]["shared"] for c in affected),
                             independent=counts(independent), diagnostics=diagnostics, conflicts=session["conflicts"],
                             attempts=0, outcome=None)
    all_ties = [c for s in days.values() for c in s["affected"]]
    observed = [c for c in all_ties if c["resolution"]["independent"]]
    result = dict(sessions=sessions, allDiagnostics=counts(all_ties), independent=counts(observed),
                  trackingOnly=counts([c for c in observed if c["target"]["status"] == "Tracking"]),
                  excluded=counts([c for c in all_ties if not c["resolution"]["independent"]]))
    output = json.dumps(result, sort_keys=True, indent=2) + "\n"
    if len(sys.argv) == 2:
        with Path(sys.argv[1]).open("x", encoding="utf-8", newline="\n") as file:
            file.write(output)
    else:
        assert (DOCS / (BASE + "-metrics.json")).read_text(encoding="utf-8") == output


if __name__ == "__main__":
    main()
