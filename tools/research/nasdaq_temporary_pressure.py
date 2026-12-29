"""Offline, one-shot Development study. Never submit or simulate orders."""
from collections import Counter, defaultdict
from datetime import datetime, timezone
from decimal import Decimal
import json
import os
from pathlib import Path
from statistics import median
import time

import nasdaq_closing_pressure as prior
from nasdaq_closing_pressure import ARCHIVES, MIN, audit, avg, c, encode, fs, monitor, np

DOC = audit.DOC / "nasdaq-temporary-pressure-v1"
PRIVATE = Path(os.environ["LOCALAPPDATA"]) / "MoneyWay-TemporaryPressure-2c8a4d0a"
PIN = "3e7ffc818953f60c5d85ba74e7887287a3ff9946589e8b786bb4a527acd054bd"
METRICS = ("sessionBp", "vsMarketBp", "vsOrdinaryBp", "vsOrdinaryMidBp")
WINDOW, HOLD = 15, 30


def slots(n):
    return range(WINDOW, n-HOLD, WINDOW)


def required(days):
    for day, start, n in days:
        if n:
            yield from range(start, start+n*MIN, MIN)


def classify(bars):
    """First coherent block. Decimal arithmetic preserves ties on both tests."""
    for t in slots(len(bars)):
        block = bars[t-WINDOW:t]
        if not all(block):
            return "MissingSignal", t, None, None, None
        marks = [(block[0][0], block[0][4])] + [(b[3], b[5]) for b in block]
        quotes = [(Decimal(str(b)), Decimal(str(a))) for b, a in marks]
        mid = [(b+a)/2 for b, a in quotes]
        delta = mid[-1]-mid[0]
        if delta**2 <= sum((b-a)**2 for a, b in zip(mid, mid[1:])):
            continue
        spread = [a-b for b, a in quotes]
        excess = spread[-1]-median(spread[:-1])
        return ("Wide" if excess > 0 else "Ordinary", t, "BUY" if delta < 0 else "SELL",
                float(abs(delta)*10000/mid[0]), float(excess))
    return "NoEvent", slots(len(bars))[-1], None, None, None


def mid(bar):
    return (bar[3]+bar[5])/2


def endpoints(bars, t):
    entry, last = bars[t+1], bars[t+HOLD]
    if not entry or not last:
        return None
    b, a, z, y = entry[0], entry[4], last[3], last[5]
    scale = 20000/(b+a)
    return (z-a)*scale, (b-y)*scale


def measure(bars, t, side):
    entry, last = bars[t+1], bars[t+HOLD]
    row = dict(state="MissingEntry" if not entry else "Censored" if not last else "Resolved",
               **dict.fromkeys(("gross", "adjusted", "friction", "bid", "ask", "mfe", "mae",
                                "backBp", "backRatio", "complete", "recovered", "timeMin")))
    if row["state"] != "Resolved":
        return row
    sign = 1 if side == "BUY" else -1
    b, a, z, y = entry[0], entry[4], last[3], last[5]
    initial, final = (b+a)/2, mid(last)
    unit = 10000/initial
    gross = sign*(final-initial)*unit
    value = endpoints(bars, t)[side == "SELL"]
    cost = (a-b+y-z)*unit/2
    c.check(cost >= -1e-9 and abs(gross-cost-value) < 1e-8, "Crossing identity")
    origin = (bars[t-WINDOW][0]+bars[t-WINDOW][4])/2
    turn = mid(bars[t-1])
    recovery = sign*(final-turn)
    path = bars[t+1:t+HOLD+1]
    row.update(gross=gross, adjusted=value, friction=cost, bid=sign*(z-b)*unit,
               ask=sign*(y-a)*unit, backBp=recovery*10000/turn,
               backRatio=recovery/abs(origin-turn), complete=int(all(path) and bool(bars[t])))
    if all(path):
        changes = [0.] + [sign*(mid(bar)-initial)*unit for bar in path]
        row.update(mfe=max(changes), mae=-min(changes))
    if row["complete"]:
        elapsed = next((i for i, bar in enumerate([bars[t]]+path, 1)
                        if sign*(mid(bar)-origin) >= 0), None)
        row.update(recovered=int(elapsed is not None), timeMin=elapsed)
    return row


