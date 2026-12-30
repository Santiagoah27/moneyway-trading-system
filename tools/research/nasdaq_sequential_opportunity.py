"""Offline first-passage study on the admitted Development calendars only."""
from collections import defaultdict
from datetime import datetime, timezone
from pathlib import Path
import time

import nasdaq_value_of_waiting as waiting
from nasdaq_value_of_waiting import opening, annual, v, c, monitor, prior, np, encode, MIN

DOC = opening.DOC.parent / "nasdaq-sequential-opportunity-v1"
PRIVATE = annual.HOME / "MoneyWay-Sequential-3f27fb47"
PIN = "0d37b6e1a06350a2205b9ed181c875688cd11cc071b41558e196e3ad398ba2ab"
NAMES = ("gap", "opening", "openingRV", "remaining", "update", "updateRV")
ARMS = ("control", "delayed", "updated")
TERMS = ("information", "vsReduced", "session", "stress2", "information1",
         "information2", "vsReduced1", "vsReduced2", "vsAlways", "expansion")
CLOCKS = 11
MISSING, CASH, EARLY = -2, -1, 0


def observe(days, data, archive, history, deps=None):
    for r in v.observe(days, data, archive, history):
        day, n, start = r["day"], r["minutes"], r["startUtcMs"]
        r["slots"] = []
        r.update(dict.fromkeys(("expected", "controlForecast", *ARMS,
                                *(k+s for k in ARMS for s in ("Active", "Index")))))
        if deps is not None and deps.get(day, {}).get("state") != "Candidate":
            for key in (*v.FEATURES, "spreadT", "entryOK", "exitOK", "exitSpread",
                        "y", "cost", "buy", "sell", "up", "down"):
                r[key] = None
        elif n:
            c.check(n in (210, 390), "Calendar length")
            bars = [None if j in v.fs.CASH_HALTS.get(day, ()) else data[start+j*MIN]
                    for j in range(n)]
            known = all(r[k] is not None for k in (*v.FEATURES, "spreadT"))
            for t in range(60, n, 30):
                block = bars[t-31:t]
                known = known and all(block)
                marks = [v.mid(b) for b in block] if known else []
                slot = dict(day=day, decisionMs=start+t*MIN, entryMs=start+(t+1)*MIN,
                            remaining=n-t, prefix=int(known),
                            update=v.log_return(marks[0], marks[-1]) if known else None,
                            updateRV=v.volatility(marks) if known else None,
                            spread=v.spread(block[-1]), **v.outcomes(bars[t-30:]),
                            expected=None, delayed=None, updated=None)
                r["slots"].append(slot)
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
    shape = (len(rows), CLOCKS)
    d.design = np.zeros((*shape, len(NAMES)))
    d.prefix = np.zeros(shape, dtype=bool)
    d.needed = np.zeros(shape, dtype=bool)
    d.spread = np.full(shape, np.nan)
    d.buy = np.full(shape, np.nan)
    # [1, six predictors, gross return, closing spread]. Sum only trainable clocks.
    d.stats = np.zeros((len(rows), 9, 9))
    d.labels = np.zeros(len(rows), dtype=int)
    for i, r in enumerate(rows):
        for j, z in enumerate(r["slots"]):
            d.needed[i, j] = True
            if not z["prefix"]:
                continue
            d.prefix[i, j] = True
            x = [r[k] for k in NAMES[:3]] + [z[k] for k in NAMES[3:]]
            d.design[i, j] = x
            d.spread[i, j] = z["spread"]
            if z["buy"] is not None:
                d.buy[i, j] = z["buy"]
                u = [1., *x, z["y"], z["exitSpread"]]
                d.stats[i] += np.outer(u, u)
                d.labels[i] += 1
        d.stats[i] /= max(d.labels[i], 1)
    c.check(np.isfinite(d.stats).all() and np.all(~d.available | d.needed.any(1)),
            "Initial eligibility")
    return d


def pooled(stats, weights):
    """Day averages of raw second moments preserve the average-loss Ridge scale."""
    gram = (weights @ stats.reshape(len(stats), -1)).reshape(-1, 9, 9)
    c.check((gram[:, 0, 0] > 0).all(), "Empty pooled training")
    gram /= gram[:, :1, :1]
    mean = gram[:, 0]
    cov = gram - mean[:, :, None]*mean[:, None, :]
    fits = []
    for stop in (5, 7):
        sl = slice(1, stop)
        variance = cov.diagonal(axis1=1, axis2=2)[:, sl]
        sd = np.sqrt(np.maximum(variance, 0.))
        sd[sd == 0] = 1
        lhs = cov[:, sl, sl]/sd[:, None, :]/sd[:, :, None] + np.eye(stop-1)
        rhs = cov[:, sl, 7]/sd
        beta = np.linalg.solve(lhs, rhs[:, :, None])[:, :, 0]
        fits.append((mean[:, 7], mean[:, sl], sd, beta))
    return fits, mean[:, 8]


