"""Descriptive Development-only persistence study. No simulated trades or provider calls."""
from collections import Counter
from datetime import datetime, timedelta, timezone
import json
import math
from pathlib import Path
import sys

import audit_nasdaq_interruption_eligibility as audit
from audit_nasdaq_interruption_eligibility import c, monitor

# Existing offline NumPy installation only.
sys.path.append(str(monitor.STATION.parent / "nq-structural-resumption-v1-e507be86/stats"))
import numpy as np

DOC = audit.DOC / "nasdaq-market-opportunity-v1"
PROTOCOL = "58cc2d5a9ea06d06830a58d296e3cb0e810b5495ad191d9653935e7cb5a6ad51"
BOGOTA = timezone(timedelta(hours=-5))
DIRECTIONS = {1: "BUY", -1: "SELL", 0: "Neutral", None: "Unknown"}
QUANTILES = [0, 5, 25, 50, 75, 95, 100]


def start(day):
    local = datetime.fromisoformat(day + "T08:30").replace(tzinfo=BOGOTA)
    return int(local.timestamp()) * 1000


def initial(bids, active):
    c.check(len(bids) == len(active) == 5, "Expected first five M1")
    if not all(active):
        return None
    change = bids[4][3] - bids[0][0]
    return int(change > 0) - int(change < 0)


def observe(day, cycle, bids, asks, active):
    c.check(len(bids) == len(asks) == len(active) == 150, "Window size")
    side = initial(bids[:5], active[:5])
    base = bids[4][3]
    factor = 10000 / base
    outcome = all(active[4:])
    point_spread = asks[4][3] - base if active[4] else None
    row = dict(day=day, cycle=cycle, direction=DIRECTIONS[side], inactiveFirst=active[:5].count(0),
               inactiveLater=active[5:].count(0), spreadPoints=point_spread,
               spreadBp=point_spread*factor if active[4] else None, endSpreadPoints=None,
               endSpreadBp=None, marketBp=None, orientedBp=None, favorableBp=None, adverseBp=None)
    if active[-1] and active[4]:
        row["endSpreadPoints"] = asks[-1][3] - bids[-1][3]
        row["endSpreadBp"] = row["endSpreadPoints"] * factor
    if outcome:
        row["marketBp"] = (bids[-1][3]-base)*factor
        if side:
            high = max(0., max(x[1] for x in bids[5:])-base) * factor
            low = max(0., base-min(x[2] for x in bids[5:])) * factor
            row["orientedBp"] = side * row["marketBp"]
            row["favorableBp"], row["adverseBp"] = (high, low) if side > 0 else (low, high)
    return row


def sessions():
    text = c.read(DOC / "protocol.md").replace(b"\r\n", b"\n")
    c.check(c.digest(text) == PROTOCOL and audit.INDEX.encode() in text and
            audit.CALENDAR.encode() in text, "Frozen contract")
    calendar = audit.checked_table(audit.CAL, audit.CALENDAR)
    days = [r["dayBogota"] for r in calendar]
    c.check(days == sorted(set(days)) and Counter(r["cycle"] for r in calendar) ==
            {"C2": 260, "C3": 261, "C4": 261} and sum(d.startswith("2020-03") for d in days) == 22,
            "Population")
    active = audit.private_activity()
    c.check(len(active)*2 == 3154680, "Archive extent")
    index = c.read(audit.ARCHIVE.parent / "custody-index.json")
    c.check(c.digest(index) == audit.INDEX, "Custody")
    hashes = json.loads(index)["quarantine"]
    # Keep only one pair of blocks plus the 782 derived observations.
    result = []
    for q in c.schedule(audit.SOURCE / "proposed-blocks.tsv"):
        monitor.resources()
        name = f"{(q.seq+1)//2:02}.sealed/{q.side}.csv"
        raw = c.read(audit.ARCHIVE / name)
        c.check(c.digest(raw) == hashes[name], "Block drift")
        if q.side == "BID":
            bids = raw.splitlines()
            continue
        asks = raw.splitlines()
        for r in calendar:
            day = r["dayBogota"]
            t = start(day)
            if not q.first <= t <= q.last:
                continue
            c.check(t+149*c.MINUTE <= q.last, "Unexpected split window")
            i, j = (t-q.first)//c.MINUTE, (t-c.FIRST)//c.MINUTE
            pair = []
            for block in (bids, asks):
                values = []
                for k, line in enumerate(block[i:i+150]):
                    stamp, *fields = line.split(b",")
                    c.check(int(stamp) == t+k*c.MINUTE, "Clock")
                    values.append(tuple(map(float, fields)))
                pair.append(values)
            result.append(observe(day, r["cycle"], *pair, active[j:j+150]))
    c.check([r["day"] for r in result] == days, "Calendar conservation")
    return result


