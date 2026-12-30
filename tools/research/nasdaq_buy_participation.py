"""Attribute only previously recorded Reduced purchases. No quotes or training."""
from collections import defaultdict
from fractions import Fraction
from pathlib import Path
import time

import nasdaq_selection_attribution as prior
from nasdaq_selection_attribution import UNIT, c, encode, monitor, np, units

DOC = prior.audit.DOC / "nasdaq-buy-participation-v1"
CONTRACT = "12207baca32c61451d743a3a2dbd484865ac7eafca6e9f07bce36c8dc8b65181"
READER = "26cf9ed7ff939e6b5d4d39848f70f4b1c77f3277b3eb30fb7bcec832bd43ee6c"


def bp(nano, count=1):
    return float(nano / (UNIT * count)) if count else None


def project(row):
    """Decide from side alone. Missing labels censor purchases only."""
    side = row["ReducedSide"]
    c.check(side in ("ND", "1", "-1", "0"), "Unexpected side")
    if side == "ND":
        return None, None
    if side != "1":
        return 0, 0
    if row["buy"] == "ND":
        return 1, None
    result = units(row["buy"])
    c.check(result == units(row["Reduced"]) == units(row["AlwaysBuy"]), "Recorded BUY")
    return 1, result


def prepare(rows, year):
    common = [r for r in rows if r["ReducedSide"] != "ND" and r["buy"] != "ND"]
    p = Fraction(sum(r["ReducedSide"] == "1" for r in common), len(common))
    days = []
    for r in rows:
        day = r["day"]
        minutes = int(r["minutes"])
        c.check(int(day[:4]) - (day[5:7] < "12") == year, "Cycle")
        a, value = project(r)
        d = dict(day=day, cycle=year, opened=minutes > 0, a=a, value=value,
                 common=a is not None and r["buy"] != "ND", p=p, mae=None)
        days.append(d)
        if a is None:
            continue
        start = int(r["startUtcMs"])
        c.check(minutes in (210, 390) and
                all(int(r[name]) == start + offset * 60000 for name, offset in
                    (("decisionMs", 30), ("entryMs", 31), ("endMs", minutes))), "Clock")
        if not d["common"]:
            continue
        # The control ledger used Y-K. Direct Ask-to-Bid was rounded independently.
        y, k, b, direct = (units(r[key]) for key in ("y", "cost", "AlwaysBuy", "buy"))
        c.check(max(abs(b-direct), abs(b-y+k), abs(direct-y+k)) <= 1, "BUY bridge")
        d.update(y=y, k=k, b=b, controlMinusDirect=b-direct, sale=r["ReducedSide"] == "-1",
                 reference=p*b, selection=value-p*b, grossSelection=(a-p)*y,
                 vsAlwaysBuy=value-b)
        if a and r["down"] != "ND":
            d["mae"] = units(r["down"])
            c.check(d["mae"] >= 0 and r["up"] != "ND", "MAE")
        for name in ("Reduced", "Full", "Frozen", "InterceptOnly"):
            if name in r:
                d[name] = units(r[name])
    return days


def drawdown(values):
    running = high = loss = 0
    for value in values:
        running += value
        high = max(high, running)
        loss = max(loss, high-running)
    return loss


def metrics(days):
    opened = sum(x["opened"] for x in days)
    known = [x for x in days if x["value"] is not None]
    group = [x for x in days if x["common"]]
    signals = sum(x["a"] == 1 for x in days)
    active = [x for x in group if x["a"]]
    trades = [x["value"] for x in active]
    paths = [x["mae"] for x in active if x["mae"] is not None]
    n, t = len(group), len(trades)
    total = sum(trades)
    wins = [v for v in trades if v > 0]
    losses = [v for v in trades if v < 0]
    gross = sum(x["y"] for x in active)
    cost = sum(x["k"] for x in active)
    residue = total-gross+cost
    c.check(abs(residue) <= t and sum(x["value"] for x in known) == total, "Balance")
    abstentions = sum(x["a"] == 0 for x in days)
    c.check(len(known) == abstentions+t and opened >= signals+abstentions, "Missingness")
    out = dict(opened=opened, missingDecision=opened-signals-abstentions,
               censored=signals-t, abstentions=abstentions, known=len(known), common=n,
               coverage=len(known)/opened if opened else None,
               resolution=t/signals if signals else None, resolved=t,
               frequency=t/n if n else None, wins=len(wins), losses=len(losses),
               flat=t-len(wins)-len(losses), hit=len(wins)/t if t else None,
               pf=-sum(wins)/sum(losses) if losses else None,
               gross=bp(gross) if known else None, cost=bp(cost) if known else None,
               residualNano=residue if known else None, total=bp(total) if known else None,
               trade=bp(total,t), session=bp(total,len(known)), paired=bp(total,n),
               dd=bp(drawdown(trades)) if known else None, paths=len(paths),
               mae=bp(sum(paths),len(paths)), worstMAE=bp(max(paths)) if paths else None)
    for extra in (1, 2):
        stressed = total-extra*UNIT*t
        out.update({f"stress{extra}": bp(stressed) if known else None,
                    f"session{extra}": bp(stressed,len(known)), f"trade{extra}": bp(stressed,t)})
    return out


