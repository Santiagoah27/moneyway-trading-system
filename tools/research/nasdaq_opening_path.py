"""One offline comparison of an opening-path column against Reduced BUY."""
from collections import defaultdict
from datetime import datetime, timezone
import json
from pathlib import Path
import time

import nasdaq_ridge_annual as annual
from nasdaq_ridge_annual import v, c, encode, monitor, np, prior, MIN
import nasdaq_selection_attribution as ledger

DOC = v.DOC.parent / "nasdaq-opening-path-v2"
PRIVATE = annual.HOME / "MoneyWay-Opening-Path-26a79657"
PIN = "98bdf5ab083cd081ce36a07116f136f6071b5562527b626fb3a3fb22fb458c36"
WINDOWS = {"Original":v.YEARS[3:], "Recent":annual.TEST}
NAMES = ("gap","opening","openingRV","tilt")
TERMS = ("increment","session","session2","vsAlwaysBuy","selection","increment1","increment2")
WEIGHTS = (np.arange(1,31)-15.5)/np.sqrt(2247.5)


def tilt(prefix):
    c.check(len(prefix)==30, "Exactly 30 completed minutes")
    if not all(prefix):
        return None
    marks = [(prefix[0][0]+prefix[0][4])/2]+[v.mid(b) for b in prefix]
    c.check(min(marks)>0, "Nonpositive opening mark")
    return float(WEIGHTS @ (10000*np.diff(np.log(marks))))


def observe(days, data, archive, history, deps=None):
    for r in v.observe(days,data,archive,history):
        day = r["day"]
        allowed = deps is None or deps.get(day,{}).get("state")=="Candidate"
        if not allowed:
            for field in (*v.FEATURES,"spreadT","entryOK","exitOK","exitSpread",
                          "y","cost","buy","sell","up","down"):
                r[field] = None
        z = None
        if allowed and r["minutes"]:
            start = r["startUtcMs"]
            prefix = [None if i in v.fs.CASH_HALTS.get(day,()) else data[start+i*MIN]
                      for i in range(30)]
            z = tilt(prefix)
            c.check(r["decisionMs"]==start+30*MIN and r["entryMs"]==start+31*MIN
                    and r["endMs"]==start+r["minutes"]*MIN, "Clock")
        c.check((z is None)==(r["openingRV"] is None), "Opening mask changed")
        r.update(tilt=z,expected=None,controlForecast=None,pathForecast=None,
                 controlActive=None,pathActive=None,control=None,path=None)
        yield r


def observations(guard):
    rows, history = [], []
    calendars = [list(prior.calendar(early)) for early in (True,False)]
    prior.validate_calendar(calendars)
    for archive, early, days in zip(prior.ARCHIVES,(True,False),calendars,strict=True):
        data = prior.quotes(early,days,guard,select=v.pressure.required)
        rows.extend(observe(days,data,archive,history))
        del data
        guard()
    recent, deps = defaultdict(lambda:None), {}
    for source in annual.RECENT:
        part, info, _ = annual.transfer(source,guard)
        c.check(not (part.keys() & recent.keys() or deps.keys() & info.keys()), "Overlap")
        recent.update(part)
        deps.update(info)
        del part
        guard()
    c.check(len(deps)==1118 and len(recent)==412214, "Authorized perimeter")
    rows.extend(observe(list(annual.calendar(deps)),recent,"Transfer",history,deps))
    return rows


def forecast(data,year,w):
    train = (data.year<year) & data.valid
    ids = np.flatnonzero((data.year==year) & data.available)
    weights = w[:,train]
    c.check(np.all(weights.sum(1)>0), "Empty training set")
    x, y = data.design[train],data.y[train]
    exit_mean = weights @ data.exitSpread[train]/weights.sum(1)
    expected = (data.spreadT[ids]+exit_mean[:,None])/2
    base = v.ridge(x[:,:3],y,weights)
    path = v.ridge(x,y,weights)
    return (ids,expected,exit_mean,path,v.predict(base,data.design[ids,:3]),
            v.predict(path,data.design[ids]))


def decide(pred,expected):
    return pred > expected+2.