def observe(days, data, archive):
    for day, start, n in days:
        bars = [None if k in fs.CASH_HALTS.get(day, ()) else data[start+k*MIN] for k in range(n)]
        kind, t, side, size, excess = classify(bars) if n else ("Closed", None, None, None, None)
        yield dict(day=day, archive=archive, cycle=int(day[:4])-int(day[5:7] < "12"),
                   minutes=n, startUtcMs=start, kind=kind, t=t, side=side, sizeBp=size,
                   excessPoints=excess), bars


def evaluate(observations):
    count = Counter(r["kind"] for r, _ in observations)
    c.check(count["Wide"] and count["Ordinary"], "Spread states not observable")
    rows, pool = [], defaultdict(list)
    empty = dict.fromkeys(measure([None]*46, 15, "SELL"))
    for i, (record, bars) in enumerate(observations):
        r = record.copy()
        if r["side"]:
            r.update(measure(bars, r["t"], r["side"]))
        else:
            r.update(empty | {"state": r["kind"]})
        rows.append(r)
        for t in slots(len(bars)):
            values = endpoints(bars, t)
            if values is not None:
                pool[r["archive"], t].append((i, *values))
    return rows, pool


def resolved(rows, kind="Wide"):
    return [r for r in rows if r["kind"] == kind and r["state"] == "Resolved"]


def known(r):
    return r["kind"] in ("Ordinary", "NoEvent") or (r["kind"] == "Wide" and r["state"] == "Resolved")


def summary(name, rows):
    kinds = Counter(r["kind"] for r in rows)
    opened = len(rows)-kinds["Closed"]
    n = sum(map(known, rows))
    wide = [r for r in rows if r["kind"] == "Wide"]
    trades = resolved(rows)
    ordinary = resolved(rows, "Ordinary")
    times = [r["timeMin"] for r in trades if r["recovered"]]
    valid = sum(r["complete"] for r in trades)
    def mean(key, part=trades):
        return avg([r[key] for r in part if r[key] is not None])
    def pct(a, b):
        return 100*a/b if b else None
    def session(key):
        return sum(r[key] for r in trades)/n if n else None
    return dict(period=name, dates=len(rows), opened=opened, early=sum(r["minutes"]==210 for r in rows),
                missing=kinds["MissingSignal"], noEvent=kinds["NoEvent"], ordinary=kinds["Ordinary"],
                ordinaryResolved=len(ordinary), ordinaryBp=mean("adjusted", ordinary),
                wide=len(wide), frequencyPct=pct(len(wide), opened),
                missingEntry=sum(r["state"] == "MissingEntry" for r in wide),
                censored=sum(r["state"] == "Censored" for r in wide), known=n,
                coveragePct=pct(n, opened), resolutionPct=pct(len(trades), len(wide)),
                sizeBp=mean("sizeBp"), excessPoints=mean("excessPoints"),
                grossBp=mean("gross"), costBp=mean("friction"), bidBp=mean("bid"), askBp=mean("ask"),
                grossSessionBp=session("gross"), sessionBp=session("adjusted"),
                mfeBp=mean("mfe"), maeBp=mean("mae"), paths=sum(r["mfe"] is not None for r in trades),
                backBp=mean("backBp"), backRatio=mean("backRatio"), complete=valid, recovered=len(times),
                recoveryPct=pct(len(times), valid), medianMin=median(times) if times else None,
                inWait=sum(x == 1 for x in times), **fs.stats(trades, "adjusted"))


def positions(rows):
    groups = defaultdict(lambda: ([], []))
    for i, r in enumerate(rows):
        if r["state"] == "Resolved":
            groups[r["archive"], r["t"], r["side"]][r["kind"] == "Ordinary"].append(i)
    return [(k, *v) for k, v in groups.items() if v[0]]


def anchors(sizes, left, right, direction):
    # Search in each direction, resolving ties by date. No prices after T in matching.
    order = np.array(sorted(right, key=lambda i: direction*sizes[i]), dtype=int)
    indices = np.searchsorted(direction*sizes[order], direction*sizes[left])
    return order, indices


