"""One 10:30 ET management decision. Frozen Reduced BUY entries, offline only."""
from collections import defaultdict
from datetime import datetime, timezone
import json
from pathlib import Path
import time

import nasdaq_decision_focused as df
from nasdaq_decision_focused import annual, base, c, corr, encode, monitor, np, p, prior, ranks, v

MIN = base.MIN
DOC = df.DOC.parent / "nasdaq-hold-close-v1"
PRIVATE = annual.HOME / "MoneyWay-Hold-Close-ffd9cc7e"
PIN = "bb855b8472719471c62279b02e38022882f77e5b5e18a132a3df343080b365fe"
SOURCE = "f21f1bf59c03ab80ae4e9e80a4361cebf25e377b64b5a9e6849b1d5b17452316"
FEATURES = (*v.FEATURES[3:], "move", "rv")
TERMS = ("increment", "perTrade", "timing", "selection", "vsEarly", "managed", "stress2", "earlyStress2")


def freeze():
    previous = df.freeze()
    proof = p.ledger.lf(df.DOC/"evidence.json")
    c.check(c.digest(proof) == SOURCE, "Prior evidence")
    parsed = json.loads(proof)
    c.check(all(parsed[k] == val for k, val in previous.items()), "Prior sources")
    for i in (1, 2):
        c.check(c.read(df.PRIVATE/f"pass{i}.json") == proof and
                c.digest(c.read(df.PRIVATE/f"pass{i}.tsv")) == parsed["private"], "Private control")
    files = (Path(__file__), DOC/"contract.md", annual.ROOT/"tests/tools/test_nasdaq_hold_close.py")
    hashes = {f.name: prior.lf(f) for f in files}
    c.check(hashes["contract.md"] == PIN, "Contract drift")
    return dict(sourceLF=hashes, priorEvidence=SOURCE, control=parsed["private"],
                trial=previous["prior"]["trial"], status="CoverageBlocked")


def opening(b):
    return (b[0]+b[4])/2


def movement(prefix):
    c.check(len(prefix) == 29, "Expected 10:01 through 10:29")
    if not all(prefix):
        return None, None
    marks = [opening(prefix[0])] + [v.mid(b) for b in prefix]
    return v.log_return(marks[0], marks[-1]), v.volatility(marks)


def exits(bars):
    c.check(len(bars) in (210, 390), "Session length")
    a, b, f = bars[31], bars[61], bars[-1]
    move, rv = movement(bars[31:60])
    result = dict(move=move, rv=rv, early=None, delta=None, earlyUp=None, earlyDown=None)
    if a and b:
        e = opening(a)
        factor = 10000/e
        result["early"] = (b[0]-a[4])*factor
        if f:
            result["delta"] = (f[3]-b[0])*factor
            c.check(abs(result["early"]+result["delta"]-(f[3]-a[4])*factor) < 1e-8,
                    "Entry cost counted twice")
        # Diagnostics include 10:30 and the exit open, never the exit minute's close.
        if all(bars[31:61]):
            path = [0., (opening(b)-e)*factor] + [(v.mid(z)-e)*factor for z in bars[31:61]]
            result.update(earlyUp=max(path), earlyDown=-min(path))
    return result


def observe(days, data, history, archive, frozen, deps=None):
    for r in v.observe(days, data, archive, history):
        day, n, t = r["day"], r["minutes"], r["startUtcMs"]
        old = frozen.pop(day)
        allowed = deps is None or deps.get(day, {}).get("state") == "Candidate"
        if not allowed:
            for key in (*v.FEATURES, "spreadT", "entryOK", "exitOK", "exitSpread",
                        "y", "cost", "buy", "sell", "up", "down"):
                r[key] = None
        for k in r:
            val = r[k]
            actual = "ND" if val is None else f"{val:.9f}" if isinstance(val, float) else str(val)
            c.check(old[k] == actual, "Control source mismatch "+k)
        for k in ("control", "controlActive", "expected", "controlForecast"):
            r[k] = None if old[k] == "ND" else float(old[k])
        r.update(dict.fromkeys(("reviewMs", "earlyMs", "move", "rv", "early", "delta",
                                "earlyUp", "earlyDown", "forecast", "close", "managed", "q")))
        if r["controlActive"] == 0:
            r["managed"] = 0.
        if allowed and n:
            c.check(r["entryMs"] == t+31*MIN and r["endMs"] == t+n*MIN, "Execution time")
            bars = [None if j in v.fs.CASH_HALTS.get(day, ()) else data.get(t+j*MIN)
                    for j in range(n)]
            r.update(exits(bars), reviewMs=t+60*MIN, earlyMs=t+61*MIN)
            if r["controlActive"]:
                c.check(abs(r["buy"]-r["control"]) < 1e-8, "Frozen trade")
                r["control"] = r["buy"]
        yield r


