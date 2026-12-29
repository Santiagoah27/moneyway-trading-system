"""Offline accounting of sealed decisions. No price feeds, fits or new policies."""
from collections import defaultdict
from decimal import Decimal
from fractions import Fraction as Q
from pathlib import Path
import csv
import io
import json
import os
import time

from nasdaq_market_opportunity import audit, c, encode, monitor, np

DOC = audit.DOC / "nasdaq-selection-attribution-v1"
PIN = "fd589e38794f18283b4c51ef28ac49faf951a0ee94612938d12d40190bbc920a"
UNIT = 10**9
HOME = Path(os.environ["LOCALAPPDATA"])
SAMPLES = {
    "Original": (2016, HOME/"MoneyWay-Ridge-4c7fbb48/batch",
                 "nasdaq-conditional-expectation-v1", "economics.tsv",
                 "c02461f3a889ef907f6474db6d5210befd482b029ee4989ed15abe49729d76ab"),
    "Recent": (2021, HOME/"MoneyWay-Ridge-Annual-c15ae056",
               "nasdaq-ridge-annual-v2", "periods.tsv",
               "26780e28f6306ed239cbfe4287630995db7c54cb4f09d81734b58aabed2037df"),
}
FIELDS = ("drift", "selection", "direction", "frequencyCost", "calendarCost",
          "equivalent", "sameDates", "netSelection", "increment", "bilateral",
          "missedGross", "savedCost", "sideSwitch", "vsAlwaysBuy", "stress1", "stress2")


def lf(path):
    return c.read(path).replace(b"\r\n", b"\n")


def table(raw):
    return csv.DictReader(io.StringIO(raw.decode("utf8")), delimiter="\t")


def units(value):
    scaled = Decimal(value)*UNIT
    c.check(scaled.is_finite() and int(scaled)==scaled, "Unrecognized precision")
    return int(scaled)


def load(sample):
    first, root, source, name, seal = SAMPLES[sample]
    folder = audit.DOC/source
    proof = lf(folder/"evidence.json")
    c.check(c.digest(proof)==seal, "Published evidence")
    meta = json.loads(proof)
    raw = lf(folder/name)
    c.check(c.digest(raw)==meta["tables"][name], "Published totals")
    published = {(r["period"],r["arm"]):r for r in table(raw)}
    for i in (1,2):
        buf = c.read(root/f"pass{i}.tsv")
        c.check(c.digest(buf)==meta["private"] and c.read(root/f"pass{i}.json")==proof,
                "Ledger identity")
    years = list(range(first,first+5))
    arms = ["Full","Reduced","AlwaysBuy","Mix","InterceptOnly"]
    if sample=="Recent":
        arms.insert(1,"Frozen")
    groups = {year:[] for year in years}
    for r in table(buf):
        if int(r["cycle"]) in groups:
            groups[int(r["cycle"])].append(r)
    for year,rows in groups.items():
        period = str(year) if sample=="Original" else f"C{year}"
        for arm in arms:
            r = published[period,arm]
            c.check(sum(int(x["minutes"])>0 for x in rows)==int(r["opened"])
                    and sum(x[arm]!="ND" for x in rows)==int(r["known"]), "Denominators")
    return arms, published, groups


def data_cycle(rows, arms):
    # Each nominal date keeps a slot for block draws, including closures.
    days = [r["day"] for r in rows]
    c.check(days==sorted(set(days)), "Non-unique date")
    valid, market = [], []
    signed = {a:[] for a in arms}
    for i,r in enumerate(rows):
        decision = r["FullSide"]!="ND"
        label = r["y"]!="ND"
        for arm in arms:
            key = "Full" if arm=="Mix" else arm
            c.check((r[key+"Side"]!="ND")==decision, "Different decision clocks")
            if not decision:
                c.check(r[arm]=="ND", "Unjustified outcome")
                continue
            side = int(r[key+"Side"])
            c.check(side in (-1,0,1), "Side")
            c.check((r[arm]!="ND")==bool(label or not side), "Censoring")
            if not side:
                c.check(units(r[arm])==0, "Abstention")
            if arm=="InterceptOnly":
                c.check(not side, "Intercept ceased to be abstention")
            if arm=="AlwaysBuy":
                c.check(side==1, "AlwaysBuy drift")
            if label:
                signed[arm].append(side)
        if not (decision and label):
            continue
        y,k,b,s = (units(r[key]) for key in ("y","cost","buy","sell"))
        c.check(k>=0 and abs(b-y+k)<=1 and abs(s+y+k)<=1, "Side-specific reconciliation")
        valid.append(i)
        market.append((y,k))
    n = len(valid)
    c.check(n>0,"Empty cycle")
    matrix = np.zeros((len(rows), 3+4*len(arms)))
    matrix[valid,:3] = [[1,y/UNIT,k/UNIT] for y,k in market]
    base = [(days[i][:7],y,k) for i,(y,k) in zip(valid,market,strict=True)]
    exact = {}
    for j,arm in enumerate(arms):
        sides = signed[arm]
        count = sum(abs(x) for x in sides)
        mix = Q(sum(sides),count) if count else Q(0)
        xs = []
        for i,side,(y,k) in zip(valid,sides,market,strict=True):
            a = abs(side)
            direction = mix*a if arm=="Mix" else Q(side)
            saved = units(rows[i][arm])
            if arm=="Mix" and a:
                c.check(abs(units(rows[i]["mixBuy"])-(mix+1)*UNIT/2)<=Q(1,2), "Mix share")
            c.check(abs(saved-direction*y+a*k)<=Q(3,2), "Bilateral residual")
            xs.append((a,direction,saved))
        exact[arm] = (base,xs)
        matrix[valid,3+j*4:7+j*4] = [
            [a,float(s),a*y/UNIT,a*k/UNIT]
            for (_,y,k),(a,s,_) in zip(base,xs,strict=True)]
    # Actual signed gross also needed for the direction term.
    gross = np.zeros((len(rows),len(arms)))
    for j,arm in enumerate(arms):
        gross[valid,j] = [float(s*y/UNIT) for (_,y,_),(_,s,_) in zip(base,exact[arm][1],strict=True)]
    return exact, np.column_stack((matrix,gross))