def attribution(group):
    n = len(group)
    def amount(x):
        return bp(x) if n else None
    def omitted(sale):
        return sum(x["b"] for x in group if not x["a"] and x["sale"] == sale)
    gross = sum(x["y"] for x in group)
    kept = sum(x["a"]*x["y"] for x in group)
    saved = sum((1-x["a"])*x["k"] for x in group)
    missed = gross-kept
    gap = sum(x["vsAlwaysBuy"] for x in group)
    gross_select = sum(x["grossSelection"] for x in group)
    cost_select = sum((x["p"]-x["a"])*x["k"] for x in group)
    selection = sum(x["selection"] for x in group)
    c.check(gap == -omitted(True)-omitted(False) and
            abs(gap+missed-saved) <= n and abs(selection-gross_select-cost_select) <= n,
            "Opportunity cost bridge")
    return dict(common=n, controlMinusDirectNano=sum(x["controlMinusDirect"] for x in group) if n else None,
                alwaysGross=amount(gross), keptGross=amount(kept),
                grossFraction=kept/gross if gross > 0 else None,
                missedGross=amount(missed), savedCost=amount(saved),
                omittedSellDates=amount(omitted(True)), omittedIdleDates=amount(omitted(False)),
                opportunityCost=amount(-gap), vsAlwaysBuy=amount(gap),
                gapResidualNano=gap+missed-saved if n else None,
                equivalent=amount(sum(x["reference"] for x in group)),
                grossSelection=amount(gross_select), costSelection=amount(cost_select),
                selection=amount(selection), perSession=bp(selection,n))


def concentration(rows, term):
    values = [d[term] for d in rows]
    total = sum(values)
    positives = sorted((v for v in values if v > 0), reverse=True)
    months, cycles = defaultdict(int), defaultdict(int)
    for d in rows:
        months[d["day"][:7]] += d[term]
        cycles[d["cycle"]] += d[term]
    best = max(months, key=months.get)
    result = dict(term=term, total=bp(total), top5Share=sum(positives[:5])/sum(positives)
                  if positives else None, withoutBest=bp(total-max(values)),
                  withoutFive=bp(total-sum(positives[:5])), bestMonth=best,
                  withoutMonth=bp(total-months[best]))
    return result, [dict(term=term, removed=k, remaining=bp(total-v)) for k,v in cycles.items()]


def matrix(days, controls):
    data = np.zeros((len(days), 8+len(controls)))
    for i,x in enumerate(days):
        if x["common"]:
            data[i] = [1, x["a"], *(bp(x[k]) for k in ("value", "b", "y", "k")),
                       bp(x["a"]*x["y"]), bp(x["a"]*x["k"]),
                       *(bp(x[k]) for k in controls)]
    return data


def statistics(sums, controls):
    n, a, value, always, y, k, gross, cost = sums[:, :8].T
    p = np.divide(a, n, out=np.zeros_like(a), where=n>0)
    stats = dict(session=value, selection=value-p*always, grossSelection=gross-p*y,
                 costSelection=p*k-cost, vsAlwaysBuy=value-always, saved=k-cost,
                 opportunity=always-value, stress1=value-a, stress2=value-2*a)
    for i,arm in enumerate(controls):
        stats["vs"+arm] = value-sums[:,8+i]
    return stats


