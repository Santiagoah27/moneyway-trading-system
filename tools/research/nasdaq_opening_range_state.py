"""Offline state and subsequent displacement. No positions or execution simulation."""
from collections import Counter
from datetime import datetime, timezone
from fractions import Fraction
import json
import math
from pathlib import Path
from statistics import median

from nasdaq_full_session import (CLOSED, EARLY, audit, c, clock, encode, groups, monitor,
                                 np, schedule, window)

DOC = audit.DOC / "nasdaq-opening-range-state-v1"
PIN = "ab5fac1d9695786cfb11249da2faa87c0e2e11af1a35bb0053df6c7df25835c1"
MANDATE = "7cc2e2a431028513ed996a515ea9e02f3f431422c062b50ec6149306f88faa84"
MASK = "5787656f51844f03ee83207526f0fc621c607ce0a69c10c7f229be431d2d10ac"
VAULT = monitor.STATION.parent / "nq-opening-range-state-v1-1f1bcc13"
PRIVATE = ("x", "d", "s", "y", "up", "flat")


def digest(path):
    return c.digest(c.read(path).replace(b"\r\n", b"\n"))


def verify():
    contract = c.read(DOC / "contract.md").replace(b"\r\n", b"\n")
    c.check(c.digest(contract) == PIN and all(x.encode() in contract for x in
            (MANDATE, audit.INDEX, audit.CALENDAR)), "Contract drift")
    c.check(digest(audit.DOC / "nasdaq-economic-feasibility-v1/README.md") == MANDATE, "Mandate")
    calendar = audit.checked_table(audit.CAL, audit.CALENDAR)
    days = [r["dayBogota"] for r in calendar]
    c.check(days == sorted(set(days)) and CLOSED | EARLY <= set(days)
            and Counter(r["cycle"] for r in calendar) == {"C2": 260, "C3": 261, "C4": 261}, "Calendar")
    return calendar


def quotes(days):
    # Exact rationals avoid changing the state at an equality. Dispatch by timestamp
    # because the last winter candle can be in a different custody block.
    wanted = set()
    for day in days:
        if day not in CLOSED:
            first, known, _, close = schedule(day)
            wanted.update(range(first, known, c.MINUTE))
            wanted.add(close-c.MINUTE)
    raw = c.read(audit.ARCHIVE.parent / "custody-index.json")
    c.check(c.digest(raw) == audit.INDEX, "Custody")
    index = json.loads(raw)["quarantine"]
    data = {}
    for q in c.schedule(audit.SOURCE / "proposed-blocks.tsv"):
        monitor.resources()
        name = f"{(q.seq+1)//2:02}.sealed/{q.side}.csv"
        block = c.read(audit.ARCHIVE / name)
        c.check(c.digest(block) == index[name], "Block drift")
        for i, line in enumerate(block.splitlines()):
            t = q.first + i*c.MINUTE
            if t not in wanted:
                continue
            ts, o, h, low, close, _ = line.decode("ascii").split(",")
            c.check(int(ts) == t, "Timestamp")
            if q.side == "BID":
                c.check(t not in data, "Repeated bid")
                data[t] = tuple(map(Fraction, (o, h, low, close)))
            else:
                c.check(t in data and len(data[t]) == 4, "Unpaired ask")
                data[t] += (Fraction(close),)
    c.check(data.keys() == wanted and all(len(v) == 5 for v in data.values()), "Coverage")
    return data


def opening(bars, mask, prior):
    c.check(len(bars) == len(mask) == 30, "Opening extent")
    if not all(mask):
        return None, "MissingOpening"
    x = (max(b[1] for b in bars)-min(b[2] for b in bars))/bars[0][0]
    if prior is None:
        return x, "MissingPrior"
    return x, "High" if x > prior else "Reference"


def label(first, last):
    b0, a0 = first
    b1, a1 = last
    c.check(0 < b0 <= a0 and 0 < b1 <= a1, "Crossed endpoint")
    d = 10000*abs(b1-b0)/b0
    s = 10000*max(a0-b0, a1-b1)/b0
    return dict(d=d, s=s, y=d-s, up=int(b1 > b0), flat=int(b1 == b0))


