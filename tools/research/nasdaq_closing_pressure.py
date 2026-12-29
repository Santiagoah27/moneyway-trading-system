"""One frozen, offline closing-pressure comparison on two exposed Development archives."""
from collections import Counter
from datetime import datetime, timezone
import json
import math
import os
from pathlib import Path
from statistics import median
import time

import nasdaq_full_session as fs
from nasdaq_full_session import audit, avg, c, encode, monitor, np

DOC = audit.DOC / "nasdaq-closing-pressure-v1"
PRIVATE = Path(os.environ["LOCALAPPDATA"]) / "MoneyWay-ClosingPressure-441b5d82"
PIN = "c7abdd54c16ff3d880ae566af6ea915fb0891b7b13592392c1eb0b53daeae9d3"
EARLY_INDEX = "908df09b19873d122bfe8d0590df08a8ce1e301fbaf04a277b13d2977ef3081c"
EARLY_CAL = "3016172a5b09523d402f7e8279f44f537051166e119ad8d2532b52bfe7bb8827"
FIRST = monitor.STATION.parent / "nq-direction-v3-77fc59cf/quarantine"
CAL = FIRST.parents[1] / "nq-direction-v2-049caa0f/calendar.tsv"
MIN = c.MINUTE
ARCHIVES = ("2013-18", "2018-21")
SIDES = ("BUY", "SELL")


def lf(path):
    return c.digest(c.read(path).replace(b"\r\n", b"\n"))


def calendar(early):
    if early:
        entries = audit.checked_table(CAL, EARLY_CAL)
        for item in entries:
            day = item["dateET"]
            if day == "2013-11-29":
                continue
            start, length = int(item["startUtcMs"]), int(item["cashMinutes"])
            c.check(start == fs.schedule(day)[0] and length in (0, 210, 390), "ET calendar")
            yield day, start, length
    else:
        for item in audit.checked_table(audit.CAL, audit.CALENDAR):
            day = item["dayBogota"]
            start, _, _, end = fs.schedule(day)
            yield day, start, 0 if day in fs.CLOSED else (end-start)//MIN


def needed(days):
    for day, start, length in days:
        if length:
            yield start+29*MIN
            yield from range(start+(length-31)*MIN, start+length*MIN, MIN)


def quote(bid, ask, ts):
    pair = []
    for line in (bid, ask):
        stamp, *values = line.split(b",")
        o, h, l, close, v = bar = tuple(map(float, values))
        c.check(int(stamp) == ts and all(map(math.isfinite, bar))
                and 0 < l <= min(o, close) <= max(o, close) <= h and v >= 0, "M1")
        pair.append(bar)
    b, a = pair
    c.check(all(x <= y for x, y in zip(b[:4], a[:4])), "Crossed")
    return (*b[:4], a[0], a[3]) if b[4] and a[4] else None


def quotes(early, days, guard, *, select=needed):
    """Validate the sealed chain. Decode only required M1s, even across block boundaries."""
    root, count = (FIRST, 102) if early else (audit.ARCHIVE, 61)
    done = c.read(root / "complete.json")
    if early:
        c.check(c.digest(done) == EARLY_INDEX, "V3 custody")
    else:
        raw = c.read(root.parent / "custody-index.json")
        c.check(c.digest(raw) == audit.INDEX and
                json.loads(raw)["sha256Complete"] == c.digest(done), "C2-C4 custody")
    info = json.loads(done)
    previous = info["plan"]
    cursor = 1385735400000 if early else c.FIRST
    requested = sorted(select(days))
    result = {}
    for i in range(1, count+1):
        guard()
        base = root / f"{i:02}.sealed"
        manifest = c.read(base / "pair.json")
        pair = json.loads(manifest)
        c.check(pair["block"] == i, "Block")
        lines = []
        for side in ("BID", "ASK"):
            meta = c.read(base / (side+".json"))
            rec = json.loads(meta)
            raw = c.read(base / (side+".csv"))
            previous_hash = c.digest(meta)
            c.check(rec["side"] == side and rec["grant"]["previous"] == previous
                    and previous_hash == pair[side.lower()] and c.digest(raw) == rec["sha256"]
                    and rec["firstOpenUtcMs"] == cursor, "Chain")
            if early and i == 34 and side == "BID":
                c.check(rec["kind"] == "LocalRecoveryV3" and len(rec["zeroMovingUtcMs"]) == 17,
                        "Recovery 67")
            previous = previous_hash
            lines.append(raw.splitlines())
            c.check(len(lines[-1]) == rec["rows"]
                    and rec["lastOpenUtcMs"] == cursor+(rec["rows"]-1)*MIN, "Extent")
        previous = c.digest(manifest)
        bid, ask = lines
        c.check(len(bid) == len(ask), "Pair")
        end = cursor+MIN*len(bid)
        while len(result) < len(requested) and requested[len(result)] < end:
            t = requested[len(result)]
            k, rest = divmod(t-cursor, MIN)
            c.check(rest == 0 and k >= 0 and t not in result, "Grid")
            result[t] = quote(bid[k], ask[k], t)
        cursor = end
    c.check(previous == info["lastPairSha256"] and info["pairs"] == count
            and cursor == (1543611600000 if early else c.END)
            and len(result) == len(requested), "Incomplete")
    return result