def terms(y,k,a,s,p,m):
    """One exact allocation at the cycle's fixed activity and BUY fraction."""
    d = p*m*y
    select = (a-p)*m*y
    sign = (s-a*m)*y
    freq = -p*k
    cal = (p-a)*k
    same = d+freq+select+cal
    total = same+sign
    omitted, saved, switch = (a-1)*y,(1-a)*k,(s-a)*y
    c.check(total==s*y-a*k and total-y+k==omitted+saved+switch, "Accounting")
    return (d,select,sign,freq,cal,d+freq,same,select+cal,select+cal+sign,total,
            omitted,saved,switch,total-y+k,total-a*UNIT,total-2*a*UNIT)


def allocate(base, xs):
    count = sum(a for a,_,_ in xs)
    p = Q(count,len(xs))
    m = sum(s for _,s,_ in xs)/count if count else Q(0)
    return [(month,terms(y,k,a,s,p,m),a,s,saved)
            for (month,y,k),(a,s,saved) in zip(base,xs,strict=True)]


def bridge(sample, period, arm, records, pub):
    # All arithmetic below is in rational nano-bp. Published aggregates and
    # per-date rows were independently rounded once by the original programs.
    activity = sum(r[2] for r in records)
    gross = sum(sum(r[1][:3]) for r in records)
    costs = -sum(sum(r[1][3:5]) for r in records)
    identity = gross-costs
    ledger = sum(r[4] for r in records)
    total = units(pub["sumBp"]) if pub["sumBp"]!="ND" else 0
    n = int(pub["known"])
    c.check(int(pub["resolved"])==activity and n==activity+int(pub["abstain"])
            and len(records)<=n, "Published coverage")
    c.check(abs(total-ledger)<=Q(activity+1,2), "Aggregate rounding exceeded")
    c.check(gross == sum(r[1][9] for r in records)+costs, "Gross bridge")
    c.check(abs(ledger-identity)<=Q(3*activity,2), "Identity residual")
    return dict(sample=sample,period=period,arm=arm,opened=int(pub["opened"]),
                known=n,common=len(records),unpricedAbstentions=n-len(records),
                active=activity,buyEquivalent=float(sum((a+s)/2 for _,_,a,s,_ in records)),
                grossNano=str(gross),costNano=str(costs),identityNano=str(identity),
                ledgerMinusIdentityNano=str(ledger-identity),ledgerNano=ledger,
                publishedMinusLedgerNano=total-ledger,publishedNano=total,
                publishedBp=pub["sumBp"])


def components(sample, period, arm, records):
    n = len(records)
    for j,name in enumerate(FIELDS):
        x = [float(r[1][j]/UNIT) for r in records]
        months = defaultdict(float)
        for r,v in zip(records,x,strict=True):
            months[r[0]] += v
        pos = sorted((v for v in x if v>0),reverse=True)
        whole = sum(x)
        best = max(months,key=months.get)
        yield dict(sample=sample,period=period,arm=arm,term=name,common=n,
                   active=sum(r[2] for r in records),bpPerSession=whole/n,sumBp=whole,
                   dailySD=float(np.std(x,ddof=1)),topFivePositivePct=100*sum(pos[:5])/sum(pos) if pos else None,
                   withoutBestDay=whole-max(x),bestMonth=best,withoutBestMonth=whole-months[best])


def contributions(stats, arms):
    # Sufficient sums per block draw: n,Y,K; activity, signed quantity,
    # active Y, active K per arm; signed gross per arm. No model estimation.
    n,y,k = stats[:,:3].T[:, :, None]
    a,s,ay,ak = stats[:,3:3+4*arms].reshape(len(stats),arms,4).transpose(2,0,1)
    sy = stats[:,-arms:]
    p = np.divide(a,n,out=np.zeros_like(a),where=n>0)
    m = np.divide(s,a,out=np.zeros_like(s),where=a>0)
    d = p*m*y
    select = m*(ay-p*y)
    sign = sy-m*ay
    freq = -p*k
    cal = p*k-ak
    total = sy-ak
    return np.stack((d,select,sign,freq,cal,d+freq,d+freq+select+cal,select+cal,
                     select+cal+sign,total,ay-y,k-ak,sy-ay,total-y+k,total-a,total-2*a),axis=2)