def forecasts(d, year, weights):
    train = (d.year < year) & d.valid
    ids = np.flatnonzero((d.year == year) & d.available)
    wi = weights[:, train]
    initial = v.ridge(d.x[train, 3:], d.y[train], wi)
    early = v.predict(initial, d.x[ids, 3:])
    exit_mean = wi @ d.exitSpread[train] / wi.sum(1)
    cost = (d.spreadT[ids]+exit_mean[:, None])/2
    end = np.searchsorted(d.year, year)
    fits, close = pooled(d.stats[:end], weights[:, :end])
    late_cost = (d.spread[ids]+close[:, None, None])/2
    prices = [cost, late_cost, late_cost]
    forecasts = [early]
    for alpha, mu, sd, beta in fits:
        b = beta/sd
        design = d.design[ids, :, :b.shape[1]].reshape(-1, b.shape[1])
        predictions = (b @ design.T) + (alpha-(b*mu).sum(1))[:, None]
        forecasts.append(predictions.reshape(late_cost.shape))
    return ids, [initial, *fits], (exit_mean, close, close), prices, forecasts


def first_choice(early, needed, prefix, hit):
    """First unknown blocks later decisions. The outcome never enters this function."""
    stop = needed & (~prefix | hit)
    first = stop.argmax(2)
    observed = np.take_along_axis(prefix[None], first[:, :, None], axis=2)[:, :, 0]
    later = np.where(stop.any(2), np.where(observed, first+1, MISSING), CASH)
    return np.where(early, EARLY, later)


def outcomes(choice, initial, late):
    selected = np.take_along_axis(late[None], np.maximum(choice-1, 0)[:, :, None], 2)[:, :, 0]
    return np.where(choice == MISSING, np.nan, np.where(choice == CASH, 0.,
                    np.where(choice == EARLY, initial, selected)))


def record(d, year, ids, fits, close, prices, preds, choices, models):
    train = d.year < year
    for k, (arm, fit) in enumerate(zip(ARMS, fits, strict=True)):
        alpha, mu, sd, beta = fit
        counts = d.labels[train] if k else d.valid[train]
        model = dict(cycle=year, arm=arm, cutoff=f"{year}-12-01", labels=int(counts.sum()),
                     days=int(np.count_nonzero(counts)),
                     opened=sum(r["cycle"] < year and r["minutes"] > 0 for r in d.rows),
                     intercept=alpha[0], exitMean=close[k][0])
        for key, x in zip(("mean", "sd", "beta"), (mu, sd, beta)):
            for j, name in enumerate(NAMES):
                model[key+"_"+name] = x[0, j] if j < x.shape[1] else None
        models.append(model)
    for j, i in enumerate(ids):
        r = d.rows[i]
        r.update(expected=prices[0][0, j], controlForecast=preds[0][0, j])
        for arm, choice in zip(ARMS, choices, strict=True):
            index = int(choice[0, j])
            r[arm+"Index"] = index
            if index == MISSING:
                continue
            r[arm+"Active"] = int(index >= EARLY)
            r[arm] = 0. if index == CASH else (r if index == EARLY else r["slots"][index-1])["buy"]
        if r["controlIndex"] == CASH:
            for m, slot in enumerate(r["slots"]):
                if slot["prefix"]:
                    slot.update(expected=prices[1][0, j, m], delayed=preds[1][0, j, m],
                                updated=preds[2][0, j, m])


