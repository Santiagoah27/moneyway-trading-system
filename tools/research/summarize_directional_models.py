"""Summarize matched documentary observations, never recompute trades."""
import collections
import hashlib
import json
import sys
from pathlib import Path

DOC = Path("docs/research")
BASE = DOC / "nasdaq-directional-models-v1"
STAGES = ["Preparation", "Cross", "Confirmation", "Fvg", "Realignment", "Decision"]
ARMS = ["H4", "Episode", "A", "B1", "B15", "C", "D", "E"]


def summarize(days):
    candidates = [c for d in days for c in d["paired"]]
    result = dict(sessions=len(days), candidates=len(candidates), stages={})
    for stage in STAGES:
        selected = [(c, i) for c in candidates for i, o in enumerate(c["observations"]) if o["stage"] == stage]
        group = dict(n=len(selected), arms={})
        for arm in ARMS:
            counts = collections.Counter()
            transitions = collections.Counter()
            for c, i in selected:
                history = c["observations"]
                o = history[i]
                frozen = history[0]["arms"][arm]
                prev = history[max(0, i - 1)]["arms"][arm]
                ref = o["arms"]["H4"]
                label = o["arms"][arm]
                assert "TemporalAuthenticationRequired" in c["blockers"]
                counts[label] += 1
                passed = arm in o["passes"]
                counts["pass"] += passed
                counts["excluded"] += not passed
                counts["passedStillBlocked"] += passed
                counts["matchedGeometryAmongPasses"] += passed and c["geometry"] is not None
                counts["changedFromPreparation"] += frozen != label
                counts["changedFromPrevious"] += prev != label
                counts["fixedPassAtCut"] += "E" in o["passes"] and frozen in ("Supported", "Bypass")
                if arm != "E":
                    counts["sameAsH4"] += label == ref
                    counts["differentFromH4"] += label != ref
                    counts["oppositeToH4"] += {label, ref} == {"Supported", "Contradicted"}
                    counts["alternativeCoverage"] += ref == "Unavailable" and label != ref
                    counts["incrementalSupport"] += label == "Supported" and ref != label
                    counts["incrementalContradiction"] += label == "Contradicted" and ref != label
                    counts["incrementalIndeterminate"] += label == "Indeterminate" and ref != label
                if i:
                    transitions[prev + ">" + label] += 1
            group["arms"][arm] = dict(counts, transitions=transitions)
        result["stages"][stage] = group
    return result


def main():
    inventory = (DOC / "nasdaq-integrated-development-v1-sessions.ndjson").read_text()
    assert hashlib.sha256(inventory.encode()).hexdigest() == "57798ddb0c7323a9b572ae87ad34a3071587b7ae9ec7cc406b067e1acfe9bacb"
    original = {d["day"]: d for d in map(json.loads, inventory.splitlines())}
    paired = Path(str(BASE) + "-paired.ndjson").read_text()
    days = [json.loads(l) for l in paired.splitlines()]
    assert len(days) == len(original) == 64
    outcomes = []
    for d in days:
        s = original[d["day"]]
        for c, before in zip(d["paired"], s["candidates"], strict=True):
            for key in ("candidateId", "geometry", "blockers", "stop"):
                assert c[key] == before[key]
            decision = c["observations"][-1]
            if decision["stage"] == "Decision":
                outcome = s["integrated"]["outcome"]
                assert decision["t"] == outcome["availableAtUtc"] < outcome["entryUtc"]
                outcomes.append(dict(candidate=c["candidateId"], original=outcome, decision=decision))
    result = dict(pairedSha256=hashlib.sha256(paired.encode()).hexdigest(), outcomes=outcomes,
                  total=summarize(days), months={m: summarize([d for d in days if d["day"][5:7] == m])
                                                for m in ("07", "08", "10")})
    assert len(outcomes) == 1
    assert [result["total"]["stages"][s]["n"] for s in STAGES] == [136, 136, 74, 27, 11, 1]
    text = json.dumps(result, indent=2, sort_keys=True) + "\n"
    if len(sys.argv) == 2:
        with Path(sys.argv[1]).open("x", newline="\n") as output:
            output.write(text)
    else:
        assert text == Path(str(BASE) + "-metrics.json").read_text()


if __name__ == "__main__":
    main()