def contributions(rows):
    # Calendar rows without a pair contribute neither an outcome nor a denominator.
    def one(r):
        x = r["orientedBp"]
        if x is None:
            return [0]*7
        y = r["marketBp"]
        return [1, int(r["direction"] == "BUY"), int(y > 0), int(y < 0), int(x > 0), x, y]
    return np.asarray([one(r) for r in rows], dtype=float)


def estimates(sums):
    n, buy, up, down, hits, oriented, market = sums.T
    with np.errstate(invalid="ignore", divide="ignore"):
        share = buy/n
        rate = 100*hits/n
        baseline = 100*(share*up/n+(1-share)*down/n)
        gross = oriented/n
        lift = gross - (2*share-1)*market/n
    return dict(continuityPct=rate, independentPct=baseline, excessPp=rate-baseline,
                meanOrientedBp=gross, gainOverDriftBp=lift)


def bootstrap(rows, length, repetitions=49999):
    n = len(rows)
    rng = np.random.Generator(np.random.PCG64(20261203))
    values = contributions(rows)
    # Sum contiguous blocks in batches. The last block is truncated to the calendar length.
    cumulative = np.vstack([np.zeros(7), values.cumsum(axis=0)])
    starts = rng.integers(0, n-length+1, size=(repetitions, math.ceil(n/length)), dtype=np.int32)
    widths = np.minimum(length, n-np.arange(starts.shape[1])*length)
    samples = []
    for i in range(0, repetitions, 256):
        idx = starts[i:i+256]
        samples.append((cumulative[idx+widths]-cumulative[idx]).sum(axis=1))
    actual = estimates(values.sum(axis=0))
    for metric, sample in estimates(np.concatenate(samples)).items():
        valid = sample[np.isfinite(sample)]
        lo, hi = np.percentile(valid, [2.5, 97.5]) if len(valid) else (None, None)
        yield dict(block=length, metric=metric, estimate=actual[metric], defined=len(valid),
                   undefined=repetitions-len(valid), low95=lo, high95=hi)


def ratio(a, b):
    return 100*a/b if b else None


def summary(rows):
    counts = Counter(r["direction"] for r in rows)
    market = [r["marketBp"] for r in rows if r["marketBp"] is not None]
    paired = [r for r in rows if r["orientedBp"] is not None]
    n = len(paired)
    hits = sum(r["orientedBp"] > 0 for r in paired)
    ties = sum(r["orientedBp"] == 0 for r in paired)
    return dict(dates=len(rows), **{d: counts[d] for d in DIRECTIONS.values()},
                marketKnown=len(market), up=sum(x > 0 for x in market), down=sum(x < 0 for x in market),
                unchanged=market.count(0), paired=n, missingAfterDirection=counts["BUY"]+counts["SELL"]-n,
                continuation=hits, reversal=n-hits-ties, tie=ties,
                **estimates(contributions(rows).sum(axis=0)))


def sensitivity(rows):
    known = [r for r in rows if r["orientedBp"] is not None]
    high = max(known, key=lambda r: r["orientedBp"])["day"]
    low = min(known, key=lambda r: r["orientedBp"])["day"]
    for label, omit in [("none", []), ("max", [high]), ("min", [low]), ("both", [high, low])]:
        retained = [r for r in rows if r["day"] not in omit]
        yield dict(exclusion=label, datesRemoved=",".join(omit) or "-", **summary(retained))


def select(rows, name):
    if name == "Market":
        return [r for r in rows if r["marketBp"] is not None]
    return [r for r in rows if r["orientedBp"] is not None and name in ("Both", r["direction"])]


