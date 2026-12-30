"""Offline value of a single conditional re-evaluation. Exposed Development only."""
from collections import defaultdict
from datetime import datetime, timezone
import math
import time
from pathlib import Path

import nasdaq_opening_path as opening
from nasdaq_opening_path import annual, v, c, monitor, prior, np, encode, MIN

DOC = opening.DOC.parent / "nasdaq-value-of-waiting-v1"
PRIVATE = annual.HOME / "MoneyWay-Waiting-8ccac480"
PIN = "987f3b9ba746a7e1d5a7c735af2ae753400b3cb03b4cfb4f45e4286278083611"
TRIAL = "ec470e3b5e70f0d2c3e39aed749373d2262c5ab348396ae9b0653f52b9e9662f"
NAMES = ("gap", "opening", "openingRV", "update", "updateRV")
ARMS = ("control", "delayed", "updated")
TERMS = ("information", "vsReduced", "session", "stress2", "information1",
         "information2", "vsReduced1", "vsReduced2", "vsAlways", "selection")


def second_window(bars):
    # The first return starts at the same close that ended the first window.
    prefix = bars[29:60]
    complete = all(prefix)
    marks = [v.mid(b) for b in prefix] if complete else []
    # Shift the clock by 30 minutes for the identical crossing and MAE convention.
    late = v.outcomes(bars[30:])
    return dict(update=v.log_return(marks[0], marks[-1]) if complete else None,
                updateRV=v.volatility(marks) if complete else None,
                spread2=v.spread(bars[59]), lateY=late["y"], lateCost=late["cost"],
                lateBuy=late["buy"], lateDown=late["down"], lateEntryOK=late["entryOK"])


def observe(days, data, archive, history, deps=None):
    for r in v.observe(days, data, archive, history):
        day, n, start = r["day"], r["minutes"], r["startUtcMs"]
        allowed = deps is None or deps.get(day, {}).get("state") == "Candidate"
        if not allowed:
            for key in (*v.FEATURES, "spreadT", "entryOK", "exitOK", "exitSpread",
                        "y", "cost", "buy", "sell", "up", "down"):
                r[key] = None
        r.update(dict.fromkeys(("update", "updateRV", "spread2", "lateY", "lateCost",
                                "lateBuy", "lateDown", "lateEntryOK", "reviewMs", "lateOpenMs",
                                "expected", "expected2", "controlForecast", "delayedForecast",
                                "updatedForecast", "controlActive", "delayedActive", "updatedActive",
                                *ARMS, "stage")))
        if allowed and n:
            bars = [None if j in v.fs.CASH_HALTS.get(day, ()) else data[start+j*MIN]
                    for j in range(n)]
            r.update(second_window(bars), reviewMs=start+60*MIN, lateOpenMs=start+61*MIN)
        yield r


def inventory(guard):
    rows, history = [], []
    calendars = [list(prior.calendar(early)) for early in (True, False)]
    prior.validate_calendar(calendars)
    for archive, early, days in zip(prior.ARCHIVES, (True, False), calendars, strict=True):
        data = prior.quotes(early, days, guard, select=v.pressure.required)
        rows.extend(observe(days, data, archive, history))
        del data
        guard()
    recent, deps = defaultdict(lambda: None), {}
    for source in annual.RECENT:
        part, info, _ = annual.transfer(source, guard)
        c.check(not (part.keys() & recent.keys() or deps.keys() & info.keys()), "Overlap")
        recent.update(part)
        deps.update(info)
        del part
        guard()
    c.check(len(deps) == 1118 and len(recent) == 412214, "Transfer perimeter")
    rows.extend(observe(list(annual.calendar(deps)), recent, "Transfer", history, deps))
    c.check(len(rows) == 3391, "Nominal calendar")
    return rows


def dataset(rows):
    d = annual.dataset(rows)
    d.design = np.array([[r[k] for k in NAMES] for r in rows], dtype=float)
    for k in ("spread2", "lateY", "lateCost"):
        setattr(d, k, np.array([r[k] for r in rows], dtype=float))
    d.review = d.available & np.isfinite(d.design).all(axis=1) & np.isfinite(d.spread2)
    d.label = d.review & np.isfinite(d.lateY)
    c.check(np.isfinite(d.exitSpread[d.label]).all(), "Missing training close")
    return d


