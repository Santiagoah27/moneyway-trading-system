"""Isolated Development-only walk-forward Ridge. No orders or external calls."""
from datetime import datetime, timezone
import json
import os
from pathlib import Path
from statistics import median
import time

import nasdaq_temporary_pressure as pressure
from nasdaq_temporary_pressure import prior, mid, avg, c, encode, fs, monitor, np, MIN

DOC = prior.audit.DOC / "nasdaq-conditional-expectation-v1"
PRIVATE = Path(os.environ["LOCALAPPDATA"]) / "MoneyWay-Ridge-4c7fbb48" / "batch"
PIN = "4483b5ba985ff1d5be8e50d04e31455b635ff8617af1a86137229aba6a09b32c"
FEATURES = ("previous", "fourPrior", "previousRV", "gap", "opening", "openingRV")
ARMS = ("Full", "InterceptOnly", "Reduced", "AlwaysBuy", "Mix")
METRICS = ("session", "sessionPlus2", *("vs"+a for a in ARMS[1:]))
YEARS = tuple(range(2013, 2021))


def log_return(a, b):
    return 10000*np.log(b/a) if a and b else None


def volatility(marks):
    if all(marks):
        return float(np.linalg.norm(10000*np.diff(np.log(marks))))


def spread(bar):
    return 10000*(bar[5]-bar[3])/mid(bar) if bar else None


def context(history, bars):
    """Use only the prefix available at 10:00. Keep invalid predecessors in sequence."""
    def close(bar):
        return mid(bar) if bar else None

    o = (bars[0][0]+bars[0][4])/2 if bars[0] else None
    last = history[-1] if history else (None, None, None)
    features = (log_return(last[0], last[1]),
                log_return(history[-5][0], history[-2][1]) if len(history) >= 5 else None,
                last[2], log_return(last[1], o), log_return(o, close(bars[29])),
                volatility([o]+[close(b) for b in bars[:30]]))
    x = dict(zip(FEATURES, features, strict=True), spreadT=spread(bars[29]))
    previous = o, close(bars[-1]), volatility([o]+[close(b) for b in bars[29::60]])
    return x, previous


def outcomes(bars):
    a, z = bars[31], bars[-1]
    row = dict(entryOK=int(bool(a)), exitOK=int(bool(z)), exitSpread=spread(z),
               y=None, cost=None, buy=None, sell=None, up=None, down=None)
    if not a or not z:
        return row
    e = (a[0]+a[4])/2
    scale = 10000/e
    y = (mid(z)-e)*scale
    cost = (a[4]-a[0]+z[5]-z[3])*scale/2
    buy, sell = (z[3]-a[4])*scale, (a[0]-z[5])*scale
    c.check(max(abs(y-cost-buy), abs(-y-cost-sell)) < 1e-8, "Crossing mismatch")
    row.update(y=y, cost=cost, buy=buy, sell=sell)
    if all(bars[31:]):
        changes = [0.]+[(mid(b)-e)*scale for b in bars[31:]]
        row.update(up=max(changes), down=-min(changes))
    return row


def observe(days, data, archive, history):
    for day, start, n in days:
        yr = int(day[:4])-int(day[5:7] < "12")
        r = dict(day=day, archive=archive, cycle=yr, minutes=n, startUtcMs=start,
                 model=yr if n and yr >= 2016 else None, decisionMs=None, entryMs=None, endMs=None,
                 **dict.fromkeys((*FEATURES,"spreadT","entryOK","exitOK","exitSpread",
                                  "y","cost","buy","sell","up","down")))
        if n:
            bars = [None if i in fs.CASH_HALTS.get(day, ()) else data[start+i*MIN] for i in range(n)]
            x, prev = context(history, bars)
            r.update(x, **outcomes(bars), decisionMs=start+30*MIN, entryMs=start+31*MIN, endMs=start+n*MIN)
            history.append(prev)
        yield r


class Sample:
    def __init__(self, rows):
        self.rows = rows
        self.x = np.array([[r[k] for k in FEATURES] for r in rows], dtype=float)
        for field in ("y","cost","exitSpread","spreadT"):
            setattr(self, field, np.array([r[field] for r in rows], dtype=float))
        self.available = np.isfinite(self.x).all(axis=1) & np.isfinite(self.spreadT)
        self.valid = self.available & np.isfinite(self.y)
        self.year = np.array([r["cycle"] for r in rows])
        self.sizes = [int(sum(self.year == y)) for y in YEARS]
        c.check(self.year.tolist() == sorted(self.year.tolist()) and min(self.sizes)>0, "Folds")


