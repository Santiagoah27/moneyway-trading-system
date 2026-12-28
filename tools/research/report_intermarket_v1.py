"""Offline attribution from previously recorded trades. Never connects to JForex."""
from collections import defaultdict
from datetime import datetime
from decimal import Decimal
from statistics import mean
import json
import sys

from pathlib import Path

# Reuse the existing private NumPy environment. No historical inputs live in stats.
if sys.platform == "win32":
    sys.path.append(str(Path("C:/MoneyWay/session/nq-structural-resumption-v1-e507be86/stats")))
import numpy as np

from acquire_intermarket_v1 import Grid, PIN, VAULT, frozen, queries
from intermarket_v1 import (ARMS, DOC, STATION, WINDOWS, c, check, digest, opening,
                            projection, read, traces, tsv)

SIGNS = ("aligned", "contrary", "neutral", "ND")


def archive(completion):
    meta, plan = frozen()
    receipt = read(VAULT / "complete.json")
    check(digest(receipt) == completion, "Completion pin")
    end = json.loads(receipt)
    release = read(STATION / "release.json")
    check(end["freeze"] == json.loads(release)["freeze"] == PIN and
          end["queries"] == meta["calls"] and end["binding"] == digest(release), "Release")
    previous = meta["seal"]
    pairs = defaultdict(list)
    for q in queries(plan):
        record = read(VAULT / f"{q.seq}.json")
        body = json.loads(record)
        grant = body["grant"]
        expected = f'{end["run"]} {meta["seal"]} {q.seq} {q.first} {q.last} {q.symbol} BID'
        check(json.loads(read(VAULT / f"{q.seq}.grant")) == grant and grant["request"] == expected
              and grant["run"] == end["run"] and grant["previous"] == previous
              and grant["binding"] == end["binding"] and body["symbol"] == q.symbol
              and body["count"] == q.count, "Receipt chain")
        raw = VAULT / f"{q.seq}.csv"
        _, stats = c.inspect(raw, q, body["sha256"], Grid())
        check(stats["flatZero"] == body["zero"], "Flat count")
        prices = []
        for line in read(raw).decode("ascii").splitlines():
            t, o, _, _, close, activity = line.split(",")
            prices.append((int(t), Decimal(o), Decimal(close), Decimal(activity)))
        pairs[plan[(q.seq-1)//2][1]].append(prices)
        previous = digest(record)
    check(end["last"] == previous, "Receipt tail")
    return pairs


def context(pair, day, instant, direction):
    first = int(opening(day).timestamp())*1000
    elapsed = (datetime.fromisoformat(instant)-opening(day)).total_seconds()
    n = int(elapsed//60)
    check(n > 0 and len(pair) == 2, "Missing prefix")
    positive = True
    returns = []
    for bars in pair:
        check(len(bars) >= n, "Truncated")
        for i, (ts, _, _, v) in enumerate(bars[:n]):
            check(ts == first + i*60000, "Unsynchronized")
            positive &= v > 0
        base = bars[0][1]
        returns.append(100*(bars[n-1][2]-base)/base)
    if not positive or direction not in ("Bullish", "Bearish"):
        return ("ND", "ND", None, None, None, None)
    sign = 1 if direction == "Bullish" else -1
    sp, nq = returns

    def classify(value):
        return "neutral" if value == 0 else "aligned" if value*sign > 0 else "contrary"
    return (classify(sp), classify(nq), float(sp), float(nq), float(sp-nq), float(sign*(sp-nq)))


def observations(pairs):
    cuts, calendar = defaultdict(list), defaultdict(set)
    slots = {(p, d, WINDOWS[j], ARMS[k]): (s, path or {}) for p, d, j, k, s, path in traces()}
    for p, day, window, arm, signal, entry, direction in projection():
        calendar[p].add(day)
        if signal == "-":
            continue
        s, path = slots[p, day, window, arm]
        outcome = s["outcome"] or {}
        r = outcome.get("grossR")
        check(entry != "-" or r is None, "R without opening")
        for cut, at in (("signal", signal), ("entry", entry)):
            if at == "-":
                continue
            sp, nq, a, b, diff, oriented = context(pairs[day], day, at, direction)
            cuts[p, window, arm, cut].append(dict(day=day, at=at, direction=direction,
                opened=int(entry != "-"), reason=s["reason"], sp=sp, nq=nq,
                spPct=a, nqPct=b, delta=diff, oriented=oriented, grossR=r,
                mfe=path.get("mfeR"), mae=path.get("maeR")))
    return cuts, calendar


def avg(values):
    return mean(values) if values else None


def metrics(rows):
    trades = [x for x in rows if x["opened"]]
    r = [x["grossR"] for x in trades if x["grossR"] is not None]
    w, l = [v for v in r if v > 0], [v for v in r if v < 0]
    out = [len(rows), len(trades), len(r), len(w), len(l), r.count(0),
           avg(r), sum(r) if r else None, -sum(w)/sum(l) if l else None, avg(w), avg(l)]
    for key in ("mfe", "mae", "oriented"):
        values = [x[key] for x in trades if x[key] is not None]
        out.extend([len(values), avg(values)])
    return out


def period(pop, row):
    return row["day"][:4 if pop == "P1" else 7]


def prediction(pop, rows):
    """Held-period diagnostic, never a signal or a simulation."""
    periods = np.array([period(pop, x) for x in rows])
    y = np.array([x["grossR"] for x in rows])
    design = np.array([[1., x["nqPct"]*s, x["spPct"]*s] for x in rows
                       for s in [1 if x["direction"] == "Bullish" else -1]])
    errors = []
    for fold in sorted(set(periods)):
        test = periods == fold
        e = []
        for size in (2, 3):
            x = design[:, :size]
            beta, _, rank, _ = np.linalg.lstsq(x[~test], y[~test], rcond=None)
            if rank != size:
                yield [fold, int(test.sum()), None, None, None]
                break
            e.append((x[test] @ beta - y[test])**2)
        else:
            errors.append(np.array(e))
            a, b = map(float, np.mean(e, axis=1))
            yield [fold, int(test.sum()), a, b, a-b]
    if len(errors) == len(set(periods)) and errors:
        a, b = map(float, np.concatenate(errors, axis=1).mean(axis=1))
        yield ["all", len(rows), a, b, a-b]
    else:
        yield ["all", len(rows), None, None, None]


def weights(calendar):
    rng = np.random.default_rng(4190)
    n = len(calendar)
    mat = np.zeros((10000, n), dtype=np.int16)
    indices = np.arange(len(mat))
    for i in range(0, n, 5):
        starts = rng.integers(0, n-4, size=len(mat))
        for j in range(min(5, n-i)):
            mat[indices, starts+j] += 1
    return mat


def contrast(rows, calendar, blocks):
    means, draws, counts = [], [], []
    for sign in SIGNS[:2]:
        group = [x for x in rows if x["sp"] == sign]
        check(len({x["day"] for x in group}) == len(group), "Duplicate date")
        counts.append(len(group))
        means.append(avg([x["grossR"] for x in group]))
        if group:
            w = blocks[:, [calendar.index(x["day"]) for x in group]]
            n = w.sum(axis=1)
            total = w @ [x["grossR"] for x in group]
            draws.append(np.divide(total, n, out=np.full(len(n), np.nan), where=n > 0))
    if len(draws) != 2:
        return counts + [None, 0, None, None]
    diff = draws[0] - draws[1]
    finite = diff[np.isfinite(diff)]
    interval = list(np.percentile(finite, [2.5, 97.5])) if min(counts) > 1 and len(finite) else [None]*2
    return counts + [means[0]-means[1], len(finite)] + interval


def tables(cuts, calendar):
    grouped, comparison, stability, prediction_rows, detail = [], [], [], [], []
    blocks = {p: weights(days) for p, days in calendar.items()}
    for key, events in sorted(cuts.items()):
        p = key[0]
        days = sorted(calendar[p])
        check(len(events) == len({x["day"] for x in events}), "Duplicate reservation")
        detail.extend([*key, *x.values()] for x in events)
        known = [x for x in events if x["sp"] != "ND" and x["grossR"] is not None]
        prediction_rows.extend([*key, *r] for r in prediction(p, known))
        groups = [("all", "all")] + [(s, "all") for s in SIGNS] + [("all", s) for s in SIGNS]
        groups += [(s, n) for s in SIGNS[:3] for n in SIGNS[:3]]
        for sp, nq in groups:
            subset = [x for x in events if sp in ("all", x["sp"]) and nq in ("all", x["nq"])]
            grouped.append([*key, sp, nq, *metrics(subset)])
            for fold in sorted({period(p, x) for x in events}):
                stability.append([*key, sp, nq, fold, *metrics([x for x in subset if period(p, x) == fold])])
        for nq in SIGNS[:3]:
            rows = [x for x in known if x["nq"] == nq]
            comparison.append([*key, nq, *contrast(rows, days, blocks[p])])

    base = "population window arm cut "
    fields = "events opened resolved wins losses zeros meanR totalR PF avgWin avgLoss nMFE meanMFE nMAE meanMAE nDelta meanOrientedPP"

    def encode(header, rows):
        def fmt(x):
            if x is None:
                return "ND"
            if isinstance(x, float):
                check(np.isfinite(x), "Non-finite")
                return f"{x:.9f}"
            return str(x)
        check(all(len(r) == len((base+header).split()) for r in rows), "Columns")
        return tsv(base+header, [[fmt(x) for x in r] for r in rows])

    return {
        "metrics.tsv": encode("sp nq " + fields, grouped),
        "periods.tsv": encode("sp nq period " + fields, stability),
        "contrasts.tsv": encode("nq aligned contrary differenceR defined low high", comparison),
        "errors.tsv": encode("period n mseNQ mseBoth reduction", prediction_rows),
        "contexts.tsv": encode("day at direction opened reason sp nq spPct nqPct deltaPP orientedPP grossR mfeR maeR", detail)
    }


if __name__ == "__main__":
    import monitor
    monitor.resources()
    check(len(sys.argv) == 2, "Expected local completion digest")
    outputs = tables(*observations(archive(sys.argv[1])))
    for name, data in outputs.items():
        # Keep event returns and timestamps private. Publish only aggregates.
        destination = (STATION if name == "contexts.tsv" else DOC) / name
        if not destination.exists():
            c.write(destination, data)
        check(read(destination).replace(b"\r\n", b"\n") == data, "Output drift " + name)
        print(name, digest(data))
    print("Resources", monitor.resources())