def forecasts(d, year, weights):
    earlier = d.year < year
    initial = earlier & d.valid
    late = earlier & d.label
    ids = np.flatnonzero((d.year == year) & d.available)
    fits, prices, forecasts = [], [], []
    for mask, count, target, spread in ((initial, 3, d.y, d.spreadT),
                                        (late, 3, d.lateY, d.spread2),
                                        (late, 5, d.lateY, d.spread2)):
        w = weights[:, mask]
        c.check((w.sum(1) > 0).all(), "Empty training")
        x = d.design[:, :count]
        fit = v.ridge(x[mask], target[mask], w)
        exit_mean = w @ d.exitSpread[mask] / w.sum(1)
        fits.append((fit, exit_mean, int(mask.sum())))
        prices.append((spread[ids]+exit_mean[:, None])/2)
        forecasts.append(v.predict(fit, x[ids]))
    return ids, fits, prices, forecasts


def actions(eligible, predictions, prices):
    early, stale, fresh = [opening.decide(x, k) for x, k in zip(predictions, prices, strict=True)]
    known = early | eligible
    return early, known, stale & ~early & eligible, fresh & ~early & eligible


def record(d, ids, year, fits, prices, preds, choices, models):
    for arm, ((alpha, mu, sd, beta), exit_mean, n) in zip(ARMS, fits, strict=True):
        model = dict(cycle=year, arm=arm, cutoff=f"{year}-12-01", labels=n,
                     opened=sum(r["cycle"] < year and r["minutes"] > 0 for r in d.rows),
                     intercept=alpha[0], exitMean=exit_mean[0])
        for key, x in zip(("mean", "sd", "beta"), (mu, sd, beta)):
            for j, name in enumerate(NAMES):
                model[key+"_"+name] = x[0, j] if j < x.shape[1] else None
        models.append(model)
    early, known, stale, fresh = choices
    for j, i in enumerate(ids):
        r = d.rows[i]
        first = bool(early[0, j])
        r.update(expected=prices[0][0, j], controlForecast=preds[0][0, j],
                 controlActive=int(first), control=r["buy"] if first else 0.)
        r["stage"] = "Early" if first else "Review" if known[0, j] else "MissingReview"
        if not known[0, j]:
            continue
        for idx, late in enumerate((stale, fresh), 1):
            arm = ARMS[idx]
            if not first:
                r["expected2"] = prices[idx][0, j]
                r[arm+"Forecast"] = preds[idx][0, j]
            r[arm+"Active"] = int(first or late[0, j])
            r[arm] = r["lateBuy"] if late[0, j] else r["control"]


def evaluate(d, years, weights, models=None):
    sums = np.zeros((len(weights), len(TERMS)))
    counts = np.zeros_like(sums)
    for year in years:
        ids, fits, prices, preds = forecasts(d, year, weights)
        choices = actions(d.review[ids], preds, prices)
        early, known, stale, fresh = choices
        if models is not None:
            record(d, ids, year, fits, prices, preds, choices, models)
        w = weights[:, ids]
        buy = d.y[ids]-d.cost[ids]
        late = d.lateY[ids]-d.lateCost[ids]
        base = np.where(early, buy, 0.)
        a, b = [np.where(known, np.where(active, late, base), np.nan)
                for active in (stale, fresh)]
        diff = b-a
        switch = fresh.astype(float)-stale
        # Equivalent frequency is retrospective and applies only to eligible waits.
        wait = known & ~early & np.isfinite(buy) & np.isfinite(late)
        count = (w*wait).sum(1)
        freq = np.divide((w*wait*fresh).sum(1), count, out=np.zeros_like(count), where=count > 0)
        selection = np.where(wait, (fresh-freq[:, None])*late, np.nan)
        for j, x in enumerate((diff, b-base, b, b-2*(early | fresh), diff-switch,
                               diff-2*switch, b-base-fresh, b-base-2*fresh, b-buy, selection)):
            ok = np.isfinite(x)
            counts[:, j] += (w*ok).sum(1)
            sums[:, j] += (w*np.where(ok, x, 0.)).sum(1)
    return np.divide(sums, counts, out=np.full_like(sums, np.nan), where=counts > 0)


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
            c.check(len(valid) > 1, "Insufficient bootstrap")
            se = float(np.std(valid, ddof=1))
            lo, hi = 2*theta-np.percentile(valid, [95, 5])
            yield dict(block=block, metric=term, estimate=theta, undefined=reps-len(valid),
                       lower95=lo, upper95=hi, se=se, mde80=2.486475*se)