def assess(calendar, data, active):
    rows = []
    previous = prior = None
    for item in calendar:
        day = item["dayBogota"]
        row = dict(day=day, cycle=item["cycle"], session="Closed", previousDay=None,
                   knownBogota=None, endBogota=None, knownUtc=None, endUtc=None,
                   gapsFirst=None, gapsInterior=None, closeOK=None,
                   state="Closed", status="Closed", **dict.fromkeys(PRIVATE))
        rows.append(row)
        if day in CLOSED:
            continue
        first, known, _, close = schedule(day)
        mask = window(day, active)
        bars = [data[t] for t in range(first, known, c.MINUTE)]
        x, state = opening(bars, mask[:30], prior)
        row.update(session="Early" if day in EARLY else "Regular", previousDay=previous,
                   knownBogota=clock(day, known), endBogota=clock(day, close),
                   knownUtc=datetime.fromtimestamp(known/1000, timezone.utc).isoformat(),
                   endUtc=datetime.fromtimestamp(close/1000, timezone.utc).isoformat(),
                   gapsFirst=mask[:30].count(0), gapsInterior=mask[30:-1].count(0), closeOK=mask[-1],
                   x=x, state=state, status=state)
        previous, prior = day, x
        if state in ("High", "Reference"):
            row["status"] = "MissingClose"
            if mask[-1]:
                row.update(status="Observed", **label(bars[-1][3:], data[close-c.MINUTE][3:]))
    return rows


def sessions():
    calendar = verify()
    prior = audit.checked_table(audit.DOC / "nasdaq-full-session-discovery-v1/availability.tsv", MASK)
    active = audit.private_activity()
    c.check(len(active)*2 == 3154680, "Archive extent")
    rows = assess(calendar, quotes([a["dayBogota"] for a in calendar]), active)
    for r, a in zip(rows, prior, strict=True):
        c.check(all(r[k] == a[k] for k in ("day", "cycle", "session")), "Calendar mismatch")
        if r["session"] != "Closed":
            c.check(r["gapsFirst"] == int(a["gapsFirst"]) and
                    r["gapsInterior"]+r["gapsFirst"]+1-r["closeOK"] == int(a["gapsSession"]) and
                    int(a["closeOK"]) == r["closeOK"] and r["knownBogota"] == a["signalBogota"] and
                    r["endBogota"] == a["closeBogota"], "Availability mismatch")
    c.check(Counter(r["cycle"] for r in rows if r["y"] is not None)
            == {"C2": 247, "C3": 246, "C4": 252}, "Pair drift")
    return rows


def split(rows):
    return [[r for r in rows if r["state"] == k and r["y"] is not None]
            for k in ("High", "Reference")]


def stats(rows):
    if not rows:
        return dict(n=0, up=0, ties=0, rate=None, absolute=None, spread=None, y=None, median=None)
    avg = lambda k: float(sum(r[k] for r in rows)/len(rows))
    return dict(n=len(rows), up=sum(r["up"] for r in rows), ties=sum(r["flat"] for r in rows),
                rate=100*avg("up"), absolute=avg("d"), spread=avg("s"), y=avg("y"),
                median=float(median(r["y"] for r in rows)))


def summary(period, rows):
    high, ref = map(stats, split(rows))
    out = dict(period=period, dates=len(rows), closed=sum(r["session"] == "Closed" for r in rows),
               missing=sum(r["status"].startswith("Missing") for r in rows))
    for prefix, metrics in (("high", high), ("ref", ref)):
        out.update({prefix+"_"+k: v for k, v in metrics.items()})
    for key in ("absolute", "spread", "y", "rate"):
        out["delta_"+key] = high[key]-ref[key] if high["n"] and ref["n"] else None
    return out


def removals(rows):
    high, ref = split(rows)
    for width in (10, 7):
        contribution = {}
        for r in rows:
            if r["y"] is not None:
                k = r["day"][:width]
                den = len(high) if r["state"] == "High" else -len(ref)
                contribution[k] = contribution.get(k, 0)+r["y"]/den
        key = max(contribution, key=contribution.get)
        a = summary(key, [r for r in rows if not r["day"].startswith(key)])
        yield dict(removed=key, contributionBp=float(contribution[key]), high=a["high_n"],
                   reference=a["ref_n"], delta_y=a["delta_y"])


def draws(rows, length, reps):
    n = len(rows)
    v = np.zeros((n, 6))
    for i, r in enumerate(rows):
        if r["y"] is not None:
            j = 0 if r["state"] == "High" else 3
            v[i, j:j+3] = (1, float(r["y"]), r["up"])
    sums = np.vstack([np.zeros(6), v.cumsum(axis=0)])
    rng = np.random.Generator(np.random.PCG64(20261203))
    widths = np.minimum(length, n-np.arange(math.ceil(n/length))*length)
    out = np.empty((reps, 2))
    for i in range(0, reps, 256):
        if i % 4096 == 0:
            monitor.resources()
        idx = rng.integers(0, n-length+1, (min(256, reps-i), len(widths)), dtype=np.int32)
        h, y, u, r, z, w = (sums[idx+widths]-sums[idx]).sum(axis=1).T
        with np.errstate(divide="ignore", invalid="ignore"):
            out[i:i+256, 0] = y/h-z/r
            out[i:i+256, 1] = 100*(u/h-w/r)
    return out