def direction(previous, bar):
    return fs.signal(previous, bar[3] if bar else None)


def measure(previous, initial, late, path):
    """29 M1s after the one-minute delay. No outcome required to classify the decision."""
    c.check(len(path) == 29, "Duration")
    side, morning = direction(previous, late), direction(previous, initial)
    group = ("NoDirection" if side not in SIDES else morning if morning not in SIDES
             else "Agree" if side == morning else "Disagree")
    entry, last = path[0], path[-1]
    state = ("MissingSignal" if side == "Unknown" else "Abstain" if side == "Flat"
             else "MissingEntry" if not entry else "Censored" if not last else "Resolved")
    row = dict(state=state, side=side, morning=morning, group=group,
               priorOK=int(previous is not None), initialOK=int(initial is not None),
               lateOK=int(late is not None), entryOK=int(entry is not None),
               closeOK=int(last is not None), pathMissing=path.count(None),
               **dict.fromkeys((*fs.KEYS, "initialAdjusted")))
    if state == "Resolved":
        b, a = entry[0], entry[4]
        z, y = last[3], last[5]
        scale = 10000/b
        buy = side == "BUY"
        long, short = (z-a)*scale, (b-y)*scale
        gross = (z-b)*scale*(1 if buy else -1)
        adjusted = long if buy else short
        row.update(gross=gross, adjusted=adjusted, spread=gross-adjusted, market=(z-b)*scale,
                   long=long, short=short, initialAdjusted=long if morning == "BUY"
                   else short if morning == "SELL" else None)
        if all(path):
            up = (max(x[1] for x in path)-b)*scale
            down = (b-min(x[2] for x in path))*scale
            row.update(mfe=up if buy else down, mae=down if buy else up)
    return row


def assess(days, data, archive):
    previous = prior = None
    for day, start, length in days:
        end = start + length*MIN
        year = int(day[:4]) - int(day[5:7] < "12")
        row = dict(day=day, archive=archive, cycle=year, minutes=length, prior=prior,
                   decisionUtc=None, entryUtc=None, closeUtc=None)
        if not length:
            empty = dict.fromkeys(measure(None, None, None, [None]*29))
            yield row | empty | {"state": "Closed"}
            continue
        def at(i):
            return None if i in fs.CASH_HALTS.get(day, ()) else data[start+i*MIN]
        def utc(t):
            return datetime.fromtimestamp(t/1000, timezone.utc).isoformat()
        row.update(decisionUtc=utc(end-30*MIN), entryUtc=utc(end-29*MIN), closeUtc=utc(end))
        path = [at(i) for i in range(length-29, length)]
        yield dict(row, **measure(previous, at(29), at(length-31), path))
        previous, prior = path[-1][3] if path[-1] else None, day


def periods(rows):
    yield "All", rows
    def subset(field, value):
        return [r for r in rows if r[field] == value]
    for name in ARCHIVES:
        yield name, subset("archive", name)
    yield "FirstHalf", [r for r in rows if r["cycle"] < 2017]
    yield "SecondHalf", [r for r in rows if r["cycle"] >= 2017]
    for year in range(2013, 2021):
        part = subset("cycle", year)
        yield str(year), part
        months = sorted(set(r["day"][:7] for r in part))
        c.check(len(months) == 12, "Cycle")
        for i in (0, 1):
            yield f"{year}-H{i+1}", [r for r in part if r["day"][:7] in months[i*6:i*6+6]]
        for month in months:
            yield month, [r for r in part if r["day"].startswith(month)]
    for name in (*SIDES, "Agree", "Disagree", "Flat", "Unknown"):
        yield name, subset("side" if name in SIDES else "group", name)