def neighbour(weights, plan):
    order, indices = plan
    n = len(order)
    first = np.where(weights[:, order] > 0, np.arange(n), n)
    next_valid = np.minimum.accumulate(first[:, ::-1], axis=1)[:, ::-1]
    loc = np.pad(next_valid, ((0, 0), (0, 1)), constant_values=n)[:, indices]
    return np.append(order, -1)[loc]


class Controls:
    """All records are indexed by nominal date. Weights repeat whole days, not independent pairs."""
    def __init__(self, rows, pool):
        self.values = np.array([[r["adjusted"], r["gross"]] for r in rows], dtype=float)
        self.known = np.array(list(map(known, rows)))
        self.sizes = np.array([r["sizeBp"] for r in rows], dtype=float)
        self.groups = []
        for (archive, t, side), wide, ordinary in positions(rows):
            ids, buy, sell = zip(*pool[archive, t])
            self.groups.append((wide, list(ids), np.array(buy if side == "BUY" else sell),
                                *(anchors(self.sizes, wide, ordinary, d) for d in (-1, 1))))

    def compute(self, weights, ledger=None):
        total = np.zeros((len(weights), 6))
        for wide, ids, outcomes, low, high in self.groups:
            w = weights[:, wide]
            market_w = weights[:, ids]
            base = np.divide(market_w @ outcomes, market_w.sum(1), out=np.zeros(len(w)),
                             where=market_w.sum(1) > 0)
            lo, hi = neighbour(weights, low), neighbour(weights, high)
            match = (lo >= 0) & (hi >= 0)
            span = self.sizes[hi]-self.sizes[lo]
            f = np.divide(self.sizes[wide]-self.sizes[lo], span, out=np.zeros_like(span),
                          where=match & (span > 0))
            ctrl = self.values[lo]+f[:, :, None]*(self.values[hi]-self.values[lo])
            actual = self.values[wide]
            total[:, 0] += w.sum(1)
            total[:, 1] += w @ actual[:, 0]
            total[:, 2] += w.sum(1)*base
            total[:, 3] += (w*match).sum(1)
            total[:, 4:] += (w[:, :, None]*np.where(match[:, :, None], actual-ctrl, 0)).sum(1)
            if ledger is not None:
                for j, i in enumerate(wide):
                    ledger[i]["marketBp"] = float(base[0])
                    ledger[i]["marketN"] = len(ids)
                    if match[0, j]:
                        ledger[i].update(lowDay=ledger[lo[0, j]]["day"], highDay=ledger[hi[0, j]]["day"],
                                         highWeight=float(f[0, j]), ordinaryBp=float(ctrl[0,j,0]),
                                         ordinaryGrossBp=float(ctrl[0,j,1]))
        a, b, d, k, diff, mid_diff = total.T
        with np.errstate(invalid="ignore", divide="ignore"):
            result = np.column_stack((b/weights[:, self.known].sum(1), (b-d)/a, diff/k, mid_diff/k))
        return result