def bootstrap(matrices, controls, block, guard, reps=4999):
    rng = np.random.Generator(np.random.PCG64(20261203))
    samples = defaultdict(list)
    for first in range(0,reps,64):
        guard()
        count = min(64,reps-first)
        joint = defaultdict(float)
        denominator = np.zeros(count)
        for m in matrices:
            length = len(m)
            starts = rng.integers(length-block+1,size=(count,(length+block-1)//block))
            idx = (starts[:,:,None]+np.arange(block)).reshape(count,-1)[:,:length]
            sums = m[idx].sum(axis=1)
            denominator += sums[:,0]
            for key,v in statistics(sums,controls).items():
                joint[key] += v
        c.check(np.all(denominator>0), "Empty draw")
        for key,v in joint.items():
            samples[key].append(v/denominator)
    return {key:np.concatenate(parts) for key,parts in samples.items()}


def uncertainty(matrices, controls, common, guard):
    centers = defaultdict(float)
    for mat in matrices:
        for key,v in statistics(mat.sum(axis=0,keepdims=True),controls).items():
            centers[key] += float(v[0])/len(common)
    for key in ("selection", "grossSelection", "vsAlwaysBuy"):
        c.check(abs(bp(sum(d[key] for d in common),len(common))-centers[key]) < 1e-8,
                "Point vs resampling formula")
    for block in (5,10):
        for term,values in bootstrap(matrices,controls,block,guard).items():
            point = centers[term]
            lo,hi = 2*point-np.percentile(values,[95,5])
            se = float(np.std(values,ddof=1))
            yield dict(term=term,block=block,estimate=point,se=se,lower95=float(lo),
                       upper95=float(hi),mde80=2.486475*se)


def groups(days):
    yield "All",days
    for key in (lambda x: "C"+str(x["cycle"]), lambda x: x["day"][:4], lambda x: x["day"][:7]):
        parts = defaultdict(list)
        for d in days:
            parts[key(d)].append(d)
        yield from parts.items()


def reports(guard):
    tables = defaultdict(list)
    for sample in prior.SAMPLES:
        arms, published, cycles = prior.load(sample)
        controls = [k for k in arms if k not in ("AlwaysBuy","Mix")]
        days, matrices = [], []
        for year,raw in cycles.items():
            guard()
            old,_ = prior.data_cycle(raw,arms)
            period = str(year) if sample=="Original" else f"C{year}"
            for arm in arms:
                prior.bridge(sample,period,arm,prior.allocate(*old[arm]),published[period,arm])
            chunk = prepare(raw,year)
            matrices.append(matrix(chunk,controls))
            days.extend(chunk)
        common = [d for d in days if d["common"]]
        for label,part in groups(days):
            header = dict(sample=sample,period=label)
            paired = [d for d in part if d["common"]]
            tables["periods"].append(dict(**header,**metrics(part)))
            tables["attribution"].append(dict(**header,**attribution(paired)))
        # InterceptOnly is checked as cash in the prior reader.
        for arm in ["Cash","b","reference",*controls]:
            ref = [0 if arm=="Cash" else d[arm] for d in common]
            delta = [d["value"]-v for d,v in zip(common,ref,strict=True)]
            tables["controls"].append(dict(sample=sample,control={"b":"AlwaysBuy",
                "reference":"EqualFrequency"}.get(arm,arm),common=len(common),
                controlTotal=bp(sum(ref)),controlSession=bp(sum(ref),len(common)),
                difference=bp(sum(delta)),increment=bp(sum(delta),len(common))))
        for term in ("value","selection","grossSelection","vsAlwaysBuy"):
            result,omissions = concentration(common,term)
            tables["concentration"].append(dict(sample=sample,**result))
            tables["omit"].extend(dict(sample=sample,**r) for r in omissions)
        tables["uncertainty"].extend(dict(sample=sample,**r) for r in
                                      uncertainty(matrices,controls,common,guard))
    return {name+".tsv":encode(rows) for name,rows in tables.items()}


def run():
    started = time.monotonic()
    readings = []

    def guard():
        readings.append(monitor.resources()[:3])
        c.check(time.monotonic()-started < 1800, "Time limit")

    def freeze():
        paths = [Path(__file__), Path(__file__).parents[2]/"tests/tools/test_nasdaq_buy_participation.py",
                 DOC/"contract.md", Path(prior.__file__), Path(c.__file__), Path(monitor.__file__)]
        pins = {p.name:c.digest(prior.lf(p)) for p in paths}
        c.check(pins["contract.md"]==CONTRACT and pins["nasdaq_selection_attribution.py"]==READER
                and np.__version__=="2.5.5", "Frozen inputs")
        return dict(pins=pins,evidence={k:v[-1] for k,v in prior.SAMPLES.items()},numpy=np.__version__)

    guard()
    plan = freeze()
    results = reports(guard)
    c.check(plan==freeze() and reports(guard)==results and plan==freeze(), "Reproduction")
    guard()
    for name,raw in results.items():
        c.write(DOC/name,raw)
    print(c.report(DOC/"evidence.json",dict(plan,tables={k:c.digest(v) for k,v in results.items()})))
    print("Minimum GiB",[round(v/2**30,3) for v in map(min,zip(*readings))],
          "seconds",round(time.monotonic()-started,2))


if __name__ == "__main__":
    run()