def view(rows, arm):
    """Project the chosen clock onto the existing economic statistics."""
    for r in rows:
        x = dict(r)
        if arm == "always":
            x.update(alwaysActive=int(r["controlActive"] is not None) or None,
                     always=r["buy"] if r["controlActive"] is not None else None)
        elif arm != "control" and r["stage"] == "Review":
            x.update(y=r["lateY"], cost=r["lateCost"], down=r["lateDown"],
                     entryOK=r["lateEntryOK"])
        yield x


def metrics(rows, arm):
    part = list(view(rows, arm))
    stats = opening.metrics(part, arm)
    unresolved = [r for r in part if r[arm+"Active"] and r[arm] is None]
    missing = sum(not r["entryOK"] for r in unresolved)
    values = sorted(r[arm] for r in part if r[arm] is not None)
    tail = values[:math.ceil(len(values)*.05)]
    return dict(**stats, missingEntry=missing, censored=len(unresolved)-missing,
                worst5Mean=v.avg(tail))


def comparison(rows, base):
    return [dict(day=r["day"], cycle=r["cycle"], path=r["updated"], control=r[base],
                 pathActive=r["updatedActive"], controlActive=r[base+"Active"]) for r in rows]


def bridge(rows, arm):
    """Attribution in total bp, per-cycle weights. Keep unmatched increments visible."""
    eligible = [r for r in rows if r["stage"] == "Review" and r["buy"] is not None
                and r["lateBuy"] is not None]
    totals = defaultdict(float)
    for cycle in sorted({r["cycle"] for r in eligible}):
        part = [r for r in eligible if r["cycle"] == cycle]
        freq = sum(r[arm+"Active"] for r in part)/len(part)
        for r in part:
            active = r[arm+"Active"]
            totals["exposure"] += freq*r["buy"]
            totals["timing"] += freq*(r["lateBuy"]-r["buy"])
            totals["equivalent"] += freq*r["lateBuy"]
            totals["grossSelection"] += (active-freq)*r["lateY"]
            totals["costSelection"] -= (active-freq)*r["lateCost"]
    selection = totals["grossSelection"]+totals["costSelection"]
    n = len(eligible)
    realized = sum(r[arm] for r in eligible)
    c.check(abs(totals["exposure"]+totals["timing"]-totals["equivalent"]) < 1e-7
            and abs(totals["equivalent"]+selection-realized) < 1e-7, "Bridge mismatch")
    added = sum(r[arm]-r["control"] for r in rows if r[arm] is not None)
    return dict(arm=arm, common=n, buys=sum(r[arm+"Active"] for r in eligible),
                exposure=totals["exposure"] if n else None, timing=totals["timing"] if n else None,
                equivalent=totals["equivalent"] if n else None,
                grossSelection=totals["grossSelection"] if n else None,
                costSelection=totals["costSelection"] if n else None,
                selection=selection if n else None, perWait=opening.ratio(selection, n),
                realized=realized if n else None, outside=added-realized, added=added)


def block_counts(rows):
    counts = defaultdict(int)
    for year in sorted({r["cycle"] for r in rows}):
        fold = [r for r in rows if r["cycle"] == year]
        for i in range(0, len(fold)-4, 5):
            block = fold[i:i+5]
            counts["total"] += any(r["updatedActive"] and r["updated"] is not None for r in block)
            counts["late"] += any(r["stage"] == "Review" and r["updatedActive"]
                                  and r["updated"] is not None for r in block)
            counts["discordant"] += any(r["updatedActive"] != r["delayedActive"]
                                        and r["updated"] is not None and r["delayed"] is not None
                                        for r in block)
    return {k:counts[k] for k in ("total", "late", "discordant")}


