"""One descriptive, offline US cash-session benchmark on the sealed CFD archive."""
from collections import Counter
from pathlib import Path
from statistics import mean
import json
import math

from nasdaq_recovery_batch import (CLOSED, EARLY, HALTS, audit, bounds, c, economic, encode,
                                   groups, monitor, np, start)

DOC = audit.DOC / "nasdaq-full-session-discovery-v1"
PIN = "2a9b30aaf4c68d1c1ea062208ce41e9f254f137a01f92132b5b369c9539030ad"
CASH_HALTS = {**HALTS, "2020-03-18": range(206, 222)}
HALF = 30*c.MINUTE
KEYS = ("gross", "adjusted", "spread", "mfe", "mae", "market", "long", "short")


def schedule(day):
    first, _, last = bounds(day)
    return first, first+HALF, last-HALF, last


def clock(day, instant):
    return audit.clock(510+(instant-start(day))//c.MINUTE)


def window(day, active):
    first, _, _, close = schedule(day)
    i = (first-c.FIRST)//c.MINUTE
    count = (close-first)//c.MINUTE
    mask = bytearray(active[i:i+count])
    c.check(len(mask) == count and count in (210, 390), "Regular session extent")
    for minute in CASH_HALTS.get(day, ()):
        mask[minute] = 0
    return mask


def signal(previous, observed):
    if previous is None or observed is None:
        return "Unknown"
    return "BUY" if observed > previous else "SELL" if observed < previous else "Flat"


def measure(side, tail, valid):
    """Only the already frozen side and the last 30 M1 can affect the benchmark."""
    c.check(len(tail) == len(valid) == 30 and side in ("Unknown", "Flat", "BUY", "SELL"), "Inputs")
    entered = side in ("BUY", "SELL") and bool(valid[0])
    if side == "Unknown":
        state = "MissingSignal"
    elif side == "Flat":
        state = "Abstain"
    elif not entered:
        state = "MissingEntry"
    else:
        state = "Resolved" if valid[-1] else "Censored"
    row = dict(state=state, entered=int(entered), **dict.fromkeys(KEYS))
    if not (valid[0] and valid[-1]):
        return row

    base, ask_open = tail[0][0], tail[0][4]
    final, ask_close = tail[-1][3], tail[-1][5]
    scale = 10000/base
    row.update(market=(final-base)*scale, long=(final-ask_open)*scale, short=(base-ask_close)*scale)
    if entered:
        buy = side == "BUY"
        gross = row["market"] if buy else -row["market"]
        adjusted = row["long" if buy else "short"]
        c.check(adjusted <= gross, "Crossed quote")
        row.update(gross=gross, adjusted=adjusted, spread=gross-adjusted)
        if all(valid):
            high = (max(bar[1] for bar in tail)-base)*scale
            low = (base-min(bar[2] for bar in tail))*scale
            row.update(mfe=high if buy else low, mae=low if buy else high)
    return row


def quotes(days):
    """Dispatch by exact timestamp so the winter closing hour can cross a block."""
    wanted = set()
    for d in days:
        if d not in CLOSED:
            _, known, entry, close = schedule(d)
            wanted.add(known-c.MINUTE)
            wanted.update(range(entry, close, c.MINUTE))
    raw_index = c.read(audit.ARCHIVE.parent / "custody-index.json")
    c.check(c.digest(raw_index) == audit.INDEX, "Index")
    index = json.loads(raw_index)["quarantine"]
    result = {}
    for q in c.schedule(audit.SOURCE / "proposed-blocks.tsv"):
        monitor.resources()
        name = f"{(q.seq+1)//2:02}.sealed/{q.side}.csv"
        raw = c.read(audit.ARCHIVE / name)
        c.check(c.digest(raw) == index[name], "Block drift")
        if q.side == "BID":
            bid = raw.splitlines()
            continue
        ask = raw.splitlines()
        for i in range(q.count):
            t = q.first+i*c.MINUTE
            if t not in wanted:
                continue
            bt, o, h, low, close, _ = bid[i].split(b",")
            at, ao, _, _, ac, _ = ask[i].split(b",")
            c.check(int(bt) == t == int(at) and t not in result, "Unpaired minute")
            result[t] = tuple(map(float, (o, h, low, close, ao, ac)))
    c.check(result.keys() == wanted, "Missing timestamp")
    return result


def sessions():
    protocol = c.read(DOC / "protocol.md").replace(b"\r\n", b"\n")
    c.check(c.digest(protocol) == PIN and audit.INDEX.encode() in protocol
            and audit.CALENDAR.encode() in protocol, "Protocol drift")
    calendar = audit.checked_table(audit.CAL, audit.CALENDAR)
    days = [r["dayBogota"] for r in calendar]
    c.check(days == sorted(set(days)) and CLOSED | EARLY <= set(days)
            and Counter(r["cycle"] for r in calendar) == {"C2": 260, "C3": 261, "C4": 261}, "Calendar")
    active = audit.private_activity()
    c.check(len(active)*2 == 3154680, "Archive size")
    return assess(calendar, quotes(days), active)


def assess(calendar, data, active):
    rows = []
    previous_day = previous = None
    for item in calendar:
        day = item["dayBogota"]
        record = dict(day=day, cycle=item["cycle"], session="Closed", season=None, previousDay=None,
                      openBogota=None, signalBogota=None, entryScheduled=None, closeBogota=None,
                      previousOK=None, firstEndOK=None, entryQuoteOK=None, closeOK=None,
                      gapsFirst=None, gapsLast=None, gapsSession=None, haltMinutes=None,
                      side=None, state="Closed", entered=0, **dict.fromkeys(KEYS))
        rows.append(record)
        if day in CLOSED:
            continue
        first, known, entry, close = schedule(day)
        mask = window(day, active)
        observed = data[known-c.MINUTE][3] if mask[29] else None
        side = signal(previous, observed)
        tail = [data[t] for t in range(entry, close, c.MINUTE)]
        record.update(session="Early" if day in EARLY else "Regular",
                      season="EDT" if first == start(day) else "EST", previousDay=previous_day,
                      openBogota=clock(day, first), signalBogota=clock(day, known),
                      entryScheduled=clock(day, entry), closeBogota=clock(day, close),
                      previousOK=int(previous is not None), firstEndOK=mask[29],
                      entryQuoteOK=mask[-30], closeOK=mask[-1], gapsFirst=mask[:30].count(0),
                      gapsLast=mask[-30:].count(0), gapsSession=mask.count(0),
                      haltMinutes=len(CASH_HALTS.get(day, ())), side=side,
                      **measure(side, tail, mask[-30:]))
        # Roll forward even on a missing close. Never substitute an older session.
        previous_day, previous = day, tail[-1][3] if mask[-1] else None
    return rows


def avg(values):
    return mean(values) if values else None


def coverage(rows):
    cash = [r for r in rows if r["session"] != "Closed"]
    states = Counter(r["state"] for r in rows)
    flags = {k: sum(r[k] for r in cash) for k in ("previousOK", "firstEndOK", "entryQuoteOK", "closeOK")}
    complete = {k: sum(r[field] == 0 for r in cash) for k, field in
                [("fullFirst", "gapsFirst"), ("fullLast", "gapsLast"), ("fullDay", "gapsSession")]}
    return dict(dates=len(rows), closed=states["Closed"], cash=len(cash), **flags, **complete,
                observations=sum(r["side"] != "Unknown" for r in cash), missingSignal=states["MissingSignal"],
                flat=states["Abstain"], signals=sum(r["side"] in ("BUY", "SELL") for r in cash),
                missingEntry=states["MissingEntry"], entries=sum(r["entered"] for r in cash),
                censored=states["Censored"], resolved=states["Resolved"],
                excursionPairs=sum(r["mfe"] is not None for r in cash))


def stats(rows, field):
    values = [r[field] for r in rows if r[field] is not None]
    wins = sum(v > 0 for v in values)
    return dict(n=len(values), wins=wins, losses=sum(v < 0 for v in values), ties=values.count(0),
                winPct=100*wins/len(values) if values else None, **economic(values))


def paired(rows):
    return [r for r in rows if r["adjusted"] is not None]


def components(rows):
    out = np.zeros((len(rows), 6))
    for i, r in enumerate(rows):
        if r["adjusted"] is not None:
            out[i] = (1, r["side"] == "BUY", r["gross"], r["adjusted"], r["long"], r["short"])
    return out


def contrast(totals):
    count, buys, gross, net, long, short = totals.T
    with np.errstate(divide="ignore", invalid="ignore"):
        share = buys/count
        baseline = (share*long+(1-share)*short)/count
        return dict(grossBp=gross/count, adjustedBp=net/count, mixtureBp=baseline,
                    incrementalBp=net/count-baseline, vsLongBp=(net-long)/count)


def bootstrap(rows, length, repetitions=49999):
    n = len(rows)
    values = components(rows)
    sums = np.vstack([np.zeros(6), values.cumsum(axis=0)])
    rng = np.random.Generator(np.random.PCG64(20261203))
    starts = rng.integers(0, n-length+1, (repetitions, math.ceil(n/length)), dtype=np.int32)
    widths = np.minimum(length, n-length*np.arange(starts.shape[1]))
    batches = []
    for i in range(0, repetitions, 256):
        idx = starts[i:i+256]
        batches.append((sums[idx+widths]-sums[idx]).sum(axis=1))
    point = contrast(values.sum(axis=0))
    for label, draws in contrast(np.concatenate(batches)).items():
        valid = draws[np.isfinite(draws)]
        low, high = np.percentile(valid, [2.5, 97.5]) if len(valid) else (None, None)
        yield dict(block=length, metric=label, estimate=point[label], defined=len(valid),
                   undefined=repetitions-len(valid), low95=low, high95=high)


def stress(rows):
    values = [(r["day"], r["adjusted"]) for r in paired(rows)]
    for extra, remove in [(1, 0), (2, 0), (0, 1), (0, 3)]:
        drop = [day for day, _ in sorted(values, key=lambda t: -t[1])[:remove]]
        sample = [x-extra for day, x in values if day not in drop]
        yield dict(extraBp=extra, removed=remove, omitted=",".join(drop) or "-", n=len(sample), **economic(sample))


def periods(rows):
    yield from groups(rows)
    for session in ("Regular", "Early"):
        sub = [r for r in rows if r["session"] == session]
        yield session, sub
        for season in ("EDT", "EST"):
            yield session+"-"+season, [r for r in sub if r["season"] == season]


def decision(metrics, intervals, sensitivity):
    stability = [r["meanBp"] for r in metrics if r["period"] in
                 ("C2", "C3", "C4", "Regular-EDT", "Regular-EST") and r["model"] == "adjusted"]
    lower = [r["low95"] for r in intervals if r["period"] == "All"
             and r["metric"] in ("adjustedBp", "incrementalBp")]
    robust = [r["meanBp"] for r in sensitivity if r["period"] == "All"
              and (r["removed"] == 3 or r["extraBp"] == 2)]
    c.check((len(stability), len(lower), len(robust)) == (5, 4, 2), "Decision inputs")
    return "RiskResearchOnly" if all(x is not None and x > 0 for x in stability+lower+robust) else "Reject"


def reports(rows):
    counts, metrics, details, intervals, sensitivity = [], [], [], [], []
    for p, sub in periods(rows):
        monitor.resources()
        common = paired(sub)
        counts.append(dict(period=p, **coverage(sub)))
        for model in ("gross", "adjusted", "market", "long", "short"):
            metrics.append(dict(period=p, model=model, **stats(sub, model)))
        for model in ("long", "short"):
            metrics.append(dict(period=p, model="paired_"+model, **stats(common, model)))
        for label in ("Both", "BUY", "SELL"):
            side = [r for r in common if label in ("Both", r["side"])]
            excursions = [r for r in side if r["mfe"] is not None]
            details.append(dict(period=p, side=label, **stats(side, "adjusted"),
                                spreadBp=avg([r["spread"] for r in side]), nPath=len(excursions),
                                mfeBp=avg([r["mfe"] for r in excursions]),
                                maeBp=avg([r["mae"] for r in excursions]),
                                **contrast(components(side).sum(axis=0))))
        if p in ("All", "C2", "C3", "C4"):
            sensitivity.extend(dict(period=p, **s) for s in stress(sub))
            for length in (5, 10):
                monitor.resources()
                intervals.extend(dict(period=p, **s) for s in bootstrap(sub, length))
    availability = [{k: x for k, x in r.items() if k not in KEYS} for r in rows]
    outputs = dict(coverage=counts, periods=metrics, directions=details, uncertainty=intervals,
                   sensitivity=sensitivity, availability=availability, private=rows)
    return decision(metrics, intervals, sensitivity), {name+".tsv": encode(table) for name, table in outputs.items()}


def main():
    c.check(np.__version__ == "2.5.5", "NumPy version")
    initial = monitor.resources()
    monitor.guard(initial, True)
    print("Start", initial, PIN, flush=True)
    verdict, tables = reports(sessions())
    vault = monitor.STATION.parent / "nq-full-session-v1-d51c3bf8"
    vault.mkdir(exist_ok=True)
    c.directory(vault)
    hashes = {}
    for name, data in tables.items():
        path = (vault if name == "private.tsv" else DOC)/name
        if not path.exists():
            c.write(path, data)
        c.check(c.read(path).replace(b"\r\n", b"\n") == data, "Drift "+name)
        hashes[name] = c.digest(data)
    sources = [Path(__file__).resolve(), audit.BASE / "tools/research/nasdaq_recovery_batch.py",
               audit.BASE / "tools/research/nasdaq_market_opportunity.py", Path(audit.__file__).resolve(),
               Path(c.__file__).resolve(), Path(monitor.__file__).resolve()]
    seal = dict(protocol=PIN, calendar=audit.CALENDAR, custody=audit.INDEX, decision=verdict,
                sourceLF={p.name: c.digest(c.read(p).replace(b"\r\n", b"\n")) for p in sources}, outputLF=hashes)
    data = (json.dumps(seal, sort_keys=True, indent=2)+"\n").encode()
    path = DOC / "evidence.json"
    if not path.exists():
        c.write(path, data)
    c.check(c.read(path).replace(b"\r\n", b"\n") == data, "Release drift")
    print(c.digest(data), verdict, monitor.resources())


if __name__ == "__main__":
    main()
