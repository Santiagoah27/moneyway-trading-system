"""Short-horizon Ridge, private Development only. Frozen initial decisions."""
from collections import defaultdict
from datetime import datetime, timezone
from pathlib import Path
import time

import nasdaq_horizon_capture as h
from nasdaq_horizon_capture import annual, c, encode, MIN, monitor, np, opening, prior, seq, v

DOC = h.DOC.parent / "nasdaq-short-horizon-learning-v1"
PRIVATE = annual.HOME / "MoneyWay-Short-00e6aa89"
PIN = "4912b769ce20660beeecdaf09ded19404fa2386b35d3601a44aee08657231c46"
SOURCE = "75e11e8b26dd31b0f9c997126cc6bd5413eae0e7d793277e96d51ac9573d3a09"
ARMS = ("static", "short")
REFS = ("reduced", "original", "oldBlock", "always", "cash")
TERMS = ("increment", "stress2", "learning", "information", "session",
         "session2", "lateTrade", "selection", "vsOriginal", "vsAlways")


def freeze():
    proof = annual.pinned(h.DOC/"evidence.json", SOURCE)
    pins = h.freeze()
    c.check(all(proof[k] == x for k,x in pins.items()), "Predecessor drift")
    for i in (1,2):
        annual.pinned(h.PRIVATE/f"pass{i}.json", SOURCE)
        c.check(c.digest(c.read(h.PRIVATE/f"pass{i}.tsv")) == proof["private"], "Old ledger")
    paths = (Path(__file__), DOC/"contract.md", annual.ROOT/"tests/tools/test_nasdaq_short_horizon_learning.py")
    sources = {p.name: prior.lf(p) for p in paths}
    c.check(sources["contract.md"] == PIN, "Contract")
    return dict(sourceLF=sources, inputs=pins, priorEvidence=SOURCE, priorLedger=proof["private"],
                status="CoverageBlocked")


def relabel(r, data):
    start, n = r["startUtcMs"], r["minutes"]
    bars = [None if j in v.fs.CASH_HALTS.get(r["day"], ()) else data.get(start+j*MIN)
            for j in range(n)]
    for j, z in enumerate(r["slots"]):
        t = 60+30*j
        end = start+(t+30)*MIN
        c.check(z["decisionMs"] == start+t*MIN and z["entryMs"] == start+(t+1)*MIN
                and end <= r["endMs"], "Boundary")
        z.update(h.block_path(bars,t), endMs=end)
        if z["prefix"]:
            c.check(all(bars[:t]) and z["spread"] == v.spread(bars[t-1]), "Prefix")


def inventory(seal, guard):
    source = h.ledger(seal["inputs"])
    rows, history, old = [], [], []

    def collect(days, data, archive, deps=None):
        for r in seq.observe(days, data, archive, history, deps):
            saved = source.pop(r["day"])
            for k in ("archive","startUtcMs","minutes","cycle"):
                c.check(saved[k] == r[k], "Calendar")
            for a,b,keys in [(r,saved,(*v.FEATURES,"spreadT"))]+[
                    (z,x,("prefix","update","updateRV","spread","remaining"))
                    for z,x in zip(r["slots"],saved["slots"],strict=True)]:
                for key in keys:
                    c.check((None if a[key] is None else round(float(a[key]),9)) == b[key],
                            "Frozen design "+key)
            if r["cycle"] >= 2016:
                ref = h.session(saved,data)
                old.append(ref)
                r["policy"] = ref
            relabel(r,data)
            rows.append(r)
        guard()

    calendars = [list(prior.calendar(b)) for b in (True,False)]
    prior.validate_calendar(calendars)
    for name,early,days in zip(prior.ARCHIVES,(True,False),calendars,strict=True):
        collect(days,prior.quotes(early,days,guard,select=v.pressure.required),name)
    recent, deps = defaultdict(lambda:None), {}
    for item in annual.RECENT:
        part, info, _ = annual.transfer(item,guard)
        c.check(not (recent.keys() & part.keys() or deps.keys() & info.keys()), "Overlap")
        recent.update(part)
        deps.update(info)
        guard()
    c.check(len(recent)==412214 and len(deps)==1118,"Scope")
    collect(annual.calendar(deps),recent,"Transfer",deps)
    daily = [dict(day=r["day"],cycle=r["cycle"],minutes=r["minutes"],arm=k,**{
        "duration" if field=="minutes" else field:value for field,value in r[k].items()})
        for r in old for k in h.ARMS]
    raw = encode(daily)+b"\n"+encode([z for r in old for z in r["clocks"]])
    c.check(not source and c.digest(raw) == seal["priorLedger"], "Full comparator reproduction")
    for r in old:
        r["oldBlock"] = r.pop("block")
        for k in ("initial","risk","clocks"):
            del r[k]
    return rows