def bootstrap(model, lengths, point, guard, reps=9999):
    for size in (5, 10):
        rng = np.random.Generator(np.random.PCG64(20261203))
        draws = []
        for first in range(0, reps, 128):
            guard()
            n = min(reps-first, 128)
            weights = np.zeros((n, sum(lengths)))
            offset = 0
            for length in lengths:
                start = rng.integers(length-size+1, size=(n, (length+size-1)//size))
                days = (start[:, :, None]+np.arange(size)).reshape(n, -1)[:, :length]
                np.add.at(weights, (np.arange(n)[:, None], days+offset), 1)
                offset += length
            draws.append(model.compute(weights))
        for key, theta, column in zip(METRICS, point, np.vstack(draws).T, strict=True):
            valid = column[np.isfinite(column)]
            se = float(np.std(valid, ddof=1)) if len(valid) > 1 else None
            low, high = (2*theta-np.percentile(valid, [95, 5]) if len(valid) and np.isfinite(theta)
                         else (None, None))
            yield dict(block=size, metric=key, estimate=theta, undefined=reps-len(valid), lower95=low,
                       upper95=high, se=se, mde80=2.486475*se if se is not None else None)


def comparison(name, rows):
    trades = resolved(rows)
    matched = [r for r in trades if r["lowDay"]]
    def mean(part, key):
        return avg([r[key] for r in part])
    def delta(part, key, base):
        return avg([r[key]-r[base] for r in part])
    return dict(period=name, wide=len(trades), bilateralBp=mean(trades, "adjusted"),
                marketBp=mean(trades, "marketBp"), vsMarketBp=delta(trades, "adjusted", "marketBp"),
                paired=len(matched), wideBp=mean(matched, "adjusted"), ordinaryBp=mean(matched, "ordinaryBp"),
                vsOrdinaryBp=delta(matched, "adjusted", "ordinaryBp"), wideMidBp=mean(matched, "gross"),
                ordinaryMidBp=mean(matched, "ordinaryGrossBp"),
                vsOrdinaryMidBp=delta(matched, "gross", "ordinaryGrossBp"))


def stress(rows):
    trades = resolved(rows)
    if not trades:
        return
    for x in (1, 2):
        pnl = [r["adjusted"]-x for r in trades]
        yield dict(case=f"Extra{x}bp", n=len(pnl), sessionBp=sum(pnl)/sum(map(known,rows)),
                   **fs.economic(pnl))
    monthly = defaultdict(float)
    for r in trades:
        monthly[r["day"][:7]] += r["adjusted"]
    best = max(trades, key=lambda r:r["adjusted"])["day"]
    worst = min(trades, key=lambda r:r["adjusted"])["day"]
    month = max(monthly, key=monthly.get)
    for reason, label in [("Best",best), ("Worst",worst), ("Month",month)] + [
            ("Cycle", str(y)) for y in range(2013,2021)]:
        kept = [r for r in rows if not (str(r["cycle"]) == label if reason == "Cycle"
                                        else r["day"].startswith(label))]
        pnl = [r["adjusted"] for r in resolved(kept)]
        n = sum(map(known, kept))
        yield dict(case=f"Without{reason}-{label}", n=len(pnl), sessionBp=sum(pnl)/n if n else None,
                   **fs.economic(pnl))


def decision(summary_by_name, comparisons, intervals, checks, blocks, common_blocks):
    total = summary_by_name["All"]
    if any(summary_by_name[k]["coveragePct"] < 95 for k in ["All", *map(str, range(2013,2021))]):
        return "CoverageBlocked"
    if (comparisons[0]["paired"] < 60 or min(blocks, common_blocks) < 30
            or (total["resolutionPct"] or 0) < 90 or any(r["undefined"] for r in intervals)):
        return "Insufficient"
    if ((total["pf"] or 0) <= 1 or min(total["bidBp"], total["askBp"]) <= 0
            or any((summary_by_name[k]["sessionBp"] or 0) <= 0
                   for k in (*ARCHIVES, "FirstHalf", "SecondHalf"))
            or any((r["sessionBp"] or 0) <= 0 for r in checks if not r["case"].startswith("WithoutWorst"))):
        return "EconomicOrStabilityVeto"
    if all(r["lower95"] > 0 for r in intervals):
        return "ExploratorySupportPendingSupportReview"
    if any(all(r["upper95"] <= 0 for r in intervals if r["metric"] == key) for key in METRICS):
        return "Contradicted"
    return "Inconclusive"


def reports(rows, pool, lengths, guard, reps=9999):
    for row in rows:
        row.update(dict.fromkeys(("marketBp","marketN","lowDay","highDay","highWeight",
                                  "ordinaryBp","ordinaryGrossBp")))
    model = Controls(rows, pool)
    point = model.compute(np.ones((1,len(rows))), rows)[0]
    names = ["All", *ARCHIVES, "FirstHalf", "SecondHalf", *map(str, range(2013,2021))]
    groups = [rows, rows[:lengths[0]], rows[lengths[0]:],
              [r for r in rows if r["cycle"] < 2017], [r for r in rows if r["cycle"] >= 2017]]
    groups.extend([r for r in rows if r["cycle"] == y] for y in range(2013,2021))
    totals = {k:summary(k, group) for k,group in zip(names,groups,strict=True)}
    comps = [comparison(k, group) for k,group in zip(names,groups,strict=True)]
    expected = [totals["All"]["sessionBp"]] + [comps[0][k] for k in METRICS[1:]]
    c.check(np.allclose(point, np.array(expected, dtype=float), equal_nan=True), "Point check")
    intervals = list(bootstrap(model, lengths, point, guard, reps))
    checks = list(stress(rows))
    chunks = [resolved(p[i:i+5]) for p in groups[1:3] for i in range(0,len(p)-4,5)]
    blocks = sum(bool(chunk) for chunk in chunks)
    paired_blocks = sum(any(r["lowDay"] for r in chunk) for chunk in chunks)
    verdict = decision(totals, comps, intervals, checks, blocks, paired_blocks)
    trades = resolved(rows)
    wins = sorted((r["adjusted"] for r in trades if r["adjusted"] > 0), reverse=True)
    controls = Counter()
    for r in trades:
        if r["lowDay"]:
            controls[r["lowDay"]] += 1-r["highWeight"]
            controls[r["highDay"]] += r["highWeight"]
    meta = dict(decision=verdict, blocks=blocks, pairedBlocks=paired_blocks,
                controlDays=sum(x > 0 for x in controls.values()),
                largestControlWeight=max(controls.values(), default=None),
                topFiveWinFraction=sum(wins[:5])/sum(wins) if wins else None)
    tables = {"periods.tsv":encode(totals.values()), "comparisons.tsv":encode(comps),
              "uncertainty.tsv":encode(intervals),
              "sensitivity.tsv":encode(checks) if checks else b"case\tn\tsessionBp\tmeanBp\tsumBp\tpf\tddBp\n"}
    return tables, encode(rows), meta


def run():
    started = time.monotonic()
    samples = []

    def guard():
        samples.append(monitor.resources()[:3])
        c.check(time.monotonic()-started < 1800, "Time budget")

    def plan():
        sources = [Path(__file__), Path(__file__).parents[2]/"tests/tools/test_nasdaq_temporary_pressure.py"]
        sources.extend(Path(x.__file__) for x in (prior, fs, audit, c, monitor))
        sources.extend(Path(__file__).with_name(f"nasdaq_{k}.py") for k in ("market_opportunity","recovery_batch"))
        return dict(contract=prior.lf(DOC/"contract.md"), numpy=np.__version__,
                    sourceLF={p.name:prior.lf(p) for p in sources})

    guard()
    c.directory(PRIVATE)
    frozen = plan()
    c.check(frozen["contract"] == PIN and np.__version__ == "2.5.5", "Freeze")
    c.write(PRIVATE/"freeze.json", json.dumps(frozen, sort_keys=True).encode())
    for attempt in (1,2):
        guard()
        c.check(plan() == frozen, "Drift")
        c.write(PRIVATE/f"pass{attempt}.started", datetime.now(timezone.utc).isoformat().encode())
        calendars = [list(prior.calendar(early)) for early in (True,False)]
        prior.validate_calendar(calendars)
        observations = []
        for archive, early, days in zip(ARCHIVES, (True,False), calendars, strict=True):
            data = prior.quotes(early, days, guard, select=required)
            guard()
            observations.extend(observe(days, data, archive))
            del data
            guard()
        print("States before outcomes", Counter(r["kind"] for r,_ in observations), flush=True)
        rows, pool = evaluate(observations)
        del observations
        guard()
        public, ledger, meta = reports(rows, pool, list(map(len,calendars)), guard)
        c.check(plan() == frozen, "Source drift")
        guard()
        c.write(PRIVATE/f"pass{attempt}.tsv", ledger)
        evidence = dict(frozen, **meta, private=c.digest(ledger),
                        tables={name:c.digest(blob) for name,blob in public.items()})
        seal = c.report(PRIVATE/f"pass{attempt}.json", evidence)
        if attempt == 1:
            first = seal
        else:
            c.check(first == seal and ledger == c.read(PRIVATE/"pass1.tsv"), "Reproduction")
        print("Pass", attempt, "elapsed", round(time.monotonic()-started,3), flush=True)
    guard()
    c.check(sum(map(len,public.values()))+2*len(ledger) < 249*2**20, "Storage")
    for name, blob in public.items():
        c.write(DOC/name, blob)
    c.check(c.report(DOC/"evidence.json", evidence) == first, "Release")
    guard()
    print("Seal", first, "samples", len(samples), "initial/min/final GiB",
          [[round(x/2**30,4) for x in row] for row in [samples[0],list(map(min,zip(*samples))),samples[-1]]])


if __name__ == "__main__":
    run()