def evaluate(d, years, weights, models=None):
    sums = np.zeros((len(weights), len(TERMS)))
    counts = np.zeros_like(sums)
    for year in years:
        ids, fits, close, prices, preds = forecasts(d, year, weights)
        early, *hits = [opening.decide(x, k) for x, k in zip(preds, prices, strict=True)]
        choices = [np.where(early, EARLY, CASH)]
        for hit in hits:
            choices.append(first_choice(early, d.needed[ids], d.prefix[ids], hit))
        if models is not None:
            record(d, year, ids, fits, close, prices, preds, choices, models)
        w = weights[:, ids]
        buy = d.y[ids]-d.cost[ids]
        base = np.where(early, buy, 0.)
        a, b = [outcomes(x, buy, d.buy[ids]) for x in choices[1:]]
        diff = b-a
        active = choices[2] >= EARLY
        switch = active.astype(float)-(choices[1] >= EARLY)
        added = choices[2] > EARLY
        for j, x in enumerate((diff, b-base, b, b-2*active, diff-switch, diff-2*switch,
                               b-base-added, b-base-2*added, b-buy, a-base)):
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



def metrics(rows, arm):
    projected = []
    for r in rows:
        x = dict(r, stage="Initial")
        index = r.get(arm+"Index")
        if index and index > EARLY:
            z = r["slots"][index-1]
            x.update(stage="Review", lateY=z["y"], lateCost=z["cost"], lateDown=z["down"],
                     lateEntryOK=z["entryOK"])
        projected.append(x)
    return waiting.metrics(projected, arm)


def paired(rows, arm, ref):
    common = [r for r in rows if r[arm] is not None and r[ref] is not None]
    added, removed, changed = [], [], []
    for r in common:
        if r[arm+"Active"] and not r[ref+"Active"]:
            added.append(r[arm])
        elif r[ref+"Active"] and not r[arm+"Active"]:
            removed.append(r[ref])
        elif r[arm+"Index"] != r[ref+"Index"]:
            changed.append(r[arm]-r[ref])
    total = sum(r[arm]-r[ref] for r in common)
    c.check(abs(total-sum(added)+sum(removed)-sum(changed)) < 1e-7, "Switch accounting")
    n = len(common)
    switch = len(added)-len(removed)
    return dict(paired=n, added=len(added), removed=len(removed), changed=len(changed),
                addedBp=sum(added), forgoneBp=sum(removed), changedBp=sum(changed),
                deltaBp=total if n else None, increment=opening.ratio(total, n),
                increment1=opening.ratio(total-switch, n), increment2=opening.ratio(total-2*switch, n))


def bridge(rows, arm):
    groups = defaultdict(list)
    for r in rows:
        if r["controlActive"] != 0 or r["buy"] is None:
            continue
        for i, z in enumerate(r["slots"], 1):
            if z["prefix"] and z["buy"] is not None:
                groups[r["cycle"], r["minutes"], i].append((r, z, int(i == r[arm+"Index"])))
    sums = defaultdict(float)
    for part in groups.values():
        p = sum(a for _, _, a in part)/len(part)
        for r, z, a in part:
            sums["exposure"] += p*r["buy"]
            sums["timing"] += p*(z["buy"]-r["buy"])
            sums["gross"] += (a-p)*z["y"]
            sums["cost"] -= (a-p)*z["cost"]
            sums["actual"] += a*z["buy"]
            sums["buys"] += a
    equivalent = sums["exposure"]+sums["timing"]
    selection = sums["gross"]+sums["cost"]
    c.check(abs(equivalent+selection-sums["actual"]) < 1e-7, "Equivalent exposure")
    added = sum(r[arm]-r["control"] for r in rows if r[arm] is not None)
    return dict(arm=arm, matchedBuys=int(sums["buys"]), exposure=sums["exposure"],
                timing=sums["timing"], equivalent=equivalent, grossSelection=sums["gross"],
                costSelection=sums["cost"], selection=selection, matched=sums["actual"],
                outside=added-sums["actual"], added=added)


def calibration(rows, arm, accepted):
    values = []
    for r in rows:
        if r["controlActive"] != 0:
            continue
        slots = [z for j, z in enumerate(r["slots"], 1) if z[arm] is not None
                 and z["buy"] is not None and (not accepted or j == r[arm+"Index"])]
        values.extend((z[arm]-z["expected"], z["buy"], 1/len(slots)) for z in slots)
    stats = dict(scope="FirstLate" if accepted else "Potential", arm=arm, clocks=len(values),
                 sessions=0, predicted=None, realized=None, bias=None, rmse=None, corr=None)
    if values:
        x, y, w = np.array(values).T
        stats["sessions"] = round(w.sum())
        w /= w.sum()
        u, z = x-w@x, y-w@y
        denom = np.sqrt((w@u**2)*(w@z**2))
        stats.update(predicted=w@x, realized=w@y, bias=w@(x-y), rmse=np.sqrt(w@(x-y)**2),
                     corr=opening.ratio(w@(u*z), denom))
    return stats