def evaluate(data,years,w,models=None):
    totals = np.zeros((len(w),len(TERMS),2))
    for year in years:
        ids,expected,ex,fit,base,path = forecast(data,year,w)
        a,b = decide(base,expected),decide(path,expected)
        # Missing labels are not known zero unless the decision was abstention.
        returns = data.y[ids]-data.cost[ids]
        old,new = np.where(a,returns,0.),np.where(b,returns,0.)
        weights = w[:,ids]
        valid = data.valid[ids]
        count = (weights*valid).sum(1)
        p = np.divide((weights*(valid & b)).sum(1),count,
                      out=np.zeros_like(count),where=count>0)
        diff = new-old
        change = b.astype(float)-a
        for j,series in enumerate((diff,new,new-2*b,new-returns,new-p[:,None]*returns,
                                   diff-change,diff-2*change)):
            mask = np.isfinite(series)
            totals[:,j,0] += (weights*np.where(mask,series,0.)).sum(1)
            totals[:,j,1] += (weights*mask).sum(1)
        if models is None:
            continue
        train = (data.year<year) & data.valid
        model = dict(cycle=year,labels=int(train.sum()),intercept=fit[0][0],exitSpread=ex[0])
        for k,name in enumerate(NAMES):
            for key,vec in zip(("mean","scale","beta"),fit[1:],strict=True):
                model[key+"_"+name] = vec[0,k]
        models.append(model)
        for k,i in enumerate(ids):
            r = data.rows[i]
            r.update(expected=expected[0,k],controlForecast=base[0,k],pathForecast=path[0,k],
                     controlActive=int(a[0,k]),pathActive=int(b[0,k]),
                     control=float(old[0,k]) if np.isfinite(old[0,k]) else None,
                     path=float(new[0,k]) if np.isfinite(new[0,k]) else None)
            if valid[k]:
                c.check(abs(returns[k]-r["buy"])<1e-8, "Bilateral identity")
    with np.errstate(invalid="ignore", divide="ignore"):
        return totals[:,:,0]/totals[:,:,1]