def summarize(result, test, sample, years, point):
    for label, rows in opening.groups(test, years):
        key = dict(sample=sample, period=label)
        waits = [r for r in rows if r["controlActive"] == 0]
        for arm in (*ARMS, "always"):
            result["periods"].append(dict(**key, **metrics(rows, arm)))
        for arm in ("delayed", "updated"):
            result["reviews"].append(dict(**key, **metrics(waits, arm)))
        pairs = [opening.paired(comparison(rows, k)) for k in ("delayed", "control")]
        for name, pair in zip(("information", "vsReduced"), pairs):
            result["paired"].append(dict(**key, metric=name, **pair))
        if label != "All" and not label.startswith("C"):
            continue
        cohort = [r for r in test if label == "All" or "C"+str(r["cycle"]) == label]
        result["blocks"].append(dict(**key, **block_counts(cohort)))
        attributed = [bridge(rows, k) for k in ("delayed", "updated")]
        result["attribution"].extend(dict(**key, **x) for x in attributed)
        a, b = attributed
        both = [r for r in rows if r["updated"] is not None and r["controlActive"] is not None
                and r["buy"] is not None]
        always = v.avg([r["updated"]-r["buy"] for r in both])
        joint = [r for r in rows if r["updated"] is not None and r["delayed"] is not None]
        residual = sum(r["updated"]-r["delayed"] for r in joint
                       if r["buy"] is None or r["lateBuy"] is None)
        c.check(abs((pairs[0]["deltaBp"] or 0)-residual-(b["realized"] or 0)
                    +(a["realized"] or 0)) < 1e-7, "Primary bridge")
        result["market"].append(dict(**key, common=len(both), vsAlways=always,
                                     always=v.avg([r["buy"] for r in both]),
                                     updated=v.avg([r["updated"] for r in both]),
                                     infoOutside=residual))
        if label == "All":
            stats = metrics(rows, "updated")
            info, gain = pairs
            expected = [info["increment"], gain["increment"], stats["session"], stats["session2"],
                        info["increment1"], info["increment2"], gain["increment1"], gain["increment2"],
                        always, b["perWait"]]
            c.check(np.allclose(point, expected, atol=1e-8, rtol=0), "Ledger reconciliation")
    for base, term in (("delayed", "information"), ("control", "vsReduced")):
        for row in opening.robustness(comparison(test, base)):
            if row["metric"] == "path" and base == "control":
                continue
            row["metric"] = "updated" if row["metric"] == "path" else term
            result["sensitivity"].append(dict(sample=sample, **row))


def reports(rows, guard):
    d = dataset(rows)
    result = defaultdict(list)
    for sample, years in opening.WINDOWS.items():
        models = []
        point = evaluate(d, years, np.ones((1, len(rows))), models)[0]
        test = [r for r in rows if r["cycle"] in years]
        opening.verify(sample, test)
        result["models"].extend(dict(sample=sample, **m) for m in models)
        summarize(result, test, sample, years, point)
        guard()
        print("Reconciled", sample, flush=True)
        result["uncertainty"].extend(dict(sample=sample, **r) for r in intervals(d, years, point, guard))
    return {name+".tsv": encode(records) for name, records in result.items()}, encode(rows)


def freeze():
    trial = annual.HOME/"MoneyWay-Ridge-Trial-20261231"
    manifest = annual.pinned(trial/"manifest.json", TRIAL)
    for name, pin in manifest["files"].items():
        c.check(c.digest(c.read(trial/name)) == pin, "Prospective package")
    pins = opening.freeze()
    c.check(pins["pins"]["nasdaq_opening_path.py"] ==
            "9f040f20080225718f02a2f1bbfdc5af12d51157f48b52b3dc128a2ebbe49bef", "Reference")
    paths = (Path(__file__), annual.ROOT/"tests/tools/test_nasdaq_value_of_waiting.py",
             DOC/"contract.md")
    sources = {p.name: prior.lf(p) for p in paths}
    c.check(sources["contract.md"] == PIN, "Contract drift")
    return dict(sourceLF=sources, prior=pins, trial=TRIAL, status="CoverageBlocked")


def run():
    start = time.monotonic()
    samples = []

    def guard():
        samples.append(monitor.resources()[:3])
        c.check(time.monotonic()-start < 1800, "Runtime limit")

    guard()
    sealed = freeze()
    PRIVATE.mkdir()
    c.report(PRIVATE/"freeze.json", sealed)
    for attempt in (1, 2):
        guard()
        c.check(freeze() == sealed, "Input drift")
        c.write(PRIVATE/f"pass{attempt}.started", datetime.now(timezone.utc).isoformat().encode())
        rows = inventory(guard)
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