def distribution(rows):
    for name in ("Market", "Both", "BUY", "SELL"):
        subset = select(rows, name)
        fields = ["marketBp"] if name == "Market" else [
            "orientedBp", "favorableBp", "adverseBp", "spreadPoints", "spreadBp",
            "endSpreadPoints", "endSpreadBp"]
        for field in fields:
            data = [r[field] for r in subset]
            quantiles = np.percentile(data, QUANTILES) if data else [None]*len(QUANTILES)
            yield dict(group=name, metric=field, n=len(data), mean=np.mean(data) if data else None,
                       **{f"p{q}": x for q, x in zip(QUANTILES, quantiles, strict=True)})


def sides(rows):
    for name in ("Both", "BUY", "SELL"):
        subset = select(rows, name)
        if not subset:
            continue
        other = summary(rows)
        n = len(subset)
        base = {"BUY": ratio(other["up"], other["marketKnown"]),
                "SELL": ratio(other["down"], other["marketKnown"]),
                "Both": other["independentPct"]}[name]
        yield dict(group=name, n=n, hits=sum(r["orientedBp"] > 0 for r in subset),
                   continuityPct=ratio(sum(r["orientedBp"] > 0 for r in subset), n),
                   baselinePct=base, meanBp=np.mean([r["orientedBp"] for r in subset]),
                   absMoveWithinSpread=sum(abs(r["orientedBp"]) <= r["spreadBp"] for r in subset),
                   favorableWithinSpread=sum(r["favorableBp"] <= r["spreadBp"] for r in subset),
                   positiveBeyondSpread=sum(r["orientedBp"] > r["spreadBp"] for r in subset))


def groups(rows):
    yield "All", rows
    for cycle in ("C2", "C3", "C4"):
        subset = [r for r in rows if r["cycle"] == cycle]
        yield cycle, subset
        months = sorted({r["day"][:7] for r in subset})
        c.check(len(months) == 12 and months[0].endswith("-12") and months[-1].endswith("-11"), "Cycle")
        for i in range(2):
            yield cycle+f"-H{i+1}", [r for r in subset if r["day"][:7] in months[6*i:6*i+6]]
        for m in months:
            yield m, [r for r in subset if r["day"].startswith(m)]


def encode(records):
    def fmt(x):
        if x is None or isinstance(x, float) and math.isnan(x):
            return "ND"
        if isinstance(x, float):
            c.check(math.isfinite(x), "Non-finite")
            return f"{x:.9f}"
        return x
    return audit.table([{k: fmt(x) for k, x in r.items()} for r in records])


def reports(rows):
    periods, directions, stats, extremes, intervals = [], [], [], [], []
    for label, subset in groups(rows):
        monitor.resources()
        periods.append(dict(period=label, **summary(subset)))
        directions.extend(dict(period=label, **s) for s in sides(subset))
        if label in ("All", "C2", "C3", "C4"):
            stats.extend(dict(period=label, **s) for s in distribution(subset))
            extremes.extend(dict(period=label, **s) for s in sensitivity(subset))
            for length in (5, 10):
                monitor.resources()
                intervals.extend(dict(period=label, **s) for s in bootstrap(subset, length))
    return {name+".tsv": encode(data) for name, data in
            [("periods", periods), ("directions", directions), ("distribution", stats),
             ("extremes", extremes), ("uncertainty", intervals)]}


def main():
    c.check(np.__version__ == "2.5.5", "NumPy release")
    initial = monitor.resources()
    monitor.guard(initial, True)
    print("Start", initial, "contract", PROTOCOL, flush=True)
    rows = sessions()
    vault = monitor.STATION.parent / "nq-market-opportunity-v1-a1ffd75e"
    vault.mkdir(exist_ok=True)
    c.directory(vault)
    outputs = reports(rows)
    outputs["sessions.tsv"] = encode(rows)
    hashes = {}
    for name, data in outputs.items():
        path = (vault if name == "sessions.tsv" else DOC) / name
        if not path.exists():
            c.write(path, data)
        c.check(c.read(path).replace(b"\r\n", b"\n") == data, "Result drift " + name)
        hashes[name] = c.digest(data)
    print(c.report(vault / "evidence.json", dict(protocol=PROTOCOL, calendar=audit.CALENDAR,
          custody=audit.INDEX, outputsLF=hashes)))
    print("End", monitor.resources())


if __name__ == "__main__":
    main()
