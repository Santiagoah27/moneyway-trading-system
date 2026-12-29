"""Offline retrospective transfer. One fixed reference and five expanding annual fits."""
import csv
import io
import json
import math
import os
import time
from collections import defaultdict
from datetime import date, datetime, timedelta, timezone
from pathlib import Path
from statistics import median

import nasdaq_conditional_expectation as v
from nasdaq_conditional_expectation import c, np, prior, encode, monitor, MIN, avg

ROOT = Path(__file__).resolve().parents[2]
DOC = v.DOC.parent / "nasdaq-ridge-annual-v2"
PIN = "2456402652df3cc7e451278405dff7112911fb09151f0dce17bcf122d691b8bf"
HOME = Path(os.environ["LOCALAPPDATA"])
PRIVATE = HOME / "MoneyWay-Ridge-Annual-c15ae056"
YEARS = tuple(range(2013, 2026))
TEST = YEARS[8:]
ARMS = ("Full", "Frozen", *v.ARMS[1:])
METRICS = (*v.METRICS, "vsFrozen")
# Only the two recent private transfers are in scope. Never enumerate adjacent folders.
RECENT = (
    ("MoneyWay-Ridge-Extended-68b7711e",
     "47ef9e106c6efebbe89682739276f31135b17d8f20e8381cb2b60742ae7b3189",
     "febb2d9a98367e3ab6a51b83368edf51795bc4a6edf16063d798fe8c5e553903",
     "ledger1.json", "b3c22497ac6fc6de713bcea241b155775f70b53b9764bfbf40ea8d8e028195c4"),
    ("MoneyWay-Ridge-Recent-e5538b40",
     "6d4d747db49f51a0b13fec283bddb912811273c4fdbf38e0583af7f874633359",
     "7b5cd77e9f985292fc04514809b129605c0b2ba62027e42b9e8ed94bd33b9c3f",
     "corrected-ledger.json", "644ef7aabed2c26c77dbe25d8e48e761db02cbd91bc932860ddd365d2cfcd032"))
PREFIX = {"2025-09-"+x for x in ("24", "25", "26", "29", "30")}
CLOSED = {"2021-12-24"} | {"2026-"+x for x in
          "01-01 01-19 02-16 04-03 05-25 06-19 07-03 09-07 11-26".split()}
SHORT = set(("2022-11-25 2023-07-03 2023-11-24 2024-07-03 2024-11-29 2024-12-24 "
             "2025-07-03 2025-11-28 2025-12-24 2026-11-27").split())


def pinned(path, expected):
    raw = c.read(path)
    c.check(c.digest(raw) == expected, path.name)
    return json.loads(raw)


def start(day):
    y = int(day[:4])
    def sunday(m, d):
        x = date(y, m, d)
        return (x + timedelta(days=(6-x.weekday()) % 7)).isoformat()
    hour = 13 if sunday(3, 8) <= day < sunday(11, 1) else 14
    return int(datetime.fromisoformat(f"{day}T{hour}:30+00:00").timestamp()*1000)


def calendar(deps):
    day = date(2021, 12, 1)
    while day < date(2026, 12, 1):
        if day.weekday() < 5:
            d = day.isoformat()
            closed = d in CLOSED or deps.get(d, {}).get("state") == "MarketClosed"
            yield d, start(d), 0 if closed else 210 if d in SHORT else 390
        day += timedelta(days=1)


