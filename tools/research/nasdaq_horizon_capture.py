"""Fixed decisions, one precommitted late exit. Private Development archives only."""
from collections import defaultdict
import csv
from datetime import datetime, timezone
import io
import math
from pathlib import Path
import time

import nasdaq_sequential_opportunity as seq
from nasdaq_sequential_opportunity import annual, c, encode, MIN, monitor, np, opening, prior, v

DOC = seq.DOC.parent / "nasdaq-horizon-capture-v1"
PRIVATE = annual.HOME / "MoneyWay-Horizon-c7bc0472"
PIN = "e64783d258e93fe64b4266612f1c34cb5cc724fac1a94f1734117b5032ea8328"
SOURCE = "a90105240aeeaac1d120c7cf96001f7a8f13df208a1fc3f055ed17a3d19066d7"
ARMS = ("reduced", "original", "block", "initial", "always", "cash")
FIELDS = ("y", "cost", "buy", "up", "down")
ratio = opening.ratio


def freeze():
    proof = annual.pinned(seq.DOC/"evidence.json", SOURCE)
    pins = seq.freeze()
    c.check(all(proof[k] == val for k, val in pins.items()), "Sequential sources")
    for i in (1, 2):
        annual.pinned(seq.PRIVATE/f"pass{i}.json", SOURCE)
        c.check(c.digest(c.read(seq.PRIVATE/f"pass{i}.tsv")) == proof["private"], "Ledger")
    files = (Path(__file__), DOC/"contract.md", annual.ROOT/"tests/tools/test_nasdaq_horizon_capture.py")
    src = {p.name: prior.lf(p) for p in files}
    c.check(src["contract.md"] == PIN, "Contract")
    return dict(sourceLF=src, source=SOURCE, decisions=proof["private"], trial=pins["prior"]["trial"],
                status="CoverageBlocked")


def parse(raw):
    for row in csv.DictReader(io.StringIO(raw.decode()), delimiter="\t"):
        yield {k: x if k in ("day", "archive") else None if x == "ND" else
               float(x) if "." in x else int(x) for k, x in row.items()}


def ledger(seal):
    raw = c.read(seq.PRIVATE/"pass1.tsv")
    c.check(c.digest(raw) == seal["decisions"], "Decision drift")
    daily, slots = raw.split(b"\n\n")
    days = {r["day"]: dict(r, slots=[]) for r in parse(daily)}
    for z in parse(slots):
        days[z["day"]]["slots"].append(z)
    c.check(len(days) == 3391 and sum(len(r["slots"]) for r in days.values()) == 33586, "Shape")
    return days


def validate_clock(r, arm):
    # Read the sealed action. Audit its identity against the stored scores without refitting.
    idx = r[arm+"Index"]
    c.check(r["controlIndex"] in (seq.CASH, seq.EARLY), "Initial eligibility")
    if r["controlIndex"] == seq.EARLY:
        c.check(idx == seq.EARLY, "Early replacement")
        return
    for j, z in enumerate(r["slots"], 1):
        if not z["prefix"]:
            c.check(idx == seq.MISSING, "Skipped unknown prefix")
            return
        if z[arm] > z["expected"]+2.:
            c.check(j == idx, "Not first acceptance")
            return
    c.check(idx == seq.CASH, "Unjustified participation")


def block_path(bars, t):
    """t is the decision boundary, not the fill. Read nothing from t+30 onwards."""
    c.check(60 <= t <= len(bars)-30 and t % 30 == 0, "Clock outside session")
    part = bars[t-30:t+30]
    result = v.outcomes(part)
    result["positiveMark"] = None
    if result["up"] is not None:
        # An interim mark before the prescribed exit is diagnostic only.
        result["positiveMark"] = int(any(b[3] > part[31][4] for b in part[31:-1]))
    return result


def position(index, obs=None, minutes=None):
    known = index not in (None, seq.MISSING)
    active = int(index >= 0) if known else None
    result = dict.fromkeys(FIELDS)
    if active:
        result.update({k: obs[k] for k in FIELDS})
        if result["buy"] is not None:
            c.check(abs(result["y"]-result["cost"]-result["buy"]) < 3e-9, "Crossing")
    elif known:
        result.update(y=0., cost=0., buy=0.)
    return dict(index=index, active=active, minutes=minutes if active else None,
                entry=obs["entryOK"] if active else None, **result)