def blocks(rows):
    chunks = []
    for year in sorted({r["cycle"] for r in rows}):
        fold = [r for r in rows if r["cycle"] == year]
        chunks.extend(fold[i:i+5] for i in range(0, len(fold)-4, 5))
    total = late = discordant = 0
    for chunk in chunks:
        known = [r for r in chunk if r["updated"] is not None]
        total += any(r["updatedActive"] for r in known)
        late += any(r["updatedIndex"] > EARLY for r in known)
        discordant += any(r["delayed"] is not None and r["delayedIndex"] != r["updatedIndex"]
                          for r in known)
    return dict(total=total, late=late, discordant=discordant)


def summarize(result, test, sample, years, point):
    for label, rows in opening.groups(test, years):
        key = dict(sample=sample, period=label)
        waits = [r for r in rows if r["controlActive"] == 0]
        for arm in (*ARMS, "always"):
            result["periods"].append(dict(**key, **metrics(rows, arm)))
        for arm in ARMS[1:]:
            result["reviews"].append(dict(**key, **metrics(waits, arm)))
        pairs = [paired(rows, "updated", k) for k in ("delayed", "control")]
        pairs.append(paired(rows, "delayed", "control"))
        for name, pair in zip(("information", "vsReduced", "expansion"), pairs):
            result["paired"].append(dict(**key, metric=name, **pair))
        if label != "All" and not label.startswith("C"):
            continue
        cohort = [r for r in test if label == "All" or "C"+str(r["cycle"]) == label]
        result["blocks"].append(dict(**key, **blocks(cohort)))
        for arm in ARMS[1:]:
            result["attribution"].append(dict(**key, **bridge(rows, arm)))
            for accepted in (False, True):
                result["calibration"].append(dict(**key, **calibration(rows, arm, accepted)))
            for i in range(CLOCKS+1):
                part = [r for r in rows if r[arm+"Index"] == i]
                m = 601+30*i
                result["first"].append(dict(**key, entryET=f"{m//60:02}:{m%60:02}",
                                            **metrics(part, arm)))
        both = [r for r in rows if r["updated"] is not None and r["buy"] is not None]
        always = v.avg([r["updated"]-r["buy"] for r in both])
        joint = [r for r in rows if r["updated"] is not None and r["delayed"] is not None]
        means = [v.avg([r[k] for r in joint]) for k in ARMS]
        result["market"].append(dict(**key, common=len(both), vsAlways=always,
                                     always=v.avg([r["buy"] for r in both]),
                                     candidate=v.avg([r["updated"] for r in both]),
                                     triple=len(joint), reduced=means[0], sequential=means[1],
                                     updated=means[2]))
        if label == "All":
            stats = metrics(rows, "updated")
            info, gain, expansion = pairs
            expected = [info["increment"], gain["increment"], stats["session"], stats["session2"],
                        info["increment1"], info["increment2"], gain["increment1"], gain["increment2"],
                        always, expansion["increment"]]
            c.check(np.allclose(point, expected, atol=1e-8, rtol=0), "Ledger reconciliation")
    for base, term in (("delayed", "information"), ("control", "vsReduced")):
        for row in opening.robustness(waiting.comparison(test, base)):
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
        c.check(sum(bool(r["controlActive"]) for r in test) ==
                {"Original":113, "Recent":337}[sample], "Initial buys")
        result["models"].extend(dict(sample=sample, **m) for m in models)
        summarize(result, test, sample, years, point)
        guard()
        print("Reconciled", sample, flush=True)
        result["uncertainty"].extend(dict(sample=sample, **r) for r in intervals(d, years, point, guard))
    slots = [s for r in rows for s in r.pop("slots")]
    raw = encode(rows)+b"\n"+encode(slots)
    return {name+".tsv": encode(records) for name, records in result.items()}, raw


def freeze():
    pins = waiting.freeze()
    c.check(pins["sourceLF"]["nasdaq_value_of_waiting.py"] ==
            "39721a782b3529dfd68469b6b113b5146802a3f09ff2efff54492cc12a4bce32", "Reference")
    paths = (Path(__file__), annual.ROOT/"tests/tools/test_nasdaq_sequential_opportunity.py",
             DOC/"contract.md")
    sources = {p.name: prior.lf(p) for p in paths}
    c.check(sources["contract.md"] == PIN, "Contract drift")
    return dict(sourceLF=sources, prior=pins, status="CoverageBlocked")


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