def transfer(source, guard):
    name, plan_pin, end_pin, ledger, ledger_pin = source
    root = HOME / name
    plan = pinned(root/"plan.json", plan_pin)
    end = pinned(root/"archive/complete.json", end_pin)
    ref = pinned(root/ledger, ledger_pin)
    c.check(end["plan"] == plan_pin and end["pairs"] == len(plan["blocks"])
            and plan["source"] == "USATECH.IDX/USD" and plan["period"] == "M1", "Scope")
    prev, data = plan_pin, {}
    for i, b in enumerate(plan["blocks"], 1):
        if i % 16 == 1:
            guard()
        day, first, count = b["day"], b["first"], b["count"]
        stop = start(day)+(210 if day in SHORT else 390)*MIN
        c.check("2022-01-01" <= day <= "2026-10-30" and day not in PREFIX
                and start(day) <= first < first+count*MIN <= stop, "Unauthorized time")
        folder = root/"archive"/f"{i:02}.sealed"
        seal = c.read(folder/"pair.json")
        pair = json.loads(seal)
        streams = []
        for side in ("BID", "ASK"):
            raw = c.read(folder/(side+".json"))
            receipt = json.loads(raw)
            quotes = c.read(folder/(side+".csv"))
            c.check(receipt["grant"]["previous"] == prev and pair["block"] == i
                    and receipt["side"] == side and receipt["firstOpenUtcMs"] == first
                    and receipt["lastOpenUtcMs"] == first+(count-1)*MIN
                    and c.digest(raw) == pair[side.lower()] and c.digest(quotes) == receipt["sha256"],
                    "Transfer custody")
            prev = c.digest(raw)
            streams.append(quotes.splitlines())
            c.check(len(streams[-1]) == receipt["rows"] == count, "Row count")
        prev = c.digest(seal)
        for j, (bid, ask) in enumerate(zip(*streams, strict=True)):
            ts = first+j*MIN
            c.check(ts not in data, "Duplicate minute")
            data[ts] = prior.quote(bid, ask, ts)
    c.check(prev == end["lastPairSha256"] and len(data) == plan["rowsPerSide"], "Archive")
    return data, plan["dependencies"], {r["day"]:r for r in ref}


def observations(guard):
    rows, history = [], []
    calendars = [list(prior.calendar(early)) for early in (True, False)]
    prior.validate_calendar(calendars)
    for archive, early, days in zip(prior.ARCHIVES, (True, False), calendars, strict=True):
        data = prior.quotes(early, days, guard, select=v.pressure.required)
        rows.extend(v.observe(days, data, archive, history))
        del data
        guard()
    # Sparse context minutes are available only as lags. Missing cash days still
    # advance history, so no compensating with an older observation.
    recent, deps, reference = defaultdict(lambda: None), {}, {}
    for source in RECENT:
        part, info, ref = transfer(source, guard)
        c.check(not (part.keys() & recent.keys() or deps.keys() & info.keys()), "Overlap")
        recent.update(part)
        deps.update(info)
        reference.update(ref)
        del part
    days = list(calendar(deps))
    c.check(len(deps) == len(reference) == 1118 and len(recent) == 412214, "Scope")
    for r in v.observe(days, recent, "Transfer", history):
        d = r["day"]
        if d in ("2022-01-03", "2026-01-02"):
            guard()
        state = deps.get(d, {}).get("state", "Unacquired")
        if not r["minutes"]:
            state = "MarketClosed"
        if state != "Candidate":
            for field in (*v.FEATURES, "spreadT", "entryOK", "exitOK", "exitSpread",
                          "y", "cost", "buy", "sell", "up", "down"):
                r[field] = None
        r["scope"] = state
        rows.append(r)
    return rows, reference


