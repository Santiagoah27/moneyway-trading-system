"""Two frozen, offline event benchmarks. No orders, raw exports or parameter search."""
from collections import Counter
from datetime import date, timedelta
import json
import math
from pathlib import Path
from statistics import mean

from nasdaq_market_opportunity import audit, c, encode, groups, monitor, np, start

DOC = audit.DOC / "nasdaq-strategic-recovery-batch-v1"
PIN = "8cb806a869e785993f31781969e12cd94a90d2b2f49cd38e61c881f86dfd3e4e"
CLOSED = set("""
2018-12-05 2018-12-25
2019-01-01 2019-01-21 2019-02-18 2019-04-19 2019-05-27 2019-07-04 2019-09-02 2019-11-28 2019-12-25
2020-01-01 2020-01-20 2020-02-17 2020-04-10 2020-05-25 2020-07-03 2020-09-07 2020-11-26 2020-12-25
2021-01-01 2021-01-18 2021-02-15 2021-04-02 2021-05-31 2021-07-05 2021-09-06 2021-11-25
""".split())
EARLY = set("2018-12-24 2019-07-03 2019-11-29 2019-12-24 2020-11-27 2020-12-24 2021-11-26".split())
HALTS = {"2020-03-09": range(4, 20), "2020-03-12": range(5, 21), "2020-03-16": range(16)}
ARMS = ("A", "B")


def bounds(day):
    d = date.fromisoformat(day)
    march = date(d.year, 3, 8)
    nov = date(d.year, 11, 1)
    summer = march + timedelta(days=6-march.weekday()) <= d < nov + timedelta(days=6-nov.weekday())
    opening = start(day) + (0 if summer else 60)*c.MINUTE
    return opening, start(day)+150*c.MINUTE, opening + (210 if day in EARLY else 390)*c.MINUTE


def gap(opening, previous):
    x = math.log(opening/previous)
    return -1 if x >= .002 else 1 if x <= -.002 else 0


def expansion(bar, upper, lower):
    o, h, low = bar[:3]
    if o >= upper:
        return 1
    if o <= lower:
        return -1
    if h >= upper and low <= lower:
        return None
    return 1 if h >= upper else -1 if low <= lower else 0


def measure(arm, day, bids, asks, active, previous):
    """Times are offsets from the regular open. Post-decision gaps cannot undo it."""
    n = len(bids)
    c.check(arm in ARMS and n == len(asks) == len(active) and n >= 3, "Window")
    row = dict(state=None, reason=None, side=None, signal=None, entry=None, known=None,
               gross=None, spreadAdjusted=None, favorable=None, adverse=None)

    def finish(state, reason, known):
        return dict(row, state=state, reason=reason, known=known)

    def interruption(i):
        if i in HALTS.get(day, ()):
            return "CashHalt"
        return None if active[i] else "Inactive"

    if arm == "A" and previous is None:
        return finish("Unknown", "PreviousClose", 0)
    for i in range(1 if arm == "A" else n-2):
        if interruption(i):
            return finish("Unknown", interruption(i), i+1)
        opening = bids[0][0]
        if arm == "A":
            side = gap(opening, previous)
        else:
            side = expansion(bids[i], opening*math.exp(.005), opening*math.exp(-.005))
        if side is None:
            return finish("Unknown", "DoubleTouch", i+1)
        if side:
            break
    else:
        return finish("NoEvent", "BelowGap" if arm == "A" else "NoTimelyTouch", i+1)

    row.update(side="BUY" if side == 1 else "SELL", signal=i+1)
    entry = i+2
    for k in (i+1, entry):
        if interruption(k):
            return finish("Unknown", interruption(k), k+1)
    row.update(entry=entry)
    for k in range(entry+1, n):
        if interruption(k):
            return finish("Censored", interruption(k), k+1)
    base = bids[entry][0]
    factor = 10000/base
    gross = side*(bids[-1][3]-base)
    adjusted = bids[-1][3]-asks[entry][0] if side == 1 else base-asks[-1][3]
    high = max(x[1] for x in bids[entry:])-base
    low = base-min(x[2] for x in bids[entry:])
    c.check(adjusted <= gross and min(high, low) >= 0, "Spread or excursion")
    row.update(gross=gross*factor, spreadAdjusted=adjusted*factor,
               favorable=(high if side == 1 else low)*factor, adverse=(low if side == 1 else high)*factor)
    return finish("Resolved", "Time", n)


