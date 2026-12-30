"""Economic Decision-Focused Learning V1. Offline, exposed Development only."""
from collections import defaultdict
from datetime import datetime, timezone
from pathlib import Path
import time

import nasdaq_prior_location as base
from nasdaq_prior_location import annual, c, corr, encode, monitor, np, p, prior, ranks, v

DOC = base.DOC.parent / "nasdaq-decision-focused-learning-v1"
PRIVATE = annual.HOME / "MoneyWay-Decision-f416976e"
PIN = "29526277cca8a47cad4156faa3049996c511aa688bb127272b4b64a22804207c"
ARMS = {"control": "Reduced", "utility": "UtilityRidge", "decision": "Decision"}
TERMS = ("increment", "objectiveAndCost", "learning", "session", "session1", "session2",
         "increment1", "increment2", "vsAlways", "selection")
MARGIN = 2.


def economic_weights(u, counts):
    mass = counts * np.abs(u)
    c.check(np.all(mass[:, u > 0].sum(1) > 0) and np.all(mass[:, u < 0].sum(1) > 0),
            "Missing economic class")
    return mass / mass.sum(1, keepdims=True)


def objective(s, target, w, beta):
    return (w * (np.logaddexp(0., s) - target*s)).sum(1) + (beta**2).sum(1)/8


def logistic(x, u, counts, scale):
    """Batched Newton solves. Training multiplicities set scale, economic weights set loss."""
    mu, sd = scale
    z = (x[None, :, :] - mu[:, None, :]) / sd[:, None, :]
    z = np.concatenate((np.ones((*counts.shape, 1)), z), axis=2)
    w = economic_weights(u, counts)
    target = (u > 0).astype(float)
    theta = np.zeros((len(w), z.shape[2]))
    penalty = np.eye(z.shape[2]) / 4
    penalty[0, 0] = 0.
    for step in range(31):
        score = (z @ theta[:, :, None])[:, :, 0]
        prob = 1 / (1 + np.exp(-score))
        grad = (w*(prob-target))[:, None, :] @ z
        grad = grad[:, 0, :] + theta @ penalty
        error = np.max(np.abs(grad), axis=1)
        c.check(np.isfinite(error).all(), "Non-finite logistic gradient")
        if error.max() <= 1e-10:
            fit = (theta[:, 0], mu, sd, theta[:, 1:])
            return fit, dict(steps=step, gradient=float(error.max()),
                             loss=objective(score, target, w, fit[-1])[0],
                             kish=1/(w[0] @ w[0]))
        if step < 30:
            curvature = w * prob * (1-prob)
            hessian = z.transpose(0, 2, 1) @ (z * curvature[:, :, None]) + penalty
            theta -= np.linalg.solve(hessian, grad[:, :, None])[:, :, 0]
    raise RuntimeError("Newton failed to converge")


def forecast(d, year, weights):
    train = (d.year < year) & d.valid
    ids = np.flatnonzero((d.year == year) & d.available)
    counts = weights[:, train]
    c.check(np.all(counts.sum(1) > 0), "Empty training sample")
    x, y = d.x[train, 3:], d.y[train]
    u = y - d.cost[train] - MARGIN
    control = v.ridge(x, y, counts)
    utility = v.ridge(x, u, counts)
    decision, info = logistic(x, u, counts, utility[1:3])
    exit_mean = counts @ d.exitSpread[train] / counts.sum(1)
    expected = (d.spreadT[ids] + exit_mean[:, None])/2
    fits = (control, utility, decision)
    scores = [v.predict(fit, d.x[ids, 3:]) for fit in fits]
    c.check(all(np.isfinite(s).all() for s in [*scores, expected]), "Invalid forecast")
    return ids, expected, scores, fits, info


def policies(scores, expected):
    reduced, utility, decision = scores
    return p.decide(reduced, expected), utility > 0., decision > 0.


def record(d, year, bundle, flags, values, models):
    ids, expected, scores, fits, info = bundle
    train = d.year < year
    opened = sum(bool(r["minutes"]) for r in d.rows if r["cycle"] < year)
    for k, fit, score, active, value in zip(ARMS, fits, scores, flags, values, strict=True):
        blocks = (d.year == year).nonzero()[0]
        observed = np.zeros(len(d.rows), bool)
        observed[ids] = active[0] & d.valid[ids]
        n = sum(observed[blocks[i:i+5]].any() for i in range(0, len(blocks)-4, 5))
        row = dict(cycle=year, arm=ARMS[k], opened=opened, labels=int((train & d.valid).sum()),
                   blocks=int(n), intercept=fit[0][0])
        for name, a, b, beta in zip(v.FEATURES[3:], fit[1][0], fit[2][0], fit[3][0], strict=True):
            row.update({"mean_"+name:a, "scale_"+name:b, "beta_"+name:beta})
        row.update(info if k == "decision" else dict.fromkeys(info))
        models.append(row)
        for j, i in enumerate(ids):
            r = d.rows[i]
            r.update(expected=expected[0, j])
            r[k+"Forecast"] = score[0, j]
            r[k+"Active"] = int(active[0, j])
            r[k] = value[0, j] if np.isfinite(value[0, j]) else None
            if d.valid[i]:
                c.check(abs(r["y"]-r["cost"]-r["buy"]) < 1e-8, "Bilateral identity")