def session(r, data):
    day, start, n = r["day"], r["startUtcMs"], r["minutes"]
    row = dict(day=day, cycle=r["cycle"], minutes=n, risk=[], clocks=[])
    row["cash"] = position(seq.CASH if n else None)
    if r["controlIndex"] is None:
        c.check(r["updatedIndex"] is None and r["delayedIndex"] is None, "Missing context")
        row.update({k: position(None) for k in ARMS[:-1]})
        return row
    c.check(n in (210,390) and r["entryMs"] == start+31*MIN and r["endMs"] == start+n*MIN
            and len(r["slots"]) == n//30-2, "Bounds")
    for arm in ("updated", "delayed"):
        validate_clock(r, arm)
    row["always"] = position(0, r, n-31)
    row["reduced"] = position(r["controlIndex"], r, n-31)
    index = r["updatedIndex"]
    if r["controlIndex"] == seq.EARLY:
        for arm in ("original", "block", "initial"):
            row[arm] = row["reduced"]
    else:
        bars = [None if j in v.fs.CASH_HALTS.get(day, ()) else data.get(start+j*MIN)
                for j in range(n)]
        for j, z in enumerate(r["slots"], 1):
            if not z["prefix"]:
                break
            t = 30*(j+1)
            c.check(z["decisionMs"] == start+t*MIN and z["entryMs"] == start+(t+1)*MIN
                    and z["remaining"] == n-t and all(bars[:t]), "Unavailable prefix")
            path = block_path(bars, t)
            c.check(z["entryOK"] == path["entryOK"], "Entry mismatch")
            if t+30 == n:
                for k in FIELDS:
                    x = path[k]
                    c.check((None if x is None else round(x,9)) == z[k], "Closing identity")
            eligible = index < 0 or j <= index
            clock = dict(day=day, slot=j, entryMs=z["entryMs"], exitMs=start+(t+30)*MIN,
                         eligible=int(eligible), selected=int(j == index),
                         edge=z["updated"]-z["expected"], terminal=z["buy"],
                         **{k:path[k] for k in (*FIELDS, "positiveMark", "entryOK")})
            row["clocks"].append(clock)
            if eligible and path["buy"] is not None:
                row["risk"].append(clock)
        for arm, idx in (("original", index), ("block", index), ("initial", r["delayedIndex"])):
            if idx <= 0:
                row[arm] = position(idx)
            elif arm == "original":
                z = r["slots"][idx-1]
                row[arm] = position(idx, z, z["remaining"]-1)
            else:
                row[arm] = position(idx, row["clocks"][idx-1], 29)
    for k, old in (("reduced","control"), ("original","updated"), ("initial","delayed")):
        c.check(row[k]["active"] == r[old+"Active"], "Changed decision")
        if k != "initial":
            c.check(row[k]["buy"] == r[old], "Changed control result")
    return row


def inventory(seal, guard):
    source = ledger(seal)
    result = []

    def collect(calendar, data, archive, deps=None):
        for day, start, n in calendar:
            r = source.pop(day)
            c.check((r["archive"], r["startUtcMs"], r["minutes"]) == (archive, start, n), "Calendar")
            if r["cycle"] < 2016:
                continue
            if deps is not None and r["controlIndex"] is not None:
                c.check(deps[day]["state"] == "Candidate", "Perimeter")
            result.append(session(r, data))
        guard()

    calendars = [list(prior.calendar(b)) for b in (True, False)]
    prior.validate_calendar(calendars)
    for name, early, days in zip(prior.ARCHIVES, (True,False), calendars, strict=True):
        def required(calendar):
            return v.pressure.required(d for d in calendar if source[d[0]]["controlIndex"] == seq.CASH)
        collect(days, prior.quotes(early, days, guard, select=required), name)
    recent, deps = {}, {}
    for item in annual.RECENT:
        part, info, _ = annual.transfer(item, guard)
        c.check(not (recent.keys() & part.keys() or deps.keys() & info.keys()), "Overlap")
        recent.update(part)
        deps.update(info)
        guard()
    c.check(len(recent) == 412214 and len(deps) == 1118, "Scope")
    collect(annual.calendar(deps), recent, "Transfer", deps)
    c.check(not source, "Missing dates")
    return result


def metrics(rows, arm):
    all_days = [r[arm] for r in rows]
    known = [p for p in all_days if p["buy"] is not None]
    signals = [p for p in all_days if p["active"]]
    trades = [p for p in known if p["active"]]
    values = [p["buy"] for p in trades]
    paths = [p for p in trades if p["up"] is not None]
    abstain = sum(p["active"] == 0 for p in all_days)
    lost = sum(not p["entry"] for p in signals)
    m, n = len(trades), len(known)
    stats = v.fs.economic(values)
    if n and not m:
        stats.update(sumBp=0., ddBp=0.)
    wins, losses = [x for x in values if x>0], [x for x in values if x<0]
    return dict(arm=arm, opened=len(rows), known=n, coverage=ratio(n,len(rows)),
                unknown=len(rows)-abstain-len(signals), abstain=abstain, signals=len(signals),
                missingEntry=lost, censored=len(signals)-m-lost, resolved=m,
                resolution=ratio(m,len(signals)), frequency=ratio(len(signals),abstain+len(signals)),
                wins=len(wins), losses=len(losses), avgWin=v.avg(wins), avgLoss=v.avg(losses),
                gross=sum(p["y"] for p in trades) if n else None,
                cost=sum(p["cost"] for p in trades) if n else None, **stats,
                session=ratio(sum(values),n), session1=ratio(sum(values)-m,n),
                session2=ratio(sum(values)-2*m,n), paths=len(paths),
                mfe=v.avg([p["up"] for p in paths]), mae=v.avg([p["down"] for p in paths]),
                worstMAE=max((p["down"] for p in paths), default=None),
                plannedMin=sum(p["minutes"] for p in signals),
                resolvedMin=sum(p["minutes"] for p in trades),
                worst5=v.avg(sorted(p["buy"] for p in known)[:math.ceil(.05*n)]))


def paired(rows, ref):
    pairs = [(r["block"], r[ref]) for r in rows
             if r["block"]["buy"] is not None and r[ref]["buy"] is not None]
    n = len(pairs)
    delta = sum(a["buy"]-b["buy"] for a,b in pairs)
    count = sum(a["active"]-b["active"] for a,b in pairs)
    return dict(ref=ref, common=n, block=ratio(sum(a["buy"] for a,b in pairs), n),
                reference=ratio(sum(b["buy"] for a,b in pairs), n),
                total=delta if n else None, increment=ratio(delta,n),
                increment1=ratio(delta-count,n), increment2=ratio(delta-2*count,n),
                changedMinutes=sum((a["minutes"] or 0)-(b["minutes"] or 0) for a,b in pairs))


def capture(rows):
    buys = [r for r in rows if r["block"]["active"]]
    known = [r for r in buys if r["block"]["buy"] is not None]
    joint = [(r["block"], r["original"]) for r in known if r["original"]["buy"] is not None]
    marks = [z for r in buys for z in r["clocks"] if z["selected"] and z["positiveMark"] is not None]
    return dict(signals=len(buys), paired=len(joint), blockOnly=len(known)-len(joint),
                closeOnly=sum(r["original"]["buy"] is not None for r in buys)-len(joint),
                markedPaths=len(marks), interimPositive=sum(z["positiveMark"] for z in marks),
                interimLost=sum(z["positiveMark"] and z["buy"] <= 0 for z in marks),
                positiveBoth=sum(a["buy"]>0 and b["buy"]>0 for a,b in joint),
                lostByClose=sum(a["buy"]>0 and b["buy"]<=0 for a,b in joint),
                recovered=sum(a["buy"]<=0 and b["buy"]>0 for a,b in joint),
                neither=sum(a["buy"]<=0 and b["buy"]<=0 for a,b in joint),
                meanBlock=v.avg([a["buy"] for a,b in joint]), meanClose=v.avg([b["buy"] for a,b in joint]),
                grossDelta=sum(a["y"]-b["y"] for a,b in joint) if joint else None,
                costDelta=sum(a["cost"]-b["cost"] for a,b in joint) if joint else None,
                savedMinutes=sum(b["minutes"]-a["minutes"] for a,b in joint))


def association(rows, scope):
    points = []
    for r in rows:
        clocks = [z for z in r["clocks"] if scope == "potential" or z[scope]]
        both = [z for z in clocks if z["terminal"] is not None and z["buy"] is not None]
        points.extend((z["edge"], z["terminal"], z["buy"], 1/len(both)) for z in both)
    stats = dict(scope=scope, clocks=len(points), days=0, predictedClose=None, observedClose=None,
                 closeBias=None, closeCorr=None, observedBlock=None, blockCorr=None)
    if points:
        x, y, b, w = np.array(points).T
        stats["days"] = round(sum(w))
        w /= w.sum()

        def corr(z):
            u, a = x-w@x, z-w@z
            return ratio(w@(u*a), np.sqrt((w@u**2)*(w@a**2)))

        stats.update(predictedClose=w@x, observedClose=w@y, closeBias=w@(x-y),
                     closeCorr=corr(y), observedBlock=w@b, blockCorr=corr(b))
    return stats


def groups(rows):
    risk = defaultdict(list)
    for i, r in enumerate(rows):
        for z in r["risk"]:
            risk[r["cycle"], r["minutes"], z["slot"]].append((i, z))
    for part in risk.values():
        if any(z["selected"] for _, z in part):
            yield (np.array([i for i,_ in part]),
                   np.array([[z[k] for k in ("selected","buy","y","cost")] for _,z in part]).T)


def weighted_bridge(strata, weights):
    totals = np.zeros((len(weights), 5))
    for ids, (take, b, y, k) in strata:
        w = weights[:, ids]
        count, n = w@take, w.sum(1)
        f = np.divide(count, n, out=np.zeros_like(n), where=n>0)
        totals[:,0] += count
        totals[:,1] += f*(w@b)
        totals[:,2] += w@(take*y)-f*(w@y)
        totals[:,3] += f*(w@k)-w@(take*k)
        totals[:,4] += w@(take*b)
    c.check(np.allclose(totals[:,1:4].sum(1), totals[:,4], rtol=0, atol=1e-6), "Bridge")
    return totals.T


def equivalent(rows):
    strata = list(groups(rows))
    count, ref, gross, cost, actual = weighted_bridge(strata, np.ones((1,len(rows))))[:,0]
    extra = paired(rows,"reduced")
    c.check(abs(actual-(extra["total"] or 0))<1e-7, "Additional purchase totals")
    return dict(strata=len(strata), trades=int(count), equivalent=ref, selected=actual,
                grossSelection=gross, costSelection=cost, selection=actual-ref,
                perTrade=ratio(actual-ref,count), perSession=ratio(actual-ref,extra["common"]))


def periods(rows, years):
    yield from opening.groups(rows, years)
    halves = defaultdict(list)
    for r in rows:
        if r["minutes"]:
            halves[r["day"][:4]+("-H1" if r["day"][5:7] <= "06" else "-H2")].append(r)
    yield from halves.items()


def intervals(rows, guard, reps=4999):
    strata = list(groups(rows))
    block, base, close, initial = [np.array([r[k]["buy"] for r in rows],float)
                                   for k in ("block","reduced","original","initial")]
    added = np.array([r["block"]["active"] and not r["reduced"]["active"] for r in rows],float)
    active = np.array([r["block"]["active"] for r in rows],float)
    delta = block-base
    data = dict(increment=delta, stress2=delta-2*added, duration=block-close, information=block-initial,
                session=block, session2=block-2*active, lateTrade=np.where(added==1,delta,np.nan),
                selection=delta)
    x = np.column_stack(list(data.values()))
    mask = np.isfinite(x).astype(float)
    values = np.nan_to_num(x)

    def estimate(w):
        _, ref, _, _, actual = weighted_bridge(strata, w)
        numer, denom = w@values, w@mask
        c.check(np.allclose(numer[:,0],actual,atol=1e-6,rtol=0), "Paired totals")
        numer[:,-1] -= ref
        return np.divide(numer,denom,out=np.full_like(numer,np.nan),where=denom>0)

    point = estimate(np.ones((1,len(rows))))[0]
    cycles = sorted({r["cycle"] for r in rows})
    folds = [np.array([i for i,r in enumerate(rows) if r["cycle"]==y]) for y in cycles]
    for length in (5,10):
        rng = np.random.default_rng(20261203)
        draws = []
        for first in range(0,reps,64):
            guard()
            n = min(64,reps-first)
            weights = np.zeros((n,len(rows)))
            for fold in folds:
                size = len(fold)
                starts = rng.integers(size-length+1, size=(n,(size+length-1)//length))
                ids = (starts[:,:,None]+np.arange(length)).reshape(n,-1)[:,:size]
                np.add.at(weights,(np.arange(n)[:,None],fold[ids]),1)
            draws.append(estimate(weights))
        for name, theta, dist in zip(data, point, np.vstack(draws).T, strict=True):
            valid = dist[np.isfinite(dist)]
            lo = hi = se = mde = None
            if len(valid)>1 and np.isfinite(theta):
                lo, hi = 2*theta-np.percentile(valid,[95,5])
                se = float(np.std(valid,ddof=1))
                mde = 2.486475*se
            yield dict(length=length,metric=name,estimate=theta,undefined=reps-len(valid),
                       lower95=lo,upper95=hi,se=se,mde80=mde)


def summarize(out, sample, rows, years, guard, reps=4999):
    for period, part in periods(rows,years):
        key = dict(sample=sample,period=period)
        waits = [r for r in part if r["reduced"]["active"] == 0]
        for arm in ARMS:
            out["periods"].append(dict(**key, **metrics(part,arm)))
            if arm in ("block","original","initial"):
                out["late"].append(dict(**key, **metrics(waits,arm)))
            if arm != "block":
                out["paired"].append(dict(**key, **paired(part,arm)))
        if period == "All" or period.startswith("C") or period.endswith("Half"):
            out["capture"].append(dict(**key, **capture(waits)))
            if not period.endswith("Half"):
                out["equivalent"].append(dict(**key, **equivalent(part)))
            for scope in ("potential","eligible","selected"):
                out["association"].append(dict(**key, **association(waits,scope)))
    comp = [dict(day=r["day"],cycle=r["cycle"],path=r["block"]["buy"],control=r["reduced"]["buy"])
            for r in rows]
    for row in opening.robustness(comp):
        out["concentration"].append(dict(sample=sample, **row))
    for year in years:
        fold = [r for r in rows if r["cycle"] == year]
        def late(r):
            return r["reduced"]["active"] == 0 and r["block"]["active"] and r["block"]["buy"] is not None
        count = sum(any(late(r) for r in fold[i:i+5]) for i in range(0,len(fold)-4,5))
        out["support"].append(dict(sample=sample, cycle=year, nominal=len(fold), informative5=count))
    for row in intervals(rows,guard,reps):
        out["uncertainty"].append(dict(sample=sample, **row))


def reports(rows, guard):
    out = defaultdict(list)
    for name, years in opening.WINDOWS.items():
        test = [r for r in rows if r["cycle"] in years]
        m = metrics(test,"reduced")
        c.check(m["resolved"] == m["signals"] == {"Original":113,"Recent":337}[name], "Early buys")
        c.check(metrics(test,"original")["signals"] == {"Original":212,"Recent":426}[name], "Sequential")
        summarize(out,name,test,years,guard)
    daily = [dict(day=r["day"],cycle=r["cycle"],minutes=r["minutes"],arm=k,**{
        "duration" if field=="minutes" else field: value for field,value in r[k].items()})
        for r in rows for k in ARMS]
    raw = encode(daily)+b"\n"+encode([z for r in rows for z in r["clocks"]])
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