def dataset(rows):
    d = seq.dataset(rows)
    d.early = np.zeros(len(rows),bool)
    d.base = {k:np.full(len(rows),np.nan) for k in REFS}
    d.minutes = np.array([r["minutes"] for r in rows])
    for i,r in enumerate(rows):
        if "policy" in r:
            p = r["policy"]
            c.check(d.available[i] == (p["reduced"]["active"] is not None), "Initial support")
            d.early[i] = bool(p["reduced"]["active"])
            for k in REFS:
                d.base[k][i] = p[k]["buy"]
    return d


def fold(d, year, weights):
    # All usable historical clocks, including counterfactual observations, one mass per day.
    end = np.searchsorted(d.year,year)
    fits, close = seq.pooled(d.stats[:end],weights[:,:end])
    ids = np.flatnonzero((d.year==year) & d.available)
    cost = (d.spread[ids]+close[:,None,None])/2
    scores, choices = [], []
    for alpha,mu,sd,beta in fits:
        b = beta/sd
        x = d.design[ids,:,:b.shape[1]].reshape(-1,b.shape[1])
        y = (b@x.T)+(alpha-(b*mu).sum(1))[:,None]
        gross = y.reshape(cost.shape)
        scores.append(gross)
        choices.append(seq.first_choice(d.early[ids][None,:], d.needed[ids], d.prefix[ids],
                                        opening.decide(gross,cost)))
    return ids, fits, close, cost, scores, choices


def record(d, year, bundle, models):
    ids, fits, close, cost, scores, choices = bundle
    train = d.year < year
    for arm,fit in zip(ARMS,fits,strict=True):
        alpha,mu,sd,beta = fit
        model = dict(cycle=year, arm=arm, cutoff=f"{year}-12-01", opened=int(sum(d.minutes[train]>0)),
                     days=int(sum(d.labels[train]>0)), labels=int(sum(d.labels[train])),
                     intercept=alpha[0], exitMean=close[0])
        for key,x in zip(("mean","sd","beta"),(mu,sd,beta)):
            for j,name in enumerate(seq.NAMES):
                model[key+"_"+name] = x[0,j] if j<x.shape[1] else None
        models.append(model)
    for i in np.flatnonzero(d.year==year):
        p = d.rows[i]["policy"]
        p["risk"], p["clocks"] = [], []
        for arm in ARMS:
            p[arm] = h.position(None)
    for j,i in enumerate(ids):
        r = d.rows[i]
        p = r["policy"]
        for arm,choice in zip(ARMS,choices,strict=True):
            idx = int(choice[0,j])
            if idx == 0:
                p[arm] = p["reduced"]
            else:
                p[arm] = h.position(idx,r["slots"][idx-1],29) if idx>0 else h.position(idx)
        if d.early[i]:
            continue
        for m,z in enumerate(r["slots"]):
            if not z["prefix"]:
                break
            clock = dict(day=r["day"],slot=m+1,decisionMs=z["decisionMs"],entryMs=z["entryMs"],
                         exitMs=z["endMs"],spread=z["spread"],expected=cost[0,j,m],
                         **dict(zip(seq.NAMES,d.design[i,m])),**{k:z[k] for k in h.FIELDS})
            for arm,score in zip(ARMS,scores,strict=True):
                idx = p[arm]["index"]
                clock[arm] = score[0,j,m]
                clock[arm+"Eligible"] = int(idx<0 or idx>=m+1)
                clock[arm+"Selected"] = int(idx==m+1)
            clock["selected"] = clock["shortSelected"]
            p["clocks"].append(clock)
            if clock["shortEligible"] and clock["buy"] is not None:
                p["risk"].append(clock)


def benchmark(choice, late, minutes, early, w):
    """Recompute frequency and risk sets after each resampled first passage."""
    slots = np.arange(1,seq.CLOCKS+1)
    at_risk = (choice[:,:,None]<0) | (choice[:,:,None]>=slots)
    valid = np.isfinite(late) & ~early[:,None]
    chosen = choice[:,:,None] == slots
    total = np.zeros(len(w))
    for duration in (210,390):
        mask = valid & (minutes[:,None]==duration)
        mass = w[:,:,None]*at_risk*mask
        count = mass.sum(1)
        value = (mass*np.nan_to_num(late)).sum(1)
        buys = (mass*chosen).sum(1)
        total += (np.divide(value,count,out=np.zeros_like(value),where=count>0)*buys).sum(1)
    return total


