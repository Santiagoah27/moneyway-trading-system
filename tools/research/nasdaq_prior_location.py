"""Private Development. Prior sampled closing location against frozen Reduced BUY."""
from collections import defaultdict
from datetime import datetime, timezone
from pathlib import Path
import time

import nasdaq_value_of_waiting as waiting
from nasdaq_opening_path import annual, c, encode, MIN, monitor, np, prior, v
from nasdaq_short_horizon_learning import corr, ranks

p = waiting.opening
DOC = p.DOC.parent / "nasdaq-prior-session-closing-location-v1"
PRIVATE = annual.HOME / "MoneyWay-Closing-Location-d0218763"
PIN = "ca14973c109ce1a0122353e45993d38049abdeb2bcb082a89eebbcedaf3620c6"
FEATURE = "PriorSessionClosingLocation"
# The existing one-column evaluator calls its challenger arm "path" internally.
ARMS = {"control": "Reduced", "path": "Location"}


def location(day, start, n, data):
    c.check(n in (210, 390), "Invalid cash session")
    grid = [0, *range(29, n, 60)]
    halts = v.fs.CASH_HALTS.get(day, ())
    bars = [None if i in halts else data.get(start+i*MIN) for i in grid]
    if not all(bars):
        return None
    marks = [(bars[0][0]+bars[0][4])/2] + [v.mid(b) for b in bars[1:]]
    lo, hi = min(marks), max(marks)
    return 2*(marks[-1]-lo)/(hi-lo)-1 if hi > lo else None


def observe(days, data, archive, history, lag, deps=None):
    for r in v.observe(days, data, archive, history):
        day, start, n = r["day"], r["startUtcMs"], r["minutes"]
        allowed = deps is None or deps.get(day, {}).get("state") == "Candidate"
        if not allowed:
            for key in (*v.FEATURES, "spreadT", "entryOK", "exitOK", "exitSpread",
                        "y", "cost", "buy", "sell", "up", "down"):
                r[key] = None
        if n:
            c.check(r["decisionMs"] == start+30*MIN and r["entryMs"] == start+31*MIN
                    and r["endMs"] == start+n*MIN, "Clock")
            c.check(not lag or lag["end"] < start, "Previous session order")
        r["previousOpenDay"] = lag.get("day") if n else None
        r[FEATURE] = lag.get("value") if n and allowed else None
        for arm in ARMS:
            r.update(dict.fromkeys((arm+"Active", arm+"Forecast", arm)))
        r["expected"] = None
        if n:
            # Replace even an unknown predecessor. Preserve the lag across custody boundaries.
            lag.update(day=day, end=r["endMs"], value=location(day, start, n, data))
        yield r


def inventory(guard):
    rows, history, lag = [], [], {}
    calendars = [list(prior.calendar(b)) for b in (True, False)]
    prior.validate_calendar(calendars)
    for archive, early, days in zip(prior.ARCHIVES, (True, False), calendars, strict=True):
        data = prior.quotes(early, days, guard, select=v.pressure.required)
        rows.extend(observe(days, data, archive, history, lag))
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
    rows.extend(observe(annual.calendar(deps), recent, "Transfer", history, lag, deps))
    return rows


def design(rows):
    d = annual.dataset(rows)
    z = np.array([r[FEATURE] for r in rows], dtype=float)
    c.check(np.isfinite(z[d.available]).all() and (abs(z[d.available]) <= 1).all(),
            "Location unavailable on control support")
    d.design = np.column_stack((d.x[:, 3:], z))
    return d


def coverage(d):
    c.check(len(d.rows) == 3391, "Nominal dates")
    for years, expected in ((annual.YEARS[:3], (756, 718, 715)),
                            (p.WINDOWS["Original"], (1258, 1242, 1240)),
                            (p.WINDOWS["Recent"], (1254, 1044, 1042))):
        mask = np.isin(d.year, years)
        opened = sum(bool(r["minutes"]) for r in d.rows if r["cycle"] in years)
        c.check((opened, d.available[mask].sum(), d.valid[mask].sum()) == expected, "Coverage")


def groups(rows, years):
    yield from p.groups(rows, years)
    semesters = defaultdict(list)
    for r in rows:
        if r["minutes"]:
            key = r["day"][:4]+("-H1" if r["day"][5:7] <= "06" else "-H2")
            semesters[key].append(r)
    yield from semesters.items()