def intervals(data,years,point,guard,reps=4999):
    # Draw nominal rows, including gaps. Each decision keeps its real historical lags.
    sizes = data.sizes[:years[-1]-annual.YEARS[0]+1]
    for block in (5,10):
        rng = np.random.Generator(np.random.PCG64(20261203))
        draws = []
        for first in range(0,reps,64):
            guard()
            n = min(64,reps-first)
            weights = np.zeros((n,len(data.rows)))
            offset = 0
            for size in sizes:
                starts = rng.integers(size-block+1,size=(n,(size+block-1)//block))
                idx = (starts[:,:,None]+np.arange(block)).reshape(n,-1)[:,:size]
                np.add.at(weights,(np.arange(n)[:,None],idx+offset),1)
                offset += size
            draws.append(evaluate(data,years,weights))
        for term,theta,x in zip(TERMS,point,np.vstack(draws).T,strict=True):
            valid = x[np.isfinite(x)]
            c.check(len(valid)>1, "Insufficient bootstrap")
            se = float(np.std(valid,ddof=1))
            lo,hi = 2*theta-np.percentile(valid,[95,5])
            yield dict(block=block,metric=term,estimate=theta,undefined=reps-len(valid),
                       lower95=float(lo),upper95=float(hi),se=se,mde80=2.486475*se)


def verify(sample,rows):
    _,_,groups = ledger.load(sample)
    ref = {r["day"]:r for part in groups.values() for r in part}
    c.check(len(rows)==len(ref), "Calendar length")
    for r in rows:
        old = ref.pop(r["day"])
        for key in (*v.FEATURES,"spreadT","y","cost","buy","down","exitSpread"):
            x = r[key]
            c.check(("ND" if x is None else f"{x:.9f}")==old[key], "Input mismatch "+key)
        side = old["ReducedSide"]
        c.check(r["controlActive"]==(None if side=="ND" else int(side=="1")), "Control side")
        if side!="ND":
            c.check(abs(r["controlForecast"]-float(old["ReducedForecast"]))<1e-7 and
                    abs(r["expected"]-float(old["expectedCost"]))<1e-7,"Control forecast")
            if side=="1":
                c.check(("ND" if r["control"] is None else f"{r['control']:.9f}")==old["Reduced"],
                        "Control crossing")
    c.check(not ref, "Missing dates")


def groups(rows,years):
    opened = [r for r in rows if r["minutes"]]
    yield "All",opened
    split = str(years[0]+3)+"-06"
    yield "FirstHalf",[r for r in opened if r["day"][:7]<split]
    yield "SecondHalf",[r for r in opened if r["day"][:7]>=split]
    for key in (lambda r:"C"+str(r["cycle"]),lambda r:r["day"][:4],lambda r:r["day"][:7]):
        parts = defaultdict(list)
        for r in opened:
            parts[key(r)].append(r)
        yield from parts.items()


def ratio(a,b):
    return a/b if b else None


def metrics(rows,arm):
    known = [r for r in rows if r[arm] is not None]
    active = [r for r in rows if r[arm+"Active"]]
    trades = [r for r in active if r[arm] is not None]
    values = [r[arm] for r in trades]
    paths = [r["down"] for r in trades if r["down"] is not None]
    abstain = sum(r[arm+"Active"]==0 for r in rows)
    total = sum(values)
    n = len(known)
    stats = v.fs.economic(values)
    if n and not values:
        stats.update(sumBp=0.,ddBp=0.)
    return dict(arm=arm,opened=len(rows),known=n,coverage=ratio(n,len(rows)),
                unavailable=len(rows)-abstain-len(active),abstain=abstain,signals=len(active),
                resolved=len(values),resolution=ratio(len(values),len(active)),
                frequency=ratio(len(active),len(active)+abstain),wins=sum(x>0 for x in values),
                losses=sum(x<0 for x in values),gross=v.avg([r["y"] for r in trades]),
                cost=v.avg([r["cost"] for r in trades]),paths=len(paths),mae=v.avg(paths),
                worstMAE=max(paths,default=None),session=ratio(total,n),
                session1=ratio(total-len(values),n),session2=ratio(total-2*len(values),n),**stats)


def paired(rows):
    joint = [r for r in rows if r["control"] is not None and r["path"] is not None]
    added = [r for r in joint if r["pathActive"] and not r["controlActive"]]
    removed = [r for r in joint if r["controlActive"] and not r["pathActive"]]
    delta = sum(r["path"]-r["control"] for r in joint)
    gain = sum(r["path"] for r in added)
    forgone = sum(r["control"] for r in removed)
    c.check(abs(gain-forgone-delta)<1e-7,"Discordance")
    switch = len(added)-len(removed)
    n = len(joint)
    return dict(paired=n,added=len(added),removed=len(removed),
                addedBp=gain if n else None,forgoneBp=forgone if n else None,
                deltaBp=delta if n else None,increment=ratio(delta,n),
                increment1=ratio(delta-switch,n),increment2=ratio(delta-2*switch,n))


def market(rows):
    sums = defaultdict(float)
    for year in sorted(set(r["cycle"] for r in rows)):
        group = [r for r in rows if r["cycle"]==year and r["pathActive"] is not None
                 and r["y"] is not None]
        n = len(group)
        c.check(n>0,"Empty reference")
        q,p = [sum(r[k+"Active"] for r in group)/n for k in ("control","path")]
        for r in group:
            a,b = r["controlActive"],r["pathActive"]
            y,k = r["y"],r["cost"]
            buy = y-k
            sums["n"] += 1
            sums["always"] += buy
            sums["path"] += b*buy
            sums["vsAlwaysBuy"] += (b-1)*buy
            sums["saved"] += (1-b)*k
            sums["omittedGross"] += (1-b)*y
            sums["equivalent"] += p*buy
            sums["selection"] += (b-p)*buy
            sums["grossSelection"] += (b-p)*y
            sums["costSelection"] += (p-b)*k
            sums["controlSelection"] += (a-q)*buy
            sums["frequencyDelta"] += (p-q)*buy
            sums["delta"] += (b-a)*buy
    n = int(sums.pop("n"))
    c.check(abs(sums["selection"]-sums["controlSelection"]+sums["frequencyDelta"]
                -sums["delta"])<1e-7, "Frequency bridge")
    return dict(common=n,**{k:x/n for k,x in sums.items()})


def robustness(rows):
    for term in ("path","increment"):
        stream = [(r["day"],r["cycle"],r["path"] if term=="path" else r["path"]-r["control"])
                  for r in rows if r["path"] is not None and (term=="path" or r["control"] is not None)]
        positive = sorted((z for _,_,z in stream if z>0),reverse=True)
        months,cycles = defaultdict(float),defaultdict(float)
        for day,year,value in stream:
            months[day[:7]] += value
            cycles[str(year)] += value
        total = sum(months.values())
        best = max(months,key=months.get)
        drops = [("bestDay",max(z for _,_,z in stream)),("fivePositive",sum(positive[:5])),
                 ("bestMonth",months[best]),*cycles.items()]
        for key,value in drops:
            yield dict(metric=term,omit=key,remaining=total-value,bestMonth=best,
                       top5Share=ratio(sum(positive[:5]),sum(positive)))


def reports(rows,guard):
    data = annual.dataset(rows)
    z = np.array([r["tilt"] for r in rows],dtype=float)
    c.check(np.array_equal(np.isfinite(z),np.isfinite(data.x[:,5])), "Changed mask")
    data.design = np.column_stack((data.x[:,3:],z))
    result = defaultdict(list)
    for sample,years in WINDOWS.items():
        models = []
        point = evaluate(data,years,np.ones((1,len(rows))),models)[0]
        test = [r for r in rows if r["cycle"] in years]
        verify(sample,test)
        for model in models:
            year = model["cycle"]
            train = [r for r in rows if r["minutes"] and r["cycle"]<year]
            fold = [r for r in test if r["cycle"]==year]
            blocks = sum(any(r["pathActive"] and r["path"] is not None for r in fold[i:i+5])
                         for i in range(0,len(fold)-4,5))
            result["models"].append(dict(sample=sample,opened=len(train),blocks=blocks,**model))
        for label,part in groups(test,years):
            header = dict(sample=sample,period=label)
            stats = [metrics(part,k) for k in ("path","control")]
            result["periods"].extend(dict(**header,**s) for s in stats)
            pair = paired(part)
            result["paired"].append(dict(**header,**pair))
            if label=="All" or label.startswith("C"):
                cash = market(part)
                result["references"].append(dict(**header,**cash))
            if label=="All":
                expected = [pair["increment"],stats[0]["session"],stats[0]["session2"],
                            cash["vsAlwaysBuy"],cash["selection"],pair["increment1"],pair["increment2"]]
                c.check(np.allclose(point,expected,rtol=0,atol=1e-8),"Totals")
        result["sensitivity"].extend(dict(sample=sample,**r) for r in robustness(test))
        result["uncertainty"].extend(dict(sample=sample,**r) for r in intervals(data,years,point,guard))
    return {name+".tsv":encode(group) for name,group in result.items()},encode(rows)


def freeze():
    paths = [Path(__file__),Path(__file__).parents[2]/"tests/tools/test_nasdaq_opening_path.py",
             Path(annual.__file__),Path(ledger.__file__),DOC/"contract.md"]
    hashes = {p.name:prior.lf(p) for p in paths}
    c.check(hashes["contract.md"]==PIN and
            hashes["nasdaq_ridge_annual.py"]=="0f16b88faf94c90bf02a8555e2f7339bee6b7fa20fbe00543deefb48ca44186f"
            and hashes["nasdaq_selection_attribution.py"]==
            "26cf9ed7ff939e6b5d4d39848f70f4b1c77f3277b3eb30fb7bcec832bd43ee6c","Contract drift")
    return dict(pins=hashes,controls={k:s[-1] for k,s in ledger.SAMPLES.items()},inputs=annual.freeze())


def run():
    start = time.monotonic()
    readings = []

    def guard():
        readings.append(monitor.resources()[:3])
        c.check(time.monotonic()-start<1800,"Runtime limit")

    guard()
    annual.isolation()
    sealed = freeze()
    PRIVATE.mkdir()
    c.report(PRIVATE/"freeze.json",sealed)
    for attempt in (1,2):
        guard()
        annual.isolation()
        c.check(freeze()==sealed,"Inputs changed")
        c.write(PRIVATE/f"pass{attempt}.started",datetime.now(timezone.utc).isoformat().encode())
        rows = observations(guard)
        guard()
        print("Verified inventory",attempt,len(rows),flush=True)
        public,raw = reports(rows,guard)
        del rows
        guard()
        c.check(freeze()==sealed and sum(map(len,public.values()))+2*len(raw)<249*2**20,"Release")
        c.write(PRIVATE/f"pass{attempt}.tsv",raw)
        evidence = dict(sealed,private=c.digest(raw),tables={k:c.digest(x) for k,x in public.items()})
        seal = c.report(PRIVATE/f"pass{attempt}.json",evidence)
        if attempt==1:
            first = seal
        else:
            c.check(seal==first and raw==c.read(PRIVATE/"pass1.tsv"),"Reproduction")
        print("Verified pass",attempt,round(time.monotonic()-start,2),flush=True)
    guard()
    annual.isolation()
    for name,buf in public.items():
        c.write(DOC/name,buf)
    c.check(c.report(DOC/"evidence.json",evidence)==first,"Evidence")
    print("Seal",first,"Minimum GiB",[round(x/2**30,3) for x in map(min,zip(*readings))])


if __name__ == "__main__":
    run()