def summarize(name, rows):
    states = Counter(r["state"] for r in rows)
    opened = len(rows)-states["Closed"]
    known = states["Resolved"]+states["Abstain"]
    signals = states["Resolved"]+states["MissingEntry"]+states["Censored"]
    trades = fs.paired(rows)
    pnl = [r["adjusted"] for r in trades]
    return dict(period=name, dates=len(rows), opened=opened, closed=states["Closed"],
                early=sum(r["minutes"] == 210 for r in rows), missingSignal=states["MissingSignal"],
                abstain=states["Abstain"], signals=signals, missingEntry=states["MissingEntry"],
                entered=signals-states["MissingEntry"], censored=states["Censored"],
                resolved=len(trades), known=known,
                decisionPct=100*(opened-states["MissingSignal"])/opened if opened else None,
                coveragePct=100*known/opened if opened else None,
                resolutionPct=100*len(trades)/signals if signals else None,
                grossBp=avg([r["gross"] for r in trades]), spreadBp=avg([r["spread"] for r in trades]),
                sessionBp=sum(pnl)/known if known else None, medianBp=median(pnl) if pnl else None,
                winBp=avg([x for x in pnl if x>0]), lossBp=avg([x for x in pnl if x<0]),
                excursions=sum(r["mfe"] is not None for r in trades),
                mfeBp=avg([r["mfe"] for r in trades if r["mfe"] is not None]),
                maeBp=avg([r["mae"] for r in trades if r["mae"] is not None]),
                **fs.stats(trades, "adjusted"))


def compare(name, rows, extra):
    trades = fs.paired(rows)
    common = [r for r in trades if r["initialAdjusted"] is not None]
    known = len(trades)+sum(r["state"] == "Abstain" for r in rows)
    def net(group, field):
        return avg([r[field]-extra for r in group])
    share = avg([int(r["side"] == "BUY") for r in trades])
    buy, sell = net(trades, "long"), net(trades, "short")
    base = share*buy+(1-share)*sell if trades else None
    current = net(trades, "adjusted")
    gain = current-base if trades else None
    return dict(period=name, extraBp=extra, n=len(trades), buyFraction=share,
                tradeBp=current, longBp=buy, shortBp=sell, mixBp=base, deltaBp=gain,
                sessionBp=sum(r["adjusted"]-extra for r in trades)/known if known else None,
                sessionDeltaBp=gain*len(trades)/known if trades else None,
                pairedMorning=len(common), pairedLateBp=net(common, "adjusted"),
                morningBp=net(common, "initialAdjusted"))


def draw_totals(parts, length, reps, guard):
    rng = np.random.Generator(np.random.PCG64(20261203))
    result = np.zeros((reps, 7))
    for part in parts:
        values = np.column_stack((fs.components(part), [r["state"] == "Abstain" for r in part]))
        sums = np.vstack([np.zeros(7), values.cumsum(axis=0)])
        n = len(part)
        widths = np.minimum(length, n-length*np.arange(math.ceil(n/length)))
        for i in range(0, reps, 256):
            if i % 2048 == 0:
                guard()
            batch = result[i:i+256]
            idx = rng.integers(0, n-length+1, (len(batch), len(widths)), dtype=np.int32)
            batch += (sums[idx+widths]-sums[idx]).sum(axis=1)
    return result


def bootstrap(parts, point, guard, reps=49999):
    for length in (5, 10):
        draws = draw_totals(parts, length, reps, guard)
        metrics = fs.contrast(draws[:, :6])
        with np.errstate(invalid="ignore"):
            factor = draws[:, 0]/(draws[:, 0]+draws[:, 6])
        for key, source in (("sessionBp","adjustedBp"), ("sessionDeltaBp","incrementalBp")):
            theta = point[key]
            values = metrics[source]*factor
            finite = values[np.isfinite(values)]
            se = float(np.std(finite, ddof=1)) if len(finite)>1 else None
            lo, hi = (2*theta-np.percentile(finite, [95, 5]) if len(finite)
                      and theta is not None else (None, None))
            yield dict(block=length, metric=key, estimate=theta, defined=len(finite),
                       undefined=reps-len(finite), lower95=lo, upper95=hi, se=se,
                       mde80=2.486475*se if se is not None else None)


def decide(summary, intervals, sensitivities, blocks):
    total = summary["All"]
    for name in ["All"] + list(map(str, range(2013, 2021))):
        r = summary[name]
        if r["known"]*100 < r["opened"]*95:
            return "CoverageBlocked"
    if (total["resolved"] < 60 or blocks < 30 or total["resolutionPct"] < 90
            or any(i["undefined"] for i in intervals)):
        return "Insufficient"
    if (total["pf"] is None or total["pf"] <= 1
            or any((summary[k]["sessionBp"] or 0) <= 0 for k in (*ARCHIVES,"FirstHalf","SecondHalf"))
            or any((s["sessionBp"] or 0) <= 0 for s in sensitivities)):
        return "EconomicOrStabilityVeto"
    if all(i["lower95"]>0 for i in intervals):
        return "ExploratorySupportOnly"
    if any(all(i["upper95"]<=0 for i in intervals if i["metric"]==key)
           for key in ("sessionBp", "sessionDeltaBp")):
        return "Contradicted"
    return "Inconclusive"