def fixed_reference(data, model, reference):
    ids = np.flatnonzero((data.year >= TEST[0]) & data.available)
    def vector(prefix):
        return np.array([[float(model[prefix+"_"+k]) for k in v.FEATURES]])
    fit = (np.array([float(model["intercept"])]), vector("center"), vector("scale"), vector("beta"))
    p = v.predict(fit, data.x[ids])[0]
    expected = (data.spreadT[ids]+float(model["spreadExit"]))/2
    side = v.threshold(p, expected)
    for i, value, estimate, sign in zip(ids, p, expected, side, strict=True):
        r = data.rows[i]
        r.update(FrozenForecast=value, frozenCost=estimate, FrozenSide=int(sign),
                 Frozen=0. if not sign else sign*r["y"]-r["cost"] if data.valid[i] else None)
    for r in data.rows:
        if r["cycle"] < TEST[0]:
            continue
        old = reference.get(r["day"])
        if old is None or "decision" not in old:
            c.check(r["FrozenSide"] is None, "Additional prediction")
            continue
        c.check(r["FrozenSide"] == {"BUY":1, "SELL":-1, "ABSTAIN":0}[old["decision"]],
                "Frozen decision drift")
        for new, key in [("FrozenForecast", "forecastBp"), ("frozenCost", "costBp"), ("Frozen", "bp")]:
            actual, saved = r[new], old.get(key)
            c.check(actual == saved or actual is not None and saved is not None
                    and abs(actual-saved) < 1e-7, "Frozen "+key)
    data.fixed = np.array([r.get("Frozen") for r in data.rows], dtype=float)
    c.check(len(ids) == sum("decision" in old for old in reference.values()) == 1044, "Frozen perimeter")


def evaluate(data, weights, models=None):
    totals = np.zeros((len(weights), len(METRICS), 2))
    for year in TEST:
        # V1 cycle supplies the four controls and refits their costs and Mix.
        totals[:, :-1] += v.cycle(data, year, weights, models)
        ids = np.flatnonzero((data.year == year) & data.available)
        fixed = data.fixed[ids]
        if data.valid[ids].all():
            c.check(np.isfinite(fixed).all(), "Fixed labels")
            totals[:, -1, 0] -= weights[:, ids] @ fixed
            totals[:, -1, 1] += weights[:, ids].sum(axis=1)
        else:
            # Unresolved outcomes can still be known zero for a true abstention.
            _, _, _, _, cost, preds = v.forecast(data, year, weights)
            s = v.threshold(preds[0], cost)
            full = np.where(s == 0, 0., s*data.y[ids]-data.cost[ids])
            mask = np.isfinite(full-fixed)
            totals[:, -1, 0] += (weights[:, ids]*np.where(mask, -fixed, 0.)).sum(1)
            totals[:, -1, 1] += (weights[:, ids]*mask).sum(1)
    # A result outside the intersection can only be a zero abstention.
    totals[:, -1, 0] += totals[:, 0, 0]
    with np.errstate(invalid="ignore", divide="ignore"):
        return totals[:, :, 0]/totals[:, :, 1]