def evaluate(d, years, weights, models=None):
    totals = np.zeros((len(weights), len(TERMS), 2))
    for year in years:
        bundle = forecast(d, year, weights)
        ids, expected, scores = bundle[:3]
        flags = policies(scores, expected)
        buy = d.y[ids] - d.cost[ids]
        values = [np.where(active, buy, 0.) for active in flags]
        a, b, f = values
        w = weights[:, ids]
        common = d.valid[ids]
        count = (w*common).sum(1)
        share = np.divide((w*(common & flags[2])).sum(1), count,
                          out=np.zeros_like(count), where=count > 0)
        change = flags[2].astype(float) - flags[0]
        series = (f-a, b-a, f-b, f, f-flags[2], f-2*flags[2], f-a-change, f-a-2*change,
                  f-buy, f-share[:, None]*buy)
        for j, x in enumerate(series):
            valid = np.isfinite(x)
            totals[:, j, 0] += (w*np.where(valid, x, 0.)).sum(1)
            totals[:, j, 1] += (w*valid).sum(1)
        if models is not None:
            record(d, year, bundle, flags, values, models)
    with np.errstate(invalid="ignore", divide="ignore"):
        return totals[:, :, 0]/totals[:, :, 1]


def intervals(d, years, point, guard, reps=4999):
    sizes = d.sizes[:years[-1]-annual.YEARS[0]+1]
    for block in (5, 10):
        rng = np.random.Generator(np.random.PCG64(20261203))
        draws = []
        for first in range(0, reps, 64):
            guard()
            n = min(64, reps-first)
            weights = np.zeros((n, len(d.rows)))
            offset = 0
            for size in sizes:
                starts = rng.integers(size-block+1, size=(n, (size+block-1)//block))
                idx = (starts[:, :, None]+np.arange(block)).reshape(n, -1)[:, :size]
                np.add.at(weights, (np.arange(n)[:, None], idx+offset), 1)
                offset += size
            draws.append(evaluate(d, years, weights))
        for term, theta, x in zip(TERMS, point, np.vstack(draws).T, strict=True):
            valid = x[np.isfinite(x)]
            c.check(len(valid) > 1, "Undefined bootstrap")
            se = float(np.std(valid, ddof=1))
            lo, hi = 2*theta-np.percentile(valid, [95, 5])
            yield dict(block=block, metric=term, estimate=theta, undefined=reps-len(valid),
                       lower95=lo, upper95=hi, se=se, mde80=2.486475*se)
        print("Completed blocks", years[0], block, reps, flush=True)

def comparison(rows, a, b):
    """Map arms to the sealed paired, market and concentration accounting functions."""
    return [dict(r, control=r[a], controlActive=r[a+"Active"], path=r[b],
                 pathActive=r[b+"Active"]) for r in rows]


def metrics(rows, k):
    stats = p.metrics(rows, k)
    trades = [r[k] for r in rows if r[k+"Active"] and r[k] is not None]
    stats.update(arm=ARMS[k], meanWin=v.avg([x for x in trades if x > 0]),
                 meanLoss=v.avg([x for x in trades if x < 0]),
                 flat=sum(x == 0 for x in trades), hit=p.ratio(stats["wins"], len(trades)))
    return stats


def attribution(rows):
    for name, a, b in (("Retained", 1, 1), ("Added", 0, 1), ("Omitted", 1, 0), ("Neither", 0, 0)):
        group = [r for r in rows if r["controlActive"] == a and r["pathActive"] == b]
        valid = [r for r in group if r["buy"] is not None]
        gains = sum(max(0., r["buy"]) for r in valid)
        losses = sum(max(0., -r["buy"]) for r in valid)
        gross = sum(r["y"] for r in valid)
        cost = sum(r["cost"] for r in valid)
        c.check(abs(gross-cost-gains+losses) < 1e-7, "Crossing")
        yield dict(change=name, decisions=len(group), resolved=len(valid),
                   wins=sum(r["buy"] > 0 for r in valid), losses=sum(r["buy"] < 0 for r in valid),
                   grossBp=gross if valid else None, costBp=cost if valid else None,
                   gainsBp=gains if valid else None, lossMagnitudeBp=losses if valid else None,
                   buyBp=gains-losses if valid else None,
                   contributionBp=(b-a)*(gains-losses) if valid else None)


def diagnostics(rows, k):
    valid = [r for r in rows if r[k+"Active"] is not None and r["buy"] is not None]
    score = np.array([r[k+"Forecast"] - (r["expected"]+MARGIN if k=="control" else 0.)
                      for r in valid])
    u = np.array([r["buy"]-MARGIN for r in valid])
    active = np.array([bool(r[k+"Active"]) for r in valid])
    error = (u > 0) != active
    w = np.full(len(u), 1/len(u))
    return dict(arm=ARMS[k], common=len(u), signAccuracy=float((~error).mean()),
                regretShare=p.ratio(abs(u[error]).sum(), abs(u).sum()),
                pearson=corr(score, u, w), spearman=corr(ranks(score, w), ranks(u, w), w))


def bridge(rows):
    known = [r for r in rows if all(r[k] is not None for k in ARMS)]
    a, b, f = (sum(r[k] for r in known) for k in ARMS)
    return dict(common=len(known), objectiveAndCost=p.ratio(b-a, len(known)),
                learning=p.ratio(f-b, len(known)), increment=p.ratio(f-a, len(known)))


def reports(d, guard):
    out = defaultdict(list)
    for sample, years in p.WINDOWS.items():
        models = []
        point = evaluate(d, years, np.ones((1, len(d.rows))), models)[0]
        test = [r for r in d.rows if r["cycle"] in years]
        p.verify(sample, test)
        c.check(sum(r["controlActive"] == 1 for r in test) ==
                {"Original":113, "Recent":337}[sample], "Reduced BUY")
        print("Reconciled", sample, flush=True)
        out["models"].extend(dict(sample=sample, **r) for r in models)
        for label, part in base.groups(test, years):
            header = dict(sample=sample, period=label)
            stats = {k:metrics(part, k) for k in ARMS}
            out["periods"].extend(dict(**header, **s) for s in stats.values())
            pairs = {}
            for a, b, name in (("control","decision","increment"), ("control","utility","objectiveAndCost"),
                               ("utility","decision","learning")):
                pair = pairs[name] = p.paired(comparison(part, a, b))
                out["paired"].append(dict(**header, contrast=name, **pair))
            if label != "All" and not label.startswith("C"):
                continue
            joint = comparison(part, "control", "decision")
            cash = p.market(joint)
            cash["candidate"] = cash.pop("path")
            out["references"].append(dict(**header, **cash))
            out["bridge"].append(dict(**header, **bridge(part)))
            split = list(attribution(joint))
            pair = pairs["increment"]
            c.check(abs(sum(z["contributionBp"] or 0 for z in split)-pair["deltaBp"]) < 1e-7,
                    "Switched decisions")
            out["changes"].extend(dict(**header, **r) for r in split)
            out["diagnostics"].extend(dict(**header, **diagnostics(part, k)) for k in ARMS)
            if label == "All":
                s = stats["decision"]
                expected = [pair["increment"], pairs["objectiveAndCost"]["increment"],
                            pairs["learning"]["increment"], s["session"], s["session1"], s["session2"],
                            pair["increment1"], pair["increment2"], cash["vsAlwaysBuy"], cash["selection"]]
                c.check(np.allclose(point, expected, rtol=0, atol=1e-8), "Point estimates")
                for r in p.robustness(joint):
                    if r["metric"] == "path":
                        r["metric"] = "candidate"
                    out["sensitivity"].append(dict(sample=sample, **r))
        out["uncertainty"].extend(dict(sample=sample, **z) for z in intervals(d, years, point, guard))
    return {name+".tsv":encode(records) for name, records in out.items()}, encode(d.rows)


def inventory(guard):
    rows, _ = annual.observations(guard)
    for r in rows:
        r.setdefault("scope", "Original")
        r["expected"] = None
        for k in ARMS:
            r.update(dict.fromkeys((k, k+"Forecast", k+"Active")))
    d = annual.dataset(rows)
    base.coverage(d)
    return d


def freeze():
    ref = base.freeze()
    c.check(ref["sourceLF"]["nasdaq_prior_location.py"] ==
            "df0ffdb33fb4dc1c2f38cde09cb4097fbfba0e7ae3e02a2d95f69f2ce68ca78b", "Prior evaluator")
    files = (Path(__file__), DOC/"contract.md", annual.ROOT/"tests/tools/test_nasdaq_decision_focused.py")
    hashes = {f.name: prior.lf(f) for f in files}
    c.check(hashes["contract.md"] == PIN, "Contract drift")
    return dict(sourceLF=hashes, prior=ref, status="CoverageBlocked")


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
        d = inventory(guard)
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
