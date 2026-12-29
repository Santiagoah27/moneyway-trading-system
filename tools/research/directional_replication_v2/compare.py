"""Summarize existing labels and reproduced aggregates. Never reads a quote file."""
from collections import defaultdict
import csv
import hashlib
import io
import json
from pathlib import Path
from statistics import mean, median

SESSION = Path("C:/MoneyWay/session")
ST = SESSION / "nq-direction-v2-049caa0f"
DOC = Path(__file__).resolve().parents[3] / "docs/research"
TARGET = DOC / "nasdaq-independent-directional-replication-v2"
PIN = "4f16c0a5e969743becffb7d90a4de3954e5cffb570dcd2d265a0af3665fdcc89"


def check(ok):
    if not ok:
        raise ValueError("Publication gate")


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def verified():
    meta = json.loads((ST/"verified.json").read_bytes())
    release = (ST/"release.json").read_bytes()
    admission = (ST/"admission.json").read_bytes()
    check(sha((ST/"manifest.json").read_bytes()) == PIN == json.loads(release)["manifest"])
    check(json.loads(admission)["release"] == sha(release))
    check(json.loads(admission)["archive"] == sha((ST/"quarantine/complete.json").read_bytes()))
    first = (ST/"pass-1.json").read_bytes()
    check(first == (ST/"pass-2.json").read_bytes() and meta["hashes"] == [sha(first)]*2)
    check(sha(admission) == meta["admission"] == json.loads(first)["admission"])
    result = json.loads(first)["results"]
    check(result["overall"]["nominal"] == 1305 and len(result["cycles"]) == 5)
    return result


def discovery():
    p = SESSION/"nq-opening-range-state-v1-1f1bcc13/private.tsv"
    raw = p.read_bytes().replace(b"\r\n", b"\n")
    check(sha(raw) == "2d62930e60405f998069169efc6af6c9d17ca0ae188652781ad002c2cdfa8d9b")
    groups = defaultdict(list)
    weights = defaultdict(float)
    for row in csv.DictReader(io.StringIO(raw.decode()), delimiter="\t"):
        if row["status"] != "Observed":
            continue
        signed = float(row["d"]) * (1 if int(row["up"]) else -1)
        state = row["state"]
        check(state in ("High", "Reference") and not int(row["flat"]))
        item = (state, signed, float(row["s"]))
        day = row["day"]
        month = day[:7]
        year, m = map(int, month.split("-"))
        index = (year-2018)*12+m-12
        for key in ("all", f"year-{1+index//12}", f"semester-{1+index//6:02}", month):
            groups[key].append(item)
        weights[day] = signed/(343 if state == "High" else -402)
    check(len(groups["all"]) == 745 and len(weights) == 745)
    for length in (10, 7):
        scores = defaultdict(float)
        for d, w in weights.items():
            scores[d[:length]] += w
        best = max(scores, key=scores.get)
        retained = [item for day, item in zip(weights, groups["all"], strict=True) if not day.startswith(best)]
        print("Discovery withdrawal", length, best, round(summarize(retained)["delta"], 6))
    return {k: summarize(g) for k, g in groups.items()}


def summarize(rows):
    def stats(g):
        if not g:
            return dict(n=0)
        signed = [r for _, r, _ in g]
        return dict(n=len(g), up=mean(x > 0 for x in signed), mean=mean(signed), median=median(signed),
                    spread=mean(s for _, _, s in g), adjusted=mean(r-s for _, r, s in g))
    h, r = [stats([x for x in rows if x[0] == state]) for state in ("High", "Reference")]
    return dict(high=h, reference=r, unconditional=stats(rows),
                delta=h["mean"]-r["mean"] if h["n"] and r["n"] else None)


def tabulate():
    r = verified()
    dev = discovery()
    rep = {"all": r["overall"]}
    for key, name in (("cycles", "year"), ("halves", "half"), ("semesters", "semester")):
        entries = r[key] if isinstance(r[key], list) else [r[key][k] for k in sorted(r[key])]
        for i, row in enumerate(entries, 1):
            rep[f"{name}-{i:02}" if key == "semesters" else f"{name}-{i}"] = row
    rep.update(r["months"])
    buf = io.StringIO()
    writer = csv.writer(buf, delimiter="\t", lineterminator="\n")
    cols = ("n", "up", "mean", "median", "spread", "adjusted", "proxy")
    writer.writerow(["population", "period", "deltaBp"]+[k+"_"+c for k in ("high", "ref", "all") for c in cols])
    def fmt(x):
        return "ND" if x is None else x if isinstance(x, int) else f"{x:.8f}"
    for name, periods in (("Discovery", dev), ("Replication", rep)):
        for k, v in sorted(periods.items()):
            groups = [v[key] for key in ("high", "reference", "unconditional")]
            check(groups[0]["n"]+groups[1]["n"] == groups[2]["n"])
            writer.writerow([name, k, fmt(v["delta"])]+[fmt(x.get(f)) for x in groups for f in cols])
        print(name, periods["all"])
        for freq in ("year-", "semester-", "20"):
            values = [x["delta"] for k, x in sorted(periods.items()) if k.startswith(freq)]
            data = [v for v in values if v is not None]
            print(freq, len(values), len(data), sum(v > 0 for v in data), min(data), max(data))
    return buf.getvalue().encode()


if __name__ == "__main__":
    data = tabulate()
    file = TARGET/"periods.tsv"
    if file.exists():
        check(file.read_bytes().replace(b"\r\n", b"\n") == data)
    else:
        with file.open("xb") as f:
            f.write(data)
    print("Periods", sha(data))