def ridge(x, y, w):
    """One fit per set of resampled training weights. Average loss plus squared norm."""
    prob = w/w.sum(axis=1, keepdims=True)
    mu = prob @ x
    intercept = prob @ y
    z = x[None,:,:]-mu[:,None,:]
    sd = np.sqrt(np.einsum("bi,bij,bij->bj", prob, z, z))
    sd[sd == 0] = 1
    z /= sd[:,None,:]
    left = (prob[:,:,None]*z).transpose(0,2,1)
    gram = left @ z + np.eye(x.shape[1])
    rhs = left @ (y-intercept[:,None])[:,:,None]
    beta = np.linalg.solve(gram, rhs)[:,:,0]
    return intercept, mu, sd, beta


def predict(fit, x):
    alpha, mu, sd, beta = fit
    return alpha[:,None]+((x[None,:,:]-mu[:,None,:])/sd[:,None,:]*beta[:,None,:]).sum(2)


def threshold(pred, estimate):
    return np.where(np.abs(pred) > estimate+2., np.sign(pred), 0.)


def forecast(data, year, weights):
    train = (data.year < year) & data.valid
    ids = np.flatnonzero((data.year == year) & data.available)
    w = weights[:,train]
    c.check(bool(np.all(w.sum(1)>0)), "Empty training set")
    x, y = data.x[train], data.y[train]
    full, reduced = ridge(x,y,w), ridge(x[:,3:],y,w)
    exit_mean = (w @ data.exitSpread[train])/w.sum(1)
    expected = (data.spreadT[ids]+exit_mean[:,None])/2
    preds = (predict(full,data.x[ids]), np.broadcast_to(full[0][:,None],expected.shape),
             predict(reduced,data.x[ids,3:]))
    return ids, full, reduced, exit_mean, expected, preds


def cycle(data, year, weights, record=None):
    ids, full, reduced, exit_mean, expected, preds = forecast(data, year, weights)
    valid = data.valid[ids]
    w = weights[:,ids]
    y, cost = data.y[ids], data.cost[ids]
    sides = [threshold(p, expected) for p in preds]+[np.ones_like(w)]
    active = sides[0] != 0
    n = (w*(active & valid)).sum(1)
    buys = (w*((sides[0] == 1) & valid)).sum(1)
    share = np.divide(buys,n,out=np.zeros_like(buys),where=n>0)
    results = [np.where(s == 0, 0., s*y-cost) for s in sides]
    results.append(np.where(active, (2*share[:,None]-1)*y-cost, 0.))
    if record is not None:
        models = record
        model = dict(cycle=year, n=int(sum((data.year < year) & data.valid)),
                     intercept=full[0][0], spreadExit=exit_mean[0])
        for j, name in enumerate(FEATURES):
            model["center_"+name] = full[1][0,j]
            model["scale_"+name] = full[2][0,j]
            model["beta_"+name] = full[3][0,j]
            if j >= 3:
                model["reduced_"+name] = reduced[3][0,j-3]
        models.append(model)
        for k, i in enumerate(ids):
            r = data.rows[i]
            r.update(expectedCost=expected[0,k], mixBuy=share[0] if n[0] else None)
            for j, arm in enumerate(ARMS):
                if j < 3:
                    r[arm+"Forecast"] = preds[j][0,k]
                if j < 4:
                    r[arm+"Side"] = int(sides[j][0,k])
                r[arm] = results[j][0,k] if np.isfinite(results[j][0,k]) else None
    def sums(values):
        mask = np.isfinite(values)
        return np.column_stack(((w*np.where(mask,values,0.)).sum(1), (w*mask).sum(1)))
    totals = [sums(results[0]), sums(results[0]-2*active)]
    totals.extend(sums(results[0]-other) for other in results[1:])
    return np.stack(totals,axis=1)


def evaluate(data, weights, record=None):
    totals = sum(cycle(data, y, weights, record) for y in YEARS[3:])
    with np.errstate(invalid="ignore"):
        return totals[:,:,0]/totals[:,:,1]