def bootstrap(data, point, guard, reps):
    for size in (5, 10):
        rng = np.random.Generator(np.random.PCG64(20261203))
        draws = []
        for first in range(0, reps, 64):
            guard()
            n = min(64, reps-first)
            weights = np.zeros((n, len(data.rows)))
            offset = 0
            for length in data.sizes:
                starts = rng.integers(length-size+1, size=(n, (length+size-1)//size))
                ids = (starts[:, :, None]+np.arange(size)).reshape(n, -1)[:, :length]
                np.add.at(weights, (np.arange(n)[:, None], ids+offset), 1)
                offset += length
            draws.append(evaluate(data, weights))
        for name, theta, col in zip(METRICS, point, np.vstack(draws).T, strict=True):
            values = col[np.isfinite(col)]
            se = float(np.std(values, ddof=1)) if len(values)>1 else None
            lo, hi = 2*theta-np.percentile(values, [95, 5]) if len(values) else (None, None)
            yield dict(block=size, metric=name, estimate=theta, undefined=reps-len(values),
                       lower95=lo, upper95=hi, se=se, mde80=2.486475*se if se is not None else None)


def periods(rows):
    yield "All", rows
    yield "2022-25", [r for r in rows if "2022" <= r["day"] < "2026"]
    for year in TEST:
        yield f"C{year}", [r for r in rows if r["cycle"] == year]
    for first in (True, False):
        yield ("H1" if first else "H2"), [r for r in rows if (r["day"] < "2024-06-01") == first]
    for size in (4, 7):
        for name in sorted({r["day"][:size] for r in rows}):
            yield name, [r for r in rows if r["day"].startswith(name)]


def economics(label, part, arm):
    out = v.summary(label, part, arm)
    side = ("Full" if arm == "Mix" else arm)+"Side"
    pnl = [r[arm] for r in part if r[side] and r[arm] is not None]
    pos = sorted((x for x in pnl if x>0), reverse=True)
    known, n = out["known"], len(pnl)
    if known and not n:
        out.update(sumBp=0., ddBp=0.)
    out.update(unknown=len(part)-known, losses=sum(x<0 for x in pnl),
               flat=sum(x==0 for x in pnl), hitPct=v.pct(len(pos), n),
               bestSharePct=v.pct(sum(pos[:1]), sum(pos)),
               top5SharePct=v.pct(sum(pos[:5]), sum(pos)),
               withoutBest=sum(pnl)-pos[0] if pos else None)
    for k in (1, 2):
        out[f"stress{k}Session"] = (sum(pnl)-n*k)/known if known else None
        out[f"stress{k}Trade"] = sum(pnl)/n-k if n else None
        out[f"stress{k}Sum"] = sum(pnl)-n*k if known else None
    return out


def calibration(label, part, arm):
    forecast = arm+"Forecast"
    cost = "expectedCost" if arm=="Full" else "frozenCost"
    known = [r for r in part if r[forecast] is not None and r["y"] is not None]
    pred, actual = ([float(r[k]) for r in known] for k in (forecast, "y"))
    trades = [r for r in known if r[arm+"Side"]]
    edge = [abs(r[forecast])-r[cost] for r in trades]
    realized = [r[arm] for r in trades]
    return dict(period=label, arm=arm, n=len(known), predicted=avg(pred), observed=avg(actual),
                corr=v.corr(pred, actual), mse=avg([(x-y)**2 for x,y in zip(pred,actual)]),
                trades=len(trades), predictedEdge=avg(edge), observedEdge=avg(realized),
                edgeCorr=v.corr(edge, realized))


def dataset(rows):
    data = v.Sample(rows)
    data.sizes = [int(sum(data.year == y)) for y in YEARS]
    c.check(min(data.sizes)>0 and sum(data.sizes)==len(rows), "Cycle sizes")
    return data


def reports(rows, reference, guard):
    for r in rows:
        r.setdefault("scope", "Original")
        r.update(expectedCost=None, frozenCost=None, mixBuy=None)
        for arm in ARMS:
            r[arm] = None
            if arm != "Mix":
                r[arm+"Side"] = None
            if arm in ("Frozen", *v.ARMS[:3]):
                r[arm+"Forecast"] = None
    data = dataset(rows)
    inventory = list(v.inputs(data))
    c.check([r["labels"] for r in inventory] == [228,238,249,249,245,249,245,252], "V1 labels")
    weights = np.ones((1,len(rows)))
    model = list(csv.DictReader(io.StringIO(c.read(v.DOC/"models.tsv").decode()), delimiter="\t"))[-1]
    _, fit, _, spread, _, _ = v.forecast(data, 2020, weights)
    c.check(int(model["n"])==1703 and model["cycle"]=="2020", "A vintage")
    for key, val in [("intercept",fit[0][0]), ("spreadExit",spread[0])]+[
            (prefix+"_"+k,vec[0,j]) for prefix,vec in zip(("center","scale","beta"),fit[1:])
            for j,k in enumerate(v.FEATURES)]:
        c.check(f"{val:.9f}"==model[key], "V1 fit drift "+key)
    fixed_reference(data, model, reference)
    models = []
    point = evaluate(data, weights, models)[0]
    test = [r for r in rows if r["cycle"]>=TEST[0] and r["minutes"]]
    groups = list(periods(test))
    tables = [economics(name,part,arm) for name,part in groups
              for arm in (ARMS if name=="All" or name.startswith("C") else ARMS[:2])]
    full = {r["period"]:r for r in tables if r["arm"]=="Full"}
    frozen = {r["period"]:r for r in tables if r["arm"]=="Frozen"}
    for key, known, n, total in [("2022-25",978,586,-570.9649645815916),("2026",66,38,913.408)]:
        a = frozen[key]
        c.check(a["known"]==known and a["resolved"]==n and abs(a["sumBp"]-total)<0.00051, "Replay")
    a = full["All"]
    expected = [a["session"],a["stress2Session"]]+[
        next(r for r in tables if r["arm"]==arm)["deltaBase"] for arm in (*v.ARMS[1:],"Frozen")]
    c.check(np.allclose(point,expected,rtol=0,atol=1e-8), "Pairing")
    coverage = []
    blocks = 0
    for year in TEST:
        fit_rows = [r for r in rows if r["minutes"] and r["cycle"]<year]
        train = int(sum((data.year<year)&data.valid))
        part = [r for r in rows if r["cycle"]==year]
        n = sum(any(r["FullSide"] and r["Full"] is not None for r in part[i:i+5])
                for i in range(0,len(part)-4,5))
        blocks += n
        g = full[f"C{year}"]
        authorized = sum(r["scope"] in ("Candidate","NotEvaluable") for r in part)
        coverage.append(dict(cycle=year, cutoffExclusive=f"{year}-12-01", train=train,
            trainOpen=len(fit_rows), trainPct=v.pct(train,len(fit_rows)), nominal=len(part),
            opened=g["opened"], authorized=authorized, known=g["known"], coverage=g["coverage"],
            knownAuthorizedPct=v.pct(g["known"],authorized), resolution=g["resolution"], blocks=n))
    months = {key:part for key,part in groups if part and key == part[0]["day"][:7]}
    complete = [full[key]["sumBp"] for key,part in months.items()
                if full[key]["resolved"] and full[key]["known"]==len(part)]
    best = max((r for r in test if r["FullSide"] and r["Full"] is not None), key=lambda r:r["Full"])
    best_month = max((k for k in months if full[k]["resolved"]),key=lambda k:full[k]["sumBp"])
    drops = [economics(label,[r for r in test if not r["day"].startswith(day)],"Full")
             for label,day in [("WithoutBest",best["day"]),("WithoutBestMonth",best_month)]]
    drops.extend(economics(f"WithoutC{y}",[r for r in test if r["cycle"]!=y],"Full") for y in TEST)
    med = median(complete) if complete else None
    intervals = list(bootstrap(data,point,guard,4999))
    meta = dict(decision="CoverageBlocked", inherited="715/756", blocks=blocks,
                completeMonths=len(complete), medianMonth=med, bestMonth=best_month,
                trainingPass=all(x["trainPct"]>=95 for x in coverage),
                evaluationPass=min([a["coverage"]]+[x["coverage"] for x in coverage])>=95,
                sufficient=(a["resolution"] or 0)>=90 and a["resolved"]>=60 and blocks>=30,
                stabilityPass=(a["pf"] or 0)>1 and a["meanBp"]>0 and (med or 0)>0 and
                min(full[k]["session"] for k in ("H1","H2"))>0 and min(d["sumBp"] for d in drops[:2])>0,
                jointPass=all(not r["undefined"] and r["lower95"]>0 for r in intervals))
    meta = {k:val.item() if isinstance(val,np.generic) else val for k,val in meta.items()}
    public = {"training.tsv":encode(coverage), "models.tsv":encode(models),
              "periods.tsv":encode(tables), "uncertainty.tsv":encode(intervals),
              "sensitivity.tsv":encode(drops), "calibration.tsv":encode([
                  calibration(k,p,arm) for k,p in groups for arm in ARMS[:2]])}
    public["availability.tsv"] = encode([dict(
        period=k, opened=len(part), authorized=sum(r["scope"] in ("Candidate","NotEvaluable") for r in part),
        absent=sum(r["scope"]=="Unacquired" for r in part),
        protected=sum(r["scope"]=="ProtectedPrefix" for r in part),
        contextDenied=sum(r["scope"]=="NotEvaluable" for r in part),
        inactive=sum(r["scope"]=="Candidate" and r["FullSide"] is None for r in part),
        labels=sum(r["FullSide"] is not None and r["y"] is not None for r in part))
        for k,part in groups])
    return public, encode(rows), meta


def freeze():
    c.check(prior.lf(DOC/"contract.md")==PIN and prior.lf(v.DOC/"contract.md")==v.PIN
            and np.__version__=="2.5.5", "Contract or runtime")
    evidence = json.loads(c.read(v.DOC/"evidence.json"))
    sources = [Path(__file__), ROOT/"tests/tools/test_nasdaq_ridge_annual.py",
               ROOT/"tests/tools/test_nasdaq_conditional_expectation.py"]
    sources += [Path(x.__file__) for x in (v, prior, v.pressure, v.fs, prior.audit, c, monitor)]
    sources += [Path(__file__).with_name("nasdaq_"+k+".py") for k in ("market_opportunity","recovery_batch")]
    pins = {p.name:prior.lf(p) for p in sources}
    c.check(all(pins[k]==val for k,val in evidence["sourceLF"].items()), "V1 source")
    c.check(prior.lf(v.DOC/"models.tsv")==evidence["tables"]["models.tsv"]==
            "6615f7e3a8dba60958674c9a3e76dacd629f38d54c8faefdb58adf6dff1d3fb4", "V1 fit")
    return dict(contract=PIN, sourceLF=pins, numpy=np.__version__,
                transfers=[list(x[1:]) for x in RECENT], originalContract=v.PIN)


def isolation():
    trial = HOME/"MoneyWay-Ridge-Trial-20261230"
    c.check(c.digest(c.read(trial/"manifest.json"))=="3c8391731f9b9eb405379e54a74b4778d36595c50c341b41230575fe7243ece9"
            and c.digest(c.read(trial/"RidgeDec30.jfx"))=="4100f9fffdc11804f63813d905c6998dbf09d461deffb579605046abdb55771a"
            and not (trial/"record").exists() and not (trial/"clearance.json").exists(), "Trial")


def run():
    started = time.monotonic()
    samples = []

    def guard():
        samples.append(monitor.resources()[:3])
        c.check(time.monotonic()-started<1800, "Runtime budget")

    guard()
    isolation()
    frozen = freeze()
    PRIVATE.mkdir()
    c.report(PRIVATE/"freeze.json", frozen)
    for i in (1,2):
        c.check(frozen==freeze(), "Source drift")
        isolation()
        guard()
        c.write(PRIVATE/f"pass{i}.started", datetime.now(timezone.utc).isoformat().encode())
        rows, reference = observations(guard)
        guard()
        print("Inventory verified", i, len(rows), flush=True)
        public, ledger, meta = reports(rows,reference,guard)
        guard()
        c.check(sum(map(len,public.values()))+2*len(ledger)<249*2**20, "Storage")
        c.write(PRIVATE/f"pass{i}.tsv", ledger)
        evidence = dict(frozen, **meta, private=c.digest(ledger),
                        tables={name:c.digest(blob) for name,blob in public.items()})
        seal = c.report(PRIVATE/f"pass{i}.json", evidence)
        if i==1:
            first = seal
        else:
            c.check(first==seal and ledger==c.read(PRIVATE/"pass1.tsv"), "Reproduction")
        print("Pass",i,seal,round(time.monotonic()-started,2),flush=True)
    isolation()
    guard()
    c.check(frozen==freeze(), "Drift before release")
    for name,blob in public.items():
        c.write(DOC/name, blob)
    c.check(c.report(DOC/"evidence.json", evidence)==first, "Seal")
    print("Resource initial/min/final GiB",[[round(x/2**30,4) for x in s]
          for s in [samples[0],list(map(min,zip(*samples))),samples[-1]]])


if __name__ == "__main__":
    run()