def validate_calendar(parts):
    counts = Counter(int(day[:4]) - int(day[5:7] < "12")
                     for days in parts for day, _, length in days if length)
    c.check([counts[y] for y in range(2013, 2021)]
            == [251, 252, 253, 252, 252, 250, 252, 252], "Calendar counts")
    c.check([len(days) for days in parts] == [1305, 782], "Inventory")
    dates = [day for days in parts for day, _, _ in days]
    c.check(dates == sorted(set(dates)), "Date overlap")


def reports(parts, guard):
    rows = parts[0]+parts[1]
    sections = list(periods(rows))
    summary = {k:summarize(k, group) for k,group in sections}
    blocks = sum(bool(fs.paired(p[i:i+5])) for p in parts for i in range(0,len(p)-4,5))
    comparisons = [compare(k,group,x) for k,group in sections for x in (0,1,2)]
    intervals = list(bootstrap(parts, comparisons[0], guard))
    trades = fs.paired(rows)
    checks = [comparisons[2]]
    if trades:
        best = max(trades, key=lambda r:r["adjusted"])["day"]
        months = sorted({r["day"][:7] for r in trades})
        month = max(months, key=lambda m:sum(r["adjusted"] for r in trades if r["day"].startswith(m)))
        for drop in (best, month):
            checks.append(compare("Without "+drop,[r for r in rows if not r["day"].startswith(drop)],0))
    decision = decide(summary,intervals,checks,blocks)
    public = {"periods.tsv":encode(summary.values()), "comparisons.tsv":encode(comparisons),
              "uncertainty.tsv":encode(intervals), "sensitivity.tsv":encode(checks)}
    return public, encode(rows), dict(decision=decision, blocks=blocks)


def run():
    started = time.monotonic()
    samples = []

    def guard():
        samples.append(monitor.resources()[:3])
        c.check(time.monotonic()-started < 1800, "Compute limit")

    guard()
    c.directory(PRIVATE)
    c.check(lf(DOC/"contract.md") == PIN, "Contract")
    plan = {"contract":PIN, "numpy":np.__version__,
            "sourceLF":{p.name:lf(p) for p in (
                Path(__file__), Path(fs.__file__), Path(audit.__file__),
                Path(c.__file__), Path(monitor.__file__),
                Path(__file__).with_name("nasdaq_market_opportunity.py"),
                Path(__file__).with_name("nasdaq_recovery_batch.py"))}}
    c.check(np.__version__ == "2.5.5", "Runtime")
    c.report(PRIVATE/"freeze.json", plan)
    for i in (1, 2):
        guard()
        c.write(PRIVATE/f"pass{i}.started", datetime.now(timezone.utc).isoformat().encode())
        parts = []
        calendars = [list(calendar(early)) for early in (True, False)]
        validate_calendar(calendars)
        for early, archive, days in zip((True, False), ARCHIVES, calendars, strict=True):
            parts.append(list(assess(days, quotes(early, days, guard), archive)))
        public, private, verdict = reports(parts, guard)
        guard()
        c.write(PRIVATE/f"pass{i}.tsv", private)
        evidence = dict(plan, **verdict, private=c.digest(private),
                        tables={name:c.digest(blob) for name,blob in public.items()})
        seal = c.report(PRIVATE/f"pass{i}.json", evidence)
        if i == 1:
            first = seal
        else:
            c.check(first == seal and private == c.read(PRIVATE/"pass1.tsv"), "Reproduction")
        print("Verified pass", i, "seconds elapsed", round(time.monotonic()-started, 3), flush=True)
    guard()
    c.check(sum(map(len,public.values()))+len(private)*2 < 249*2**20, "Storage")
    for name, blob in public.items():
        c.write(DOC/name, blob)
    c.check(c.report(DOC/"evidence.json", evidence) == first, "Release")
    guard()
    print("SHA256", first, "samples", len(samples), "initial/minimum/final GiB",
          [[round(x/2**30,4) for x in row] for row in
           [samples[0],list(map(min,zip(*samples))),samples[-1]]])


if __name__ == "__main__":
    run()