def draws(matrices, arms, size, reps, guard):
    rng = np.random.Generator(np.random.PCG64(20261203))
    for first in range(0,reps,64):
        guard()
        n = min(reps-first,64)
        eligible = np.zeros(n)
        totals = np.zeros((n,len(arms),len(FIELDS)))
        for mat in matrices:
            length = len(mat)
            start = rng.integers(length-size+1,size=(n,(length+size-1)//size))
            ids = (start[:,:,None]+np.arange(size)).reshape(n,-1)[:,:length]
            w = np.zeros((n,length))
            np.add.at(w,(np.arange(n)[:,None],ids),1)
            per = w @ mat
            eligible += per[:,0]
            totals += contributions(per,len(arms))
        with np.errstate(invalid="ignore"):
            yield totals/eligible[:,None,None]


def uncertainty(sample, matrices, arms, point, guard, reps):
    for size in (5,10):
        values = np.vstack(list(draws(matrices,arms,size,reps,guard)))
        for j,arm in enumerate(arms):
            for k,term in enumerate(FIELDS):
                theta = point[j,k]
                x = values[:,j,k]
                x = x[np.isfinite(x)]
                se = float(np.std(x,ddof=1)) if len(x)>1 else None
                lo,hi = 2*theta-np.percentile(x,[95,5]) if len(x) else (None,None)
                yield dict(sample=sample,arm=arm,term=term,block=size,bpPerSession=theta,
                           undefined=reps-len(x),se=se,lower95=lo,upper95=hi,
                           mde80=2.486475*se if se is not None else None)


def reports(guard, reps=4999):
    checks, estimates, intervals, drops = [],[],[],[]
    for sample in SAMPLES:
        arms,published,groups = load(sample)
        matrices = []
        parts = {}
        for year,rows in groups.items():
            guard()
            exact,mat = data_cycle(rows,arms)
            matrices.append(mat)
            part = {arm:allocate(*exact[arm]) for arm in arms}
            parts[year] = part
            period = str(year) if sample=="Original" else f"C{year}"
            for arm in arms:
                checks.append(bridge(sample,period,arm,part[arm],published[period,arm]))
                estimates.extend(components(sample,period,arm,part[arm]))
            # Full and its fixed-day constant-mix reference have the same
            # calendar and cost. The difference is exactly the direction term.
            for full,mix in zip(part["Full"],part["Mix"],strict=True):
                c.check(full[1][6]==mix[1][9], "Mix identity")
        point = []
        for arm in arms:
            records = [r for part in parts.values() for r in part[arm]]
            checks.append(bridge(sample,"All",arm,records,published["All",arm]))
            overall = list(components(sample,"All",arm,records))
            estimates.extend(overall)
            point.append([row["bpPerSession"] for row in overall])
            for year,part in parts.items():
                left = len(records)-len(part[arm])
                for j,r in enumerate(overall):
                    dropped = sum(x[1][j] for x in part[arm])/UNIT
                    drops.append(dict(sample=sample,arm=arm,term=r["term"],withoutCycle=year,
                                      common=left,bpPerSession=(r["sumBp"]-float(dropped))/left))
        actual = sum(contributions(mat.sum(0,keepdims=True),len(arms)) for mat in matrices)
        c.check(np.allclose(point,actual[0]/len(records),rtol=0,atol=1e-8), "Bootstrap formula")
        intervals.extend(uncertainty(sample,matrices,arms,np.asarray(point),guard,reps))
    return {name+".tsv":encode(rows) for name,rows in (
        ("reconciliation",checks),("components",estimates),("uncertainty",intervals),("leave-cycle-out",drops))}


def run():
    started = time.monotonic()
    samples = []
    def guard():
        samples.append(monitor.resources()[:3])
        c.check(time.monotonic()-started<1800, "Time limit")

    def freeze():
        files = [Path(__file__),Path(__file__).parents[2]/"tests/tools/test_nasdaq_selection_attribution.py",
                 DOC/"contract.md",Path(c.__file__),Path(monitor.__file__)]
        pins = {p.name:c.digest(lf(p)) for p in files}
        c.check(pins["contract.md"]==PIN and np.__version__=="2.5.5", "Contract")
        return dict(pins=pins,evidence={k:s[-1] for k,s in SAMPLES.items()},numpy=np.__version__)

    guard()
    plan = freeze()
    for i in (1,2):
        results = reports(guard)
        c.check(plan==freeze(), "Source drift")
        if i==1:
            first = results
        else:
            c.check(first==results, "Different attribution")
    guard()
    for name,raw in results.items():
        c.write(DOC/name,raw)
    print(c.report(DOC/"evidence.json",dict(plan,tables={k:c.digest(x) for k,x in results.items()})))
    print("Minimum GiB", [round(x/2**30,3) for x in map(min,zip(*samples))],
          "seconds",round(time.monotonic()-started,2))


if __name__ == "__main__":
    run()