def interval(point, samples, tail):
    valid = np.sort(samples[np.isfinite(samples)])
    if point is None or len(valid) != len(samples):
        return None, None
    return tuple(2*point-valid[math.ceil(p*len(valid))-1] for p in (1-tail, tail))


def uncertainty(rows, overall):
    for length in (5, 10):
        samples = draws(rows, length, 49999)
        for i, (metric, tail) in enumerate((("delta_y", .05), ("delta_rate", .025))):
            point = overall[metric]
            low, high = interval(point, samples[:, i], tail)
            yield dict(metric=metric, block=length, point=point, tail=tail, lower=low, upper=high,
                       undefined=int((~np.isfinite(samples[:, i])).sum()))


def decision(periods, removed, intervals):
    primary = [r for r in intervals if r["metric"] == "delta_y"]
    secondary = [r for r in intervals if r["metric"] == "delta_rate"]
    cycles = [r for r in periods if r["period"] in ("C2", "C3", "C4")]
    stability = [r["delta_y"] for r in cycles+removed]
    c.check(len(cycles) == 3 and len(removed) == len(primary) == len(secondary) == 2, "Gate inputs")
    if None in stability or any(r["undefined"] for r in intervals):
        return "Inconclusive", "DescriptiveOnly"
    if all(r["upper"] <= 0 for r in primary):
        return "Reject", "DescriptiveOnly"
    if min(stability) <= 0:
        return "StabilityVeto", "DescriptiveOnly"
    if periods[0]["delta_absolute"] <= 0 or min(r["lower"] for r in primary) <= 0:
        return "Inconclusive", "DescriptiveOnly"
    direct = ([r["delta_rate"] for r in cycles] +
              [r[k] for r in secondary for k in ("lower", "upper")])
    return "ObservableSupport", "DirectionalIndication" if min(direct) > 0 or max(direct) < 0 else "Inconclusive"


def reports(rows):
    periods = [summary(p, sub) for p, sub in groups(rows)]
    periods.extend(summary(s, [r for r in rows if r["session"] == s]) for s in ("Regular", "Early"))
    removed = list(removals(rows))
    intervals = list(uncertainty(rows, periods[0]))
    primary, secondary = decision(periods, removed, intervals)
    private = [{k: float(v) if isinstance(v, Fraction) else v for k, v in r.items()} for r in rows]
    availability = [{k: v for k, v in r.items() if k not in PRIVATE} for r in rows]
    return primary, secondary, dict(periods=periods, sensitivity=removed, uncertainty=intervals,
                                    availability=availability, private=private)


def persist(path, data):
    if not path.exists():
        c.write(path, data)
    c.check(c.read(path).replace(b"\r\n", b"\n") == data, "Drift "+path.name)
    return c.digest(data)


def main():
    initial = monitor.resources()
    monitor.guard(initial, True)
    c.check(np.__version__ == "2.5.5", "NumPy version")
    print("Start", initial, PIN, flush=True)
    primary, secondary, tables = reports(sessions())
    monitor.resources()
    VAULT.mkdir(exist_ok=True)
    c.directory(VAULT)
    outputs = {}
    for key, table in tables.items():
        path = (VAULT if key == "private" else DOC)/(key+".tsv")
        outputs[path.name] = persist(path, encode(table))
    sources = [Path(__file__).resolve(), Path(audit.__file__), Path(c.__file__), Path(monitor.__file__)]
    sources += [Path(__file__).with_name("nasdaq_"+s+".py")
                for s in ("market_opportunity", "recovery_batch", "full_session")]
    seal = dict(contract=PIN, mandate=MANDATE, custody=audit.INDEX, calendar=audit.CALENDAR,
                priorMask=MASK, primary=primary, secondary=secondary, outputLF=outputs,
                sourceLF={p.name: digest(p) for p in sources}, numpy=np.__version__)
    data = (json.dumps(seal, sort_keys=True, indent=2)+"\n").encode()
    print(persist(DOC / "evidence.json", data), primary, secondary, monitor.resources())


if __name__ == "__main__":
    main()