def evaluate(d, years, weights, models=None):
    sums = np.zeros((len(weights),len(TERMS)))
    counts = np.zeros_like(sums)
    for year in years:
        bundle = fold(d,year,weights)
        ids, _, _, _, _, choices = bundle
        if models is not None:
            record(d,year,bundle,models)
        w = weights[:,ids]
        base = d.base["reduced"][ids]
        late = d.buy[ids]
        control, policy = [seq.outcomes(z,base,late) for z in choices]
        choice = choices[1]
        delta = policy-base
        added = choice>0
        data = (delta,delta-2*added,policy-d.base["oldBlock"][ids],policy-control,policy,
                policy-2*(choice>=0),np.where(added,policy,np.nan),delta,
                policy-d.base["original"][ids],policy-d.base["always"][ids])
        for j,x in enumerate(data):
            ok = np.isfinite(x)
            sums[:,j] += (w*np.where(ok,x,0.)).sum(1)
            counts[:,j] += (w*ok).sum(1)
        sums[:,7] -= benchmark(choice,late,d.minutes[ids],d.early[ids],w)
    return np.divide(sums,counts,out=np.full_like(sums,np.nan),where=counts>0)


def intervals(d, years, point, guard, reps=4999):
    sizes = d.sizes[:years[-1]-annual.YEARS[0]+1]
    for block in (5, 10):
        rng = np.random.default_rng(20261203)
        draws = []
        for first in range(0, reps, 64):
            guard()
            n = min(64, reps-first)
            weights = np.zeros((n, len(d.rows)))
            offset = 0
            for size in sizes:
                starts = rng.integers(size-block+1, size=(n, (size+block-1)//block))
                ids = (starts[:, :, None]+np.arange(block)).reshape(n, -1)[:, :size]
                np.add.at(weights, (np.arange(n)[:, None], ids+offset), 1)
                offset += size
            draws.append(evaluate(d, years, weights))
        for term, theta, draws_for_term in zip(TERMS, point, np.vstack(draws).T, strict=True):
            valid = draws_for_term[np.isfinite(draws_for_term)]
            se = lo = hi = np.nan
            if len(valid)>1 and np.isfinite(theta):
                se = float(np.std(valid, ddof=1))
                lo, hi = 2*theta-np.percentile(valid, [95, 5])
            yield dict(block=block, metric=term, estimate=theta, undefined=reps-len(valid),
                       lower95=lo, upper95=hi, se=se, mde80=2.486475*se)




def ranks(x, w):
    # Weighted midranks, keeping tied predictions together.
    _, loc = np.unique(x, return_inverse=True)
    mass = np.bincount(loc, weights=w)
    return (np.cumsum(mass)-.5*mass)[loc]


def corr(x, y, w):
    if np.ptp(x)==0 or np.ptp(y)==0:
        return None
    a,b = x-w@x, y-w@y
    return h.ratio(w@(a*b),np.sqrt((w@a**2)*(w@b**2)))


def diagnostics(rows, arm, scope):
    points, count = [], 0
    for r in rows:
        clocks = [z for z in r["clocks"] if scope=="Potential" or z[arm+scope]]
        count += len(clocks)
        valid = [z for z in clocks if z["buy"] is not None]
        points.extend((z[arm]-z["expected"],z["buy"],1/len(valid),z["slot"]) for z in valid)
    stats = dict(arm=arm,scope=scope,clocks=count,unknown=count-len(points),days=0,
                 predicted=None,observed=None,bias=None,rmse=None,pearson=None,spearman=None)
    groups = []
    if points:
        x,y,w,slot = np.array(points).T
        stats["days"] = round(w.sum())
        w /= w.sum()
        u = ranks(x,w)
        stats.update(predicted=w@x,observed=w@y,bias=w@(x-y),rmse=np.sqrt(w@(x-y)**2),
                     pearson=corr(x,y,w),spearman=corr(u,ranks(y,w),w))
        bands = {"Low":u<1/3,"Middle":(u>=1/3)&(u<2/3),"High":u>=2/3}
        if scope=="Selected":
            bands.update(First=slot==1,Subsequent=slot>1)
        for name, mask in bands.items():
            mass = w[mask].sum()
            groups.append(dict(arm=arm,scope=scope,band=name,clocks=int(mask.sum()),weight=mass,
                               predicted=h.ratio(w[mask]@x[mask],mass),
                               observed=h.ratio(w[mask]@y[mask],mass)))
    return stats,groups


def summarize(out, sample, rows, years, point):
    for r in rows:
        r["block"] = r["short"]  # Projection for the fixed horizon accounting functions.
    for period, part in h.periods(rows,years):
        key = dict(sample=sample,period=period)
        waits = [r for r in part if r["reduced"]["active"]==0]
        for arm in (*ARMS,*REFS):
            out["periods"].append(dict(**key, **h.metrics(part,arm)))
            if arm in (*ARMS,"original","oldBlock"):
                out["late"].append(dict(**key, **h.metrics(waits,arm)))
        pairs = {arm:h.paired(part,arm) for arm in ("static",*REFS)}
        out["paired"].extend(dict(**key,**p) for p in pairs.values())
        if period!="All" and not period.startswith("C"):
            continue
        eq = h.equivalent(part)
        out["equivalent"].append(dict(**key,**eq))
        for arm in ARMS:
            for scope in ("Potential","Eligible","Selected"):
                stats,bands = diagnostics(waits,arm,scope)
                out["calibration"].append(dict(**key,**stats))
                out["magnitude"].extend(dict(**key,**g) for g in bands)
            for i in range(seq.CLOCKS+1):
                subset = [r for r in part if r[arm]["index"]==i]
                t = 601+30*i
                out["timing"].append(dict(**key,entryET=f"{t//60:02}:{t%60:02}",**h.metrics(subset,arm)))
        if period=="All":
            full, late = h.metrics(part,"short"),h.metrics(waits,"short")
            expected = [pairs["reduced"]["increment"],pairs["reduced"]["increment2"],
                        pairs["oldBlock"]["increment"],pairs["static"]["increment"],
                        full["session"],full["session2"],late["meanBp"],eq["perSession"],
                        pairs["original"]["increment"],pairs["always"]["increment"]]
            c.check(np.allclose(point,np.array(expected,float),equal_nan=True,atol=1e-7,rtol=0),
                    "Ledger reconciliation")
    comp = [dict(day=r["day"],cycle=r["cycle"],path=r["short"]["buy"],control=r["reduced"]["buy"])
            for r in rows]
    for row in opening.robustness(comp):
        out["concentration"].append(dict(sample=sample,**row))
    for year in years:
        cohort = [r for r in rows if r["cycle"]==year]
        flags = [r["reduced"]["active"]==0 and r["short"]["active"] and
                 r["short"]["buy"] is not None for r in cohort]
        count = sum(any(flags[i:i+5]) for i in range(0,len(flags)-4,5))
        out["support"].append(dict(sample=sample,cycle=year,nominal=len(cohort),informative5=count))


def reports(rows,guard):
    d = dataset(rows)
    out = defaultdict(list)
    policies = []
    for sample,years in opening.WINDOWS.items():
        models = []
        point = evaluate(d,years,np.ones((1,len(rows))),models)[0]
        test = [r["policy"] for r in rows if r["cycle"] in years]
        for r in test:
            if r["reduced"]["active"]:
                c.check(all(r[k]==r["reduced"] for k in ARMS), "Changed early buy")
        c.check(h.metrics(test,"reduced")["resolved"]=={"Original":113,"Recent":337}[sample],
                "Initial BUY count")
        out["models"].extend(dict(sample=sample,**m) for m in models)
        summarize(out,sample,test,years,point)
        policies.extend(test)
        guard()
        print("Reconciled",sample,flush=True)
        out["uncertainty"].extend(dict(sample=sample,**z) for z in intervals(d,years,point,guard))
    daily = [dict(day=r["day"],cycle=r["cycle"],arm=arm,**r[arm])
             for r in policies for arm in (*ARMS,*REFS)]
    raw = encode(daily)+b"\n"+encode([z for r in policies for z in r["clocks"]])
    return {name+".tsv":encode(records) for name,records in out.items()}, raw


def run():
    start = time.monotonic()
    samples = []

    def guard():
        samples.append(monitor.resources()[:3])
        c.check(time.monotonic()-start < 3600, "Runtime limit")

    guard()
    sealed = freeze()
    PRIVATE.mkdir()
    c.report(PRIVATE/"freeze.json", sealed)
    for attempt in (1, 2):
        guard()
        c.check(freeze() == sealed, "Input drift")
        c.write(PRIVATE/f"pass{attempt}.started", datetime.now(timezone.utc).isoformat().encode())
        rows = inventory(sealed, guard)
        guard()
        print("Verified inventory", attempt, len(rows), flush=True)
        public, raw = reports(rows, guard)
        del rows
        guard()
        c.check(freeze() == sealed and sum(map(len, public.values()))+2*len(raw) < 249*2**20, "Release")
        c.write(PRIVATE/f"pass{attempt}.tsv", raw)
        evidence = dict(**sealed, private=c.digest(raw), tables={k:c.digest(x) for k,x in public.items()})
        seal = c.report(PRIVATE/f"pass{attempt}.json", evidence)
        if attempt == 1:
            first = seal
        else:
            c.check(first == seal and raw == c.read(PRIVATE/"pass1.tsv"), "Reproduction")
        print("Verified pass", attempt, round(time.monotonic()-start, 2), flush=True)
    guard()
    for name, buf in public.items():
        c.write(DOC/name, buf)
    c.check(c.report(DOC/"evidence.json", evidence) == first, "Evidence")
    print("Seal", first, "Initial/min/final GiB", [[round(x/2**30, 3) for x in s]
          for s in (samples[0], list(map(min, zip(*samples))), samples[-1])])


if __name__ == "__main__":
    run()