def prior_close(previous_day, blocks, mask):
    if previous_day is None:
        return None
    last = bounds(previous_day)[2]-c.MINUTE
    for origin, lines in blocks:
        offset = (last-origin)//c.MINUTE
        if 0 <= offset < len(lines):
            stamp, _, _, _, price, _ = lines[offset].split(b",")
            c.check(int(stamp) == last, "Prior close")
            return float(price) if mask[(last-c.FIRST)//c.MINUTE] else None
    raise RuntimeError("Previous close outside retained blocks")


def evaluate():
    contract = c.read(DOC / "protocol.md").replace(b"\r\n", b"\n")
    c.check(c.digest(contract) == PIN and audit.CALENDAR.encode() in contract and
            audit.INDEX.encode() in contract, "Protocol")
    days = audit.checked_table(audit.CAL, audit.CALENDAR)
    dates = [r["dayBogota"] for r in days]
    c.check(dates == sorted(set(dates)) and CLOSED | EARLY <= set(dates)
            and Counter(r["cycle"] for r in days) == {"C2": 260, "C3": 261, "C4": 261}, "Calendar")
    mask = audit.private_activity()
    index = c.read(audit.ARCHIVE.parent / "custody-index.json")
    c.check(c.digest(index) == audit.INDEX and len(mask)*2 == 3154680, "Archive")
    hashes = json.loads(index)["quarantine"]
    results = []
    previous_day = None
    blocks = []
    for q in c.schedule(audit.SOURCE / "proposed-blocks.tsv"):
        monitor.resources()
        name = f"{(q.seq+1)//2:02}.sealed/{q.side}.csv"
        raw = c.read(audit.ARCHIVE / name)
        c.check(c.digest(raw) == hashes[name], "Block drift")
        if q.side == "BID":
            bid = raw.splitlines()
            blocks = blocks[-1:] + [(q.first, bid)]
            continue
        ask = raw.splitlines()
        for r in days:
            day = r["dayBogota"]
            first, end, close = bounds(day)
            if not q.first <= first <= q.last:
                continue
            info = dict(day=day, cycle=r["cycle"], previousDay=previous_day)
            if day in CLOSED:
                results.append(dict(info, openBogota=None, **{a: None for a in ARMS}))
                continue
            c.check(end-c.MINUTE <= q.last and first < end <= close, "Window boundary")
            previous = prior_close(previous_day, blocks, mask)
            i = (first-q.first)//c.MINUTE
            j = (first-c.FIRST)//c.MINUTE
            n = (end-first)//c.MINUTE
            bars = []
            for block in (bid, ask):
                window = []
                for k, line in enumerate(block[i:i+n]):
                    ts, *data = line.split(b",")
                    c.check(int(ts) == first+k*c.MINUTE, "Clock")
                    window.append(tuple(map(float, data)))
                bars.append(window)
            info["openBogota"] = audit.clock(660-n)
            for arm in ARMS:
                info[arm] = measure(arm, day, *bars, mask[j:j+n], previous)
            results.append(info)
            previous_day = day
    c.check([r["day"] for r in results] == dates, "Population loss")
    return results


def economic(values):
    if not values:
        return dict(meanBp=None, sumBp=None, pf=None, ddBp=None)
    level = peak = dd = 0.
    for x in values:
        level += x
        peak = max(peak, level)
        dd = max(dd, peak-level)
    losses = -sum(x for x in values if x < 0)
    return dict(meanBp=mean(values), sumBp=level,
                pf=sum(x for x in values if x > 0)/losses if losses else None, ddBp=dd)


def resolved(rows, arm):
    return [(r["day"], r[arm]) for r in rows if r[arm] and r[arm]["state"] == "Resolved"]


def summarize(rows, arm):
    opened = [r[arm] for r in rows if r[arm]]
    states = Counter(x["state"] for x in opened)
    done = [x for _, x in resolved(rows, arm)]
    base = dict(dates=len(rows), closed=len(rows)-len(opened), sessions=len(opened),
                noEvent=states["NoEvent"], unknown=states["Unknown"],
                signals=sum(x["signal"] is not None for x in opened),
                entries=sum(x["entry"] is not None for x in opened),
                censored=states["Censored"], resolved=len(done), buys=sum(x["side"] == "BUY" for x in done))
    c.check(base["entries"] == len(done)+base["censored"] and
            base["entries"]+base["unknown"]+base["noEvent"] == len(opened), "Accounting")
    for key in ("favorable", "adverse"):
        base[key+"MeanBp"] = mean(x[key] for x in done) if done else None
    for key in ("gross", "spreadAdjusted"):
        values = [x[key] for x in done]
        yield dict(model=key, **base, wins=sum(x > 0 for x in values),
                   losses=sum(x < 0 for x in values), **economic(values))


def sensitivities(rows, arm):
    pairs = [(d, x["spreadAdjusted"]) for d, x in resolved(rows, arm)]
    for k, cost in ((0, 1), (0, 2), (1, 0), (3, 0)):
        omitted = [d for d, _ in sorted(pairs, key=lambda p: -p[1])[:k]]
        values = [x-cost for d, x in pairs if d not in omitted]
        yield dict(extraBp=cost, removed=k, excluded=",".join(omitted) or "-",
                   n=len(values), **economic(values))


def bootstrap(rows, length, repetitions=49999):
    # Matched calendar draws. Missing outcomes add no observations to either arm's mean.
    n = len(rows)
    data = np.zeros((n, 4))
    for i, row in enumerate(rows):
        for j, arm in enumerate(ARMS):
            if row[arm] and row[arm]["state"] == "Resolved":
                data[i, 2*j:2*j+2] = (1, row[arm]["spreadAdjusted"])
    rng = np.random.Generator(np.random.PCG64(20261203))
    starts = rng.integers(0, n-length+1, (repetitions, math.ceil(n/length)), dtype=np.int32)
    cumulative = np.vstack([np.zeros(4), data.cumsum(axis=0)])
    widths = np.minimum(length, n-np.arange(starts.shape[1])*length)
    batches = []
    for i in range(0, repetitions, 256):
        idx = starts[i:i+256]
        batches.append((cumulative[idx+widths]-cumulative[idx]).sum(axis=1))
    draws = np.concatenate(batches)
    for j, arm in enumerate(ARMS):
        count, total = draws[:, 2*j:2*j+2].T
        sample = total[count > 0]/count[count > 0]
        lo, hi = np.percentile(sample, [1.25, 98.75]) if len(sample) else (None, None)
        yield dict(arm=arm, block=length, defined=len(sample), undefined=repetitions-len(sample),
                   lowerBp=lo, upperBp=hi)


def decision(summary, stress, intervals):
    passing = []
    for arm in ARMS:
        lows = [r["lowerBp"] for r in intervals if r["period"] == "All" and r["arm"] == arm]
        cycles = [r["meanBp"] for r in summary if r["period"] in ("C2", "C3", "C4")
                  and r["arm"] == arm and r["model"] == "spreadAdjusted"]
        robust = [r["meanBp"] for r in stress if r["period"] == "All" and r["arm"] == arm
                  and (r["extraBp"] == 2 or r["removed"] == 3)]
        c.check((len(lows), len(cycles), len(robust)) == (2, 3, 2), "Incomplete decision")
        if all(x is not None and x > 0 for x in lows+cycles+robust):
            passing.append((min(lows), arm))
    passing.sort(reverse=True)
    if not passing or len(passing) == 2 and passing[0][0] == passing[1][0]:
        return "Close"
    return passing[0][1]


def reports(rows):
    stats, stress, intervals, details, masks = [], [], [], [], []
    for item in rows:
        for arm in ARMS:
            row = item[arm]
            label = dict(day=item["day"], cycle=item["cycle"], arm=arm,
                         openBogota=item["openBogota"], previousDay=item["previousDay"] if arm == "A" else None)
            info = {k: row[k] if row else None for k in ("state", "reason", "side", "signal", "entry", "known")}
            if not row:
                info.update(state="Closed", reason="Calendar")
            masks.append(dict(label, **info))
            details.append(dict(masks[-1], **{k: row[k] if row else None
                                 for k in ("gross", "spreadAdjusted", "favorable", "adverse")}))
    for period, subset in groups(rows):
        monitor.resources()
        annual = period in ("All", "C2", "C3", "C4")
        for arm in ARMS:
            stats.extend(dict(period=period, arm=arm, **s) for s in summarize(subset, arm))
            if annual:
                stress.extend(dict(period=period, arm=arm, **s) for s in sensitivities(subset, arm))
        if annual:
            for size in (5, 10):
                monitor.resources()
                intervals.extend(dict(period=period, **s) for s in bootstrap(subset, size))
    tables = dict(periods=stats, sensitivity=stress, uncertainty=intervals, availability=masks, private=details)
    return decision(stats, stress, intervals), {name+".tsv": encode(table) for name, table in tables.items()}


def main():
    c.check(np.__version__ == "2.5.5", "NumPy")
    initial = monitor.resources()
    monitor.guard(initial, True)
    print("Start", initial, PIN, flush=True)
    verdict, results = reports(evaluate())
    vault = monitor.STATION.parent / "nq-strategic-recovery-batch-v1-69a0140b"
    vault.mkdir(exist_ok=True)
    c.directory(vault)
    hashes = {}
    for name, data in results.items():
        path = (vault if name == "private.tsv" else DOC)/name
        if not path.exists():
            c.write(path, data)
        c.check(c.read(path).replace(b"\r\n", b"\n") == data, "Drift " + name)
        hashes[name] = c.digest(data)
    seal = dict(version=1, protocol=PIN, custody=audit.INDEX, calendar=audit.CALENDAR, verdict=verdict,
                scriptLF=c.digest(c.read(Path(__file__).resolve()).replace(b"\r\n", b"\n")), outputsLF=hashes)
    print(c.report(DOC / "evidence.json", seal), verdict, monitor.resources())


if __name__ == "__main__":
    main()