def inventory(guard, sealed):
    raw = c.read(df.PRIVATE/"pass1.tsv")
    c.check(c.digest(raw) == sealed["control"], "Ledger identity")
    frozen = {r["day"]:r for r in p.ledger.table(raw)}
    rows, history = [], []
    calendars = [list(prior.calendar(e)) for e in (True, False)]
    prior.validate_calendar(calendars)
    for name, early, days in zip(prior.ARCHIVES, (True, False), calendars, strict=True):
        data = prior.quotes(early, days, guard, select=v.pressure.required)
        rows.extend(observe(days, data, history, name, frozen))
        del data
        guard()
    recent, deps = defaultdict(lambda: None), {}
    for source in annual.RECENT:
        part, info, _ = annual.transfer(source, guard)
        c.check(not (recent.keys() & part.keys() or deps.keys() & info.keys()), "Overlap")
        recent.update(part)
        deps.update(info)
        del part
        guard()
    c.check(len(deps) == 1118 and len(recent) == 412214, "Transfer scope")
    rows.extend(observe(annual.calendar(deps), recent, history, "Transfer", frozen, deps))
    c.check(not frozen, "Missing dates")
    d = design(rows)
    base.coverage(d)
    for sample, years in p.WINDOWS.items():
        p.verify(sample, [r for r in rows if r["cycle"] in years])
    return d


def design(rows):
    d = annual.dataset(rows)
    d.features = np.array([[r[k] for k in FEATURES] for r in rows], dtype=float)
    d.target = np.array([r["delta"] for r in rows], dtype=float)
    d.purchased = np.array([r["controlActive"] == 1 for r in rows])
    d.observed = np.array([r["controlActive"] is not None for r in rows])
    d.ready = d.available & np.isfinite(d.features).all(axis=1)
    d.fit = d.valid & d.ready & np.isfinite(d.target)
    return d


def coverage(d):
    result = []
    for years, expected in zip((annual.YEARS[:3], *p.WINDOWS.values()),
                               ((710, 0, 0), (1236, 113, 113), (1040, 337, 330)), strict=True):
        mask = np.isin(d.year, years)
        purchased = d.purchased & mask
        complete = sum(d.rows[i]["down"] is not None for i in np.flatnonzero(purchased))
        c.check((d.fit[mask].sum(), purchased.sum(), complete) == expected
                and d.fit[purchased].all(), "Training or paired coverage drift")
        for y in years:
            idx = d.year == y
            subset = [r for r in d.rows if r["cycle"] == y]
            result.append(dict(cycle=y, nominal=len(subset), opened=sum(bool(r["minutes"]) for r in subset),
                               baseLabels=int(d.valid[idx].sum()), labels=int(d.fit[idx].sum()),
                               buys=int(d.purchased[idx].sum()), known=int(d.observed[idx].sum()),
                               complete=sum(bool(r["controlActive"]) and r["down"] is not None
                                            for r in subset)))
    return result


def forecast(d, year, w):
    train = (d.year < year) & d.fit
    ids = np.flatnonzero((d.year == year) & d.purchased & d.ready)
    c.check(np.all(w[:, train].sum(1) > 0), "No training weight")
    fit = v.ridge(d.features[train], d.target[train], w[:, train])
    pred = v.predict(fit, d.features[ids])
    c.check(np.isfinite(pred).all(), "Invalid score")
    return ids, pred, fit


def evaluate(d, years, weights, models=None):
    totals = np.zeros((len(weights), len(TERMS)))
    purchases, sessions = np.zeros((2, len(weights)))
    for year in years:
        ids, scores, fit = forecast(d, year, weights)
        closed = scores < 0
        w = weights[:, ids]
        n = w.sum(1)
        purchases += n
        sessions += weights[:, (d.year == year) & d.observed].sum(1)
        q = np.divide((w*closed).sum(1), n, out=np.zeros_like(n), where=n>0)
        delta = d.target[ids]
        effect = -closed.astype(float)*delta
        timing = -q[:, None]*delta
        managed = d.y[ids]-d.cost[ids]+effect
        for j, x in enumerate((effect, effect, timing, effect-timing, effect+delta,
                               managed, managed-2, managed-2*closed)):
            totals[:, j] += (w*x).sum(1)
        if models is not None:
            train = (d.year < year) & d.fit
            model = dict(cycle=year, labels=int(train.sum()), intercept=fit[0][0])
            for k, name in enumerate(FEATURES):
                for field, vector in zip(("mean", "scale", "beta"), fit[1:], strict=True):
                    model[field+"_"+name] = vector[0, k]
            models.append(model)
            for j, i in enumerate(ids):
                r = d.rows[i]
                r.update(forecast=scores[0, j], close=int(closed[0, j]), managed=managed[0, j], q=q[0])
                actual = r["early"] if r["close"] else r["control"]
                c.check(abs(r["managed"]-actual) < 1e-8, "Exit identity")
    denom = np.broadcast_to(sessions[:, None], totals.shape).copy()
    denom[:, 1] = purchases
    with np.errstate(divide="ignore", invalid="ignore"):
        return totals/denom