def bootstrap(data, point, guard, reps):
    for size in (5,10):
        rng = np.random.Generator(np.random.PCG64(20261203))
        draws = []
        for first in range(0,reps,64):
            guard()
            n = min(64,reps-first)
            weights = np.zeros((n,len(data.rows)))
            offset = 0
            for length in data.sizes:
                start = rng.integers(length-size+1,size=(n,(length+size-1)//size))
                ids = (start[:,:,None]+np.arange(size)).reshape(n,-1)[:,:length]
                np.add.at(weights,(np.arange(n)[:,None],ids+offset),1)
                offset += length
            draws.append(evaluate(data,weights))
        for name,theta,col in zip(METRICS,point,np.vstack(draws).T,strict=True):
            values = col[np.isfinite(col)]
            se = float(np.std(values,ddof=1)) if len(values)>1 else None
            lo,hi = (2*theta-np.percentile(values,[95,5]) if len(values) and np.isfinite(theta)
                     else (None,None))
            yield dict(block=size,metric=name,estimate=theta,undefined=reps-len(values),
                       lower95=lo,upper95=hi,se=se,mde80=2.486475*se if se is not None else None)


def inputs(data):
    opened = np.array([r["minutes"] > 0 for r in data.rows])
    for year in YEARS:
        mask = opened & (data.year == year)
        train = opened & (data.year < year)
        count = int(mask.sum())
        fit_n = int((data.valid & train).sum())
        yield dict(cycle=year,opened=count,decisions=int((data.available & mask).sum()),
                   labels=int((data.valid & mask).sum()),missingPrior=int((mask &
                   ~np.isfinite(data.x[:,:3]).all(1)).sum()),
                   missingCurrent=int((mask & ~np.isfinite(data.x[:,3:]).all(1)).sum()),
                   training=fit_n if year >= 2016 else None,
                   fitCoverage=100*fit_n/int(train.sum()) if year >= 2016 else None)


def corr(a,b):
    if len(a)>1 and np.ptp(a)>0 and np.ptp(b)>0:
        return float(np.corrcoef(a,b)[0,1])


def pct(n,d):
    return 100*n/d if d else None


def summary(label, rows, arm, extra=0):
    side = ("Full" if arm=="Mix" else arm)+"Side"
    decisions = [r for r in rows if r[side] is not None]
    known = [r for r in decisions if r[arm] is not None]
    active = [r for r in decisions if r[side]]
    trades = [r for r in known if r[side]]
    values = [r[arm]-extra for r in trades]
    both = [r for r in known if r["Full"] is not None]
    delta = [r["Full"]-r[arm] for r in both]
    paths = [r for r in trades if r["up"] is not None]
    def adverse(r):
        share = r["mixBuy"] if arm=="Mix" else int(r[side]>0)
        return share*r["down"]+(1-share)*r["up"]
    mae = [adverse(r) for r in paths]
    econ = fs.economic(values)
    abstain = len(decisions)-len(active)
    return dict(period=label,arm=arm,extra=extra,opened=len(rows),unavailable=len(rows)-len(decisions),
                abstain=abstain,abstainPct=pct(abstain,len(decisions)),signals=len(active),
                missingEntry=sum(not r["entryOK"] for r in active),
                censored=sum(bool(r["entryOK"]) and not r["exitOK"] for r in active),
                resolved=len(trades),known=len(known),coverage=pct(len(known),len(rows)),
                resolution=pct(len(trades),len(active)),gross=avg([r[arm]+r["cost"] for r in trades]),
                cost=avg([r["cost"] for r in trades]),session=sum(values)/len(known) if known else None,
                paired=len(both),deltaBase=avg(delta),paths=len(paths),mae=avg(mae),
                worstMAE=max(mae,default=None),wins=sum(x>0 for x in values),**econ)


def calibration(label, rows):
    complete = [r for r in rows if r["FullSide"] is not None and r["y"] is not None]
    trades = [r for r in complete if r["FullSide"]]
    x = [r["FullForecast"] for r in complete]
    y = [r["y"] for r in complete]
    expected = [abs(r["FullForecast"])-r["expectedCost"] for r in trades]
    realized = [r["Full"] for r in trades]
    def error(key):
        return avg([(r[key+"Forecast"]-r["y"])**2 for r in complete])
    return dict(period=label,n=len(x),predicted=avg(x),observed=avg(y),corr=corr(x,y),
                mseFull=error("Full"),mseIntercept=error("InterceptOnly"),mseReduced=error("Reduced"),
                trades=len(trades),costForecast=avg([r["expectedCost"] for r in trades]),
                predictedEdge=avg(expected),observedEdge=avg(realized),edgeCorr=corr(expected,realized))


def periods(rows):
    yield "All",rows
    for year in YEARS[3:]:
        yield str(year),[r for r in rows if r["cycle"] == year]
    for name in prior.ARCHIVES:
        yield name,[r for r in rows if r["archive"] == name]
    for first in (True,False):
        yield ("FirstHalf" if first else "SecondHalf"),[r for r in rows if (r["day"] < "2019-06-01")==first]


def stability(rows):
    months = {}
    for r in rows:
        months.setdefault(r["day"][:7],[]).append(r)
    complete = [sum(r["Full"] for r in part) for part in months.values()
                if all(r["Full"] is not None for r in part) and any(r["FullSide"] for r in part)]
    trades = [r for r in rows if r["FullSide"] and r["Full"] is not None]
    sums = {m:sum(r["Full"] for r in group if r["Full"] is not None)
            for m,group in months.items() if any(r["FullSide"] and r["Full"] is not None for r in group)}
    wins = sorted((r["Full"] for r in trades if r["Full"]>0),reverse=True)
    drops = []
    if trades:
        best = max(trades,key=lambda r:r["Full"])["day"]
        month = max(sums,key=sums.get)
        for cut in (best,month):
            drops.append(summary("Without-"+cut,[r for r in rows if not r["day"].startswith(cut)],"Full"))
    for y in YEARS[3:]:
        drops.append(summary(f"WithoutCycle-{y}",[r for r in rows if r["cycle"]!=y],"Full"))
    return drops,dict(completeMonths=len(complete),medianMonth=median(complete) if complete else None,
                      topFiveShare=sum(wins[:5])/sum(wins) if wins else None)


def verdict(coverage, full, intervals, drops, meta):
    if (min(r["fitCoverage"] for r in coverage[3:])<95 or
            min(full[k]["coverage"] for k in ["All",*map(str,YEARS[3:])])<95):
        return "CoverageBlocked"
    f = full["All"]
    if ((f["resolution"] or 0)<90 or f["resolved"]<60 or meta["blocks"]<30
            or any(r["undefined"] for r in intervals)):
        return "Insufficient"
    if ((f["pf"] or 0)<=1 or (meta["medianMonth"] or 0)<=0 or
            min(full[k]["session"] for k in ("FirstHalf","SecondHalf"))<=0 or
            any((r["sumBp"] or 0)<=0 for r in drops[:2]) or f["meanBp"]<=0):
        return "EconomicOrStabilityVeto"
    if all(r["lower95"]>0 for r in intervals):
        return "ExploratorySupportOnly"
    if any(all(r["upper95"]<=0 for r in intervals if r["metric"]==key) for key in METRICS):
        return "Contradicted"
    return "Inconclusive"


def reports(rows, guard, reps=4999):
    for r in rows:
        r.update(expectedCost=None,mixBuy=None)
        for arm in ARMS:
            r[arm] = None
            if arm != "Mix":
                r[arm+"Side"] = None
            if arm in ARMS[:3]:
                r[arm+"Forecast"] = None
    data = Sample(rows)
    coverage = list(inputs(data))
    models = []
    point = evaluate(data,np.ones((1,len(rows))),models)[0]
    intervals = list(bootstrap(data,point,guard,reps))
    test = [r for r in rows if r["minutes"] and r["cycle"]>=2016]
    groups = list(periods(test))
    tables = [summary(name,part,arm) for name,part in groups for arm in ARMS]
    full = {r["period"]:r for r in tables if r["arm"]=="Full"}
    checks = [summary("All",test,"Full",x) for x in (1,2)]
    required = [tables[0]["session"],checks[1]["session"]]+[r["deltaBase"] for r in tables[1:5]]
    c.check(np.allclose(point,np.array(required,dtype=float),equal_nan=True), "Session totals")
    drops, meta = stability(test)
    meta["blocks"] = 0
    for year in YEARS[3:]:
        part = [r for r in rows if r["cycle"]==year]
        meta["blocks"] += sum(any(r["FullSide"] and r["Full"] is not None for r in part[i:i+5])
                              for i in range(0,len(part)-4,5))
    meta["decision"] = verdict(coverage,full,intervals,drops,meta)
    public = {"coverage.tsv":encode(coverage),"models.tsv":encode(models),"economics.tsv":encode(tables),
              "calibration.tsv":encode([calibration(k,p) for k,p in groups]),
              "uncertainty.tsv":encode(intervals),"sensitivity.tsv":encode(checks+drops)}
    return public,encode(rows),meta


def run():
    started = time.monotonic()
    samples = []

    def guard():
        samples.append(monitor.resources()[:3])
        c.check(time.monotonic()-started < 1800, "Time budget")

    def plan():
        sources = [Path(__file__), Path(__file__).parents[2]/"tests/tools/test_nasdaq_conditional_expectation.py"]
        sources.extend(Path(x.__file__) for x in (prior, pressure, fs, prior.audit, c, monitor))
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
        observations, history = [], []
        for archive, early, days in zip(prior.ARCHIVES, (True,False), calendars, strict=True):
            data = prior.quotes(early, days, guard, select=pressure.required)
            guard()
            observations.extend(observe(days, data, archive, history))
            del data
            guard()
        guard()
        public, ledger, meta = reports(observations, guard)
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