def calibration(rows, arm, selected):
    pairs = [(r[arm+"Forecast"]-r["expected"], r["buy"]) for r in rows
             if r[arm+"Active"] is not None and r["buy"] is not None
             and (not selected or r[arm+"Active"])]
    result = dict(arm=ARMS[arm], scope="Selected" if selected else "Available", n=len(pairs),
                  predicted=None, observed=None, bias=None, rmse=None, pearson=None, spearman=None)
    if pairs:
        x, y = np.array(pairs).T
        w = np.full(len(x), 1./len(x))
        result.update(predicted=x.mean(), observed=y.mean(), bias=(x-y).mean(),
                      rmse=np.sqrt(np.mean((x-y)**2)), pearson=corr(x, y, w),
                      spearman=corr(ranks(x, w), ranks(y, w), w))
    return result


def changes(rows):
    for name, a, b in (("Retained", 1, 1), ("Added", 0, 1), ("Omitted", 1, 0)):
        chosen = [r for r in rows if r["controlActive"] == a and r["pathActive"] == b]
        valid = [r for r in chosen if r["buy"] is not None]
        gross, cost = (sum(r[k] for r in valid) for k in ("y", "cost"))
        total = sum(r["buy"] for r in valid)
        c.check(abs(total-gross+cost) < 1e-7, "Attribution")
        yield dict(change=name, decisions=len(chosen), resolved=len(valid),
                   wins=sum(r["buy"] > 0 for r in valid), losses=sum(r["buy"] < 0 for r in valid),
                   grossBp=gross if valid else None, costBp=cost if valid else None,
                   buyBp=total if valid else None, contributionBp=(b-a)*total if valid else None)


def reports(d, guard):
    out = defaultdict(list)
    for sample, years in p.WINDOWS.items():
        models = []
        point = p.evaluate(d, years, np.ones((1, len(d.rows))), models)[0]
        test = [r for r in d.rows if r["cycle"] in years]
        p.verify(sample, test)
        c.check(sum(r["controlActive"] == 1 for r in test) ==
                {"Original": 113, "Recent": 337}[sample], "Frozen BUY count")
        for model in models:
            year = model["cycle"]
            opened = sum(bool(r["minutes"]) for r in d.rows if r["cycle"] < year)
            fold = [r for r in test if r["cycle"] == year]
            blocks = sum(any(r["pathActive"] and r["path"] is not None for r in fold[i:i+5])
                         for i in range(0, len(fold)-4, 5))
            # The reused evaluator assigns its prior experiment's name to column four.
            fit = {key.replace("_tilt", "_"+FEATURE): val for key, val in model.items()}
            out["models"].append(dict(sample=sample, opened=opened, blocks=blocks, **fit))
        for label, part in groups(test, years):
            header = dict(sample=sample, period=label)
            stats = {}
            for arm, name in ARMS.items():
                s = stats[arm] = p.metrics(part, arm)
                s["arm"] = name
                out["periods"].append(dict(**header, **s))
            pair = p.paired(part)
            out["paired"].append(dict(**header, **pair))
            if label != "All" and not label.startswith("C"):
                continue
            cash = p.market(part)
            cash["candidate"] = cash.pop("path")
            out["references"].append(dict(**header, **cash))
            split = list(changes(part))
            c.check(abs(sum(x["contributionBp"] or 0 for x in split)-pair["deltaBp"]) < 1e-7,
                    "Changed decisions")
            out["changes"].extend(dict(**header, **x) for x in split)
            out["calibration"].extend(dict(**header, **calibration(part, arm, active))
                                      for arm in ARMS for active in (False, True))
            if label == "All":
                expected = [pair["increment"], stats["path"]["session"], stats["path"]["session2"],
                            cash["vsAlwaysBuy"], cash["selection"], pair["increment1"], pair["increment2"]]
                c.check(np.allclose(point, expected, rtol=0, atol=1e-8), "Point estimates")
        for r in p.robustness(test):
            if r["metric"] == "path":
                r["metric"] = "candidate"
            out["sensitivity"].append(dict(sample=sample, **r))
        print("Verified control", sample, flush=True)
        out["uncertainty"].extend(dict(sample=sample, **r) for r in p.intervals(d, years, point, guard))
    private = [{("candidate"+k[4:] if k.startswith("path") else k): val for k, val in r.items()}
               for r in d.rows]
    return {name+".tsv": encode(records) for name, records in out.items()}, encode(private)


def freeze():
    pins = waiting.freeze()
    files = (Path(__file__), DOC/"contract.md", annual.ROOT/"tests/tools/test_nasdaq_prior_location.py",
             Path(__file__).with_name("nasdaq_short_horizon_learning.py"))
    hashes = {f.name: prior.lf(f) for f in files}
    c.check(hashes["contract.md"] == PIN, "Contract drift")
    return dict(sourceLF=hashes, controls=pins["prior"], trial=pins["trial"], status="CoverageBlocked")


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
        d = design(inventory(guard))
        coverage(d)
        guard()
        print("Verified coverage", attempt, flush=True)
        public, raw = reports(d, guard)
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