def intervals(d, years, point, guard, reps=4999):
    sizes = d.sizes[:years[-1]-annual.YEARS[0]+1]
    for block in (5, 10):
        rng = np.random.Generator(np.random.PCG64(20261203))
        draws = []
        for first in range(0, reps, 64):
            guard()
            n = min(64, reps-first)
            weights = np.zeros((n, len(d.rows)))
            offset = 0
            for size in sizes:
                starts = rng.integers(size-block+1, size=(n, (size+block-1)//block))
                idx = (starts[:, :, None]+np.arange(block)).reshape(n, -1)[:, :size]
                np.add.at(weights, (np.arange(n)[:, None], idx+offset), 1)
                offset += size
            draws.append(evaluate(d, years, weights))
        for term, theta, x in zip(TERMS, point, np.vstack(draws).T, strict=True):
            valid = x[np.isfinite(x)]
            c.check(len(valid) > 1, "Undefined bootstrap")
            se = float(np.std(valid, ddof=1))
            lo, hi = 2*theta-np.percentile(valid, [95, 5])
            yield dict(block=block, metric=term, estimate=theta, undefined=reps-len(valid),
                       lower95=lo, upper95=hi, se=se, mde80=2.486475*se)
        print("Completed blocks", years[0], block, reps, flush=True)

def metrics(rows, arm):
    known = [r for r in rows if r["controlActive"] is not None]
    trades = [r for r in known if r["controlActive"]]
    closed = [arm == "early" or (arm == "managed" and r["close"]) for r in trades]
    n, m = len(trades), len(known)
    values = [r[arm] for r in trades]
    paths = [(r["earlyUp"], r["earlyDown"]) if flag else (r["up"], r["down"])
             for r, flag in zip(trades, closed, strict=True)]
    paths = [(u, a) for u, a in paths if u is not None and a is not None]
    durations = [30 if flag else r["minutes"]-31 for r, flag in zip(trades, closed, strict=True)]
    stats = v.fs.economic(values)
    if m and not n:
        stats.update(sumBp=0., ddBp=0.)
    wins = [x for x in values if x>0]
    losses = [x for x in values if x<0]
    return dict(arm=arm, opened=len(rows), known=m, unavailable=len(rows)-m, abstain=m-n, buys=n,
                hold=n-sum(closed), close=sum(closed), minutes=v.avg(durations), wins=len(wins),
                losses=len(losses), flat=n-len(wins)-len(losses), meanWin=v.avg(wins),
                meanLoss=v.avg(losses), hit=p.ratio(len(wins), n), session=p.ratio(sum(values), m),
                session1=p.ratio(sum(values)-n, m), session2=p.ratio(sum(values)-2*n, m),
                earlyStress1=p.ratio(sum(values)-sum(closed), m),
                earlyStress2=p.ratio(sum(values)-2*sum(closed), m), paths=len(paths),
                mfe=v.avg([u for u,a in paths]), mae=v.avg([a for u,a in paths]),
                worstMAE=max((a for u,a in paths), default=None), **stats)


def attribute(rows):
    trades = [r for r in rows if r["controlActive"]]
    closed = [r for r in trades if r["close"]]
    m = sum(r["controlActive"] is not None for r in rows)
    diff = sum(r["managed"]-r["control"] for r in trades)
    timing = -sum(r["q"]*r["delta"] for r in trades)
    selection = sum((r["q"]-r["close"])*r["delta"] for r in trades)
    # Split the positive and negative parts so a crossing of zero is counted exactly once.
    gain = [max(0., r["early"])-max(0., r["control"]) for r in closed]
    loss = [min(0., r["early"])-min(0., r["control"]) for r in closed]
    c.check(abs(diff-timing-selection)<1e-7 and abs(diff-sum(gain)-sum(loss))<1e-7, "Bridge")
    pos = lambda xs: sum(max(x, 0.) for x in xs)
    neg = lambda xs: sum(max(-x, 0.) for x in xs)
    return dict(known=m, buys=len(trades), closed=len(closed), improved=sum(r["delta"]<0 for r in closed),
                worse=sum(r["delta"]>0 for r in closed), avoidedLoss=pos(loss) if m else None,
                extraLoss=neg(loss) if m else None, preservedGain=pos(gain) if m else None,
                missedGain=neg(gain) if m else None, deltaBp=diff if m else None,
                increment=p.ratio(diff, m), perTrade=p.ratio(diff, len(trades)),
                timing=p.ratio(timing, m), selection=p.ratio(selection, m),
                equivalent=p.ratio(timing+sum(r["control"] for r in trades), m),
                vsEarly=p.ratio(sum(r["managed"]-r["early"] for r in trades), m))


def diagnostic(rows):
    trades = [r for r in rows if r["controlActive"]]
    out = dict(n=len(trades), predicted=None, actual=None, rmse=None, correct=None,
               pearson=None, spearman=None, holdDelta=None, closeDelta=None)
    if trades:
        x = np.array([r["forecast"] for r in trades])
        y = np.array([r["delta"] for r in trades])
        w = np.full(len(x), 1/len(x))
        out.update(predicted=x.mean(), actual=y.mean(), rmse=np.sqrt(w@(x-y)**2),
                   correct=int(((x<0)==(y<0)).sum()), pearson=corr(x,y,w),
                   spearman=corr(ranks(x,w), ranks(y,w), w),
                   holdDelta=v.avg(list(y[x>=0])), closeDelta=v.avg(list(y[x<0])))
    return out


def concentration(rows):
    # An unchanged exit has exactly zero increment, even if Y-K differs from
    # the direct bilateral expression by floating point roundoff.
    joint = [dict(day=r["day"], cycle=r["cycle"], control=r["control"],
                  path=r["managed"] if r["close"] else r["control"]) for r in rows]
    for z in p.robustness(joint):
        if z["metric"] == "path":
            z["metric"] = "managed"
        elif z["top5Share"] is None:
            z["bestMonth"] = None
        yield z


def reports(d, guard, counts):
    out = defaultdict(list)
    out["coverage"] = counts
    for sample, years in p.WINDOWS.items():
        models = []
        point = evaluate(d, years, np.ones((1, len(d.rows))), models)[0]
        test = [r for r in d.rows if r["cycle"] in years]
        out["models"].extend(dict(sample=sample, **z) for z in models)
        for label, part in base.groups(test, years):
            header = dict(sample=sample, period=label)
            stats = [metrics(part, k) for k in ("control", "early", "managed")]
            out["periods"].extend(dict(**header, **s) for s in stats)
            attribution = attribute(part)
            out["attribution"].append(dict(**header, **attribution))
            if label == "All" or label.startswith("C"):
                out["diagnostics"].append(dict(**header, **diagnostic(part)))
            if label == "All":
                expected = [attribution[k] for k in TERMS[:5]]
                expected.extend(stats[2][k] for k in ("session", "session2", "earlyStress2"))
                c.check(np.allclose(point, expected, atol=1e-8, rtol=0), "Economic reconciliation")
                out["sensitivity"].extend(dict(sample=sample, **z) for z in concentration(part))
        out["uncertainty"].extend(dict(sample=sample, **z) for z in intervals(d, years, point, guard))
    return {name+".tsv":encode(records) for name,records in out.items()}, encode(d.rows)


def run():
    start = time.monotonic()
    readings = []

    def guard():
        readings.append(monitor.resources()[:3])
        c.check(time.monotonic()-start < 1800, "Runtime limit")

    guard()
    sealed = freeze()
    PRIVATE.mkdir()
    c.report(PRIVATE/"freeze.json", sealed)
    for attempt in (1, 2):
        guard()
        c.check(freeze() == sealed, "Source drift")
        c.write(PRIVATE/f"pass{attempt}.started", datetime.now(timezone.utc).isoformat().encode())
        d = inventory(guard, sealed)
        counts = coverage(d)
        guard()
        print("Verified coverage", attempt, flush=True)
        public, raw = reports(d, guard, counts)
        del d
        guard()
        c.check(freeze() == sealed and sum(map(len, public.values()))+2*len(raw) < 249*2**20, "Release")
        c.write(PRIVATE/f"pass{attempt}.tsv", raw)
        evidence = dict(**sealed, private=c.digest(raw), tables={k:c.digest(x) for k,x in public.items()})
        seal = c.report(PRIVATE/f"pass{attempt}.json", evidence)
        if attempt == 1:
            first = seal
        else:
            c.check(seal == first and raw == c.read(PRIVATE/"pass1.tsv"), "Reproduction")
        print("Verified pass", attempt, round(time.monotonic()-start, 2), flush=True)
    guard()
    for name, buf in public.items():
        c.write(DOC/name, buf)
    c.check(c.report(DOC/"evidence.json", evidence) == first, "Evidence")
    print("Seal", first, "Initial/min/final GiB", [[round(x/2**30, 3) for x in s]
          for s in (readings[0], list(map(min, zip(*readings))), readings[-1])])


if __name__ == "__main__":
    run()
