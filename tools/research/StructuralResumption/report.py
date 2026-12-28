"""Aggregate only paired, reconciled reports. No access to quote files or evaluator."""
from collections import Counter
from datetime import datetime
from itertools import groupby
import json
import math
from statistics import correlation, mean, median
import sys

from execute import VAULT, PASSES, PLAN, audit, c, local, package, monitor

sys.path.insert(0, str(VAULT / "stats"))
import numpy as np

REPORT = audit.DOC / "nasdaq-structural-resumption-economic-v1"


def observations():
    spec = package()
    proof = json.loads(c.read(VAULT / "verified.json"))
    c.check(proof["freeze"] == c.digest(c.read(PLAN)), "Release")
    for name in PASSES:
        c.check(c.digest(c.read(VAULT / (name+".jsonl"))) == proof[name]["sha256"] == proof["primary"]["sha256"],
                "Trace integrity")
    mask = audit.checked_table(audit.OUTPUT / "sessions.tsv", spec["evidenceSha256Utf8Lf"]["sessions.tsv"])
    with (VAULT / "primary.jsonl").open() as stream:
        for i, (line, row) in enumerate(zip(stream, mask, strict=True)):
            item = json.loads(line)
            c.check(row["dayBogota"] == item["date"], "Calendar")
            x = item["result"]
            t = x["Trade"] or {}
            entry = t.get("EntryUtc")
            value = t.get("GrossR")
            yield dict(day=item["date"], cycle=row["cycle"], month=item["date"][:7],
                       main=row["prefixStatus"] == "Eligible", x=x, t=t, opened=entry is not None,
                       value=value, known=value is not None or x["State"] == "NoTrade",
                       gap=row["firstGapOpen"], index=i)


def ratio(a, b):
    return a / b if b else None


def stats(rows):
    unknown = sum(not d["known"] for d in rows)
    known = len(rows)-unknown
    values = [d["value"] for d in rows if d["value"] is not None]
    count = len(values)
    opened = sum(d["opened"] for d in rows)
    wins = [v for v in values if v > 0]
    losses = [v for v in values if v < 0]
    s = math.fsum(values)
    high = equity = dd = 0
    streak = longest = 0
    for v in values:
        equity += v
        high = max(equity, high)
        dd = max(dd, high-equity)
        streak = streak+1 if v < 0 else 0
        longest = max(longest, streak)
    return dict(N=len(rows), main=sum(r["main"] for r in rows), K=known, U=unknown, abstain=known-count,
                opened=opened, censored=opened-count, wins=len(wins), losses=len(losses),
                per20=ratio(20*opened, len(rows)), S=s if known else None, observed=ratio(s, known),
                breakEvenUnknown=ratio(-s, unknown) if known else None, perTrade=ratio(s, count),
                PF=ratio(sum(wins), -sum(losses)), DD=dd if count else None, losingRun=longest if count else None)


def bootstrap(rows, length, repetitions=49999):
    # Draw once per length in the original calendar, retaining unknowns and the fixed prefix mask.
    n = len(rows)
    rng = np.random.Generator(np.random.PCG64(20261203))
    starts = rng.integers(0, n-length+1, size=(repetitions, math.ceil(n/length)), dtype=np.int32)
    digest = c.digest(starts.astype("<i4", copy=False).tobytes())
    values = np.array([r["value"] if r["value"] is not None else np.nan for r in rows])
    metrics = []
    for group in ("main", "calendar"):
        mask = np.array([r["main"] or group == "calendar" for r in rows])
        known = mask & np.array([r["known"] for r in rows])
        resolved = mask & np.isfinite(values)
        # Additive sums only. Neither denominator includes an unresolved observation.
        contributions = np.where(resolved, values, 0.)
        actual = stats([r for r, use in zip(rows, mask) if use])
        batches = []
        for i in range(0, repetitions, 256):
            idx = (starts[i:i+256, :, None]+np.arange(length)).reshape(-1, starts.shape[1]*length)[:, :n]
            sample = contributions[idx]
            s = sample.sum(axis=1)
            gains = np.maximum(sample, 0).sum(axis=1)
            losses = -np.minimum(sample, 0).sum(axis=1)
            path = sample.cumsum(axis=1)
            drawdown = (np.maximum(0, np.maximum.accumulate(path, axis=1))-path).max(axis=1)
            count = resolved[idx].sum(axis=1)
            with np.errstate(divide="ignore", invalid="ignore"):
                batches.append(np.column_stack((s/known[idx].sum(axis=1), s/count,
                                               gains/losses, np.where(count, drawdown, np.nan))))
            if i % 4096 == 0:
                monitor.resources()
        for name, dist in zip(("observed", "perTrade", "PF", "DD"), np.vstack(batches).T, strict=True):
            valid = np.sort(dist[np.isfinite(dist)])
            theta = actual[name]
            def bound(p):
                return 2*theta-valid[math.ceil(p*len(valid))-1] if len(valid) and theta is not None else None
            metrics.append(dict(group=group, length=length, metric=name, estimate=theta, lowOne=bound(.95),
                                highOne=bound(.05), low95=bound(.975), high95=bound(.025),
                                undefined=repetitions-len(valid), startsSha256=digest))
    return metrics


def fmt(value):
    if value is None:
        return "ND"
    return f"{value:.8f}" if isinstance(value, float) else value


def emit(name, rows):
    data = audit.table([{k: fmt(v) for k, v in row.items()} for row in rows])
    path = REPORT / (name+".tsv")
    if not path.exists():
        c.write(path, data)
    c.check(c.read(path).replace(b"\r\n", b"\n") == data, "Report drift " + name)
    print(name, len(rows), c.digest(data))


def ledger(rows):
    equity = peak = 0
    for r in rows:
        x = r["x"]
        t = r["t"]
        settled = r["value"] is not None
        if settled:
            equity += r["value"]
            peak = max(equity, peak)
        yield dict(day=r["day"], cycle=r["cycle"], partition="main" if r["main"] else "appendix",
                   firstPrefixGap=r["gap"], through=local(x["EvidenceThroughUtc"]), known=local(x["KnownUtc"]),
                   state=x["State"], reason=x["Reason"], open=local(t["EntryUtc"]) if r["opened"] else "-",
                   direction=("BUY" if t["Direction"] == 0 else "SELL") if r["opened"] else "-",
                   grossR=r["value"], equityKnownR=equity if settled else None, ddKnownR=peak-equity if settled else None,
                   mfeMin=x["MfeFloorR"], mfeMax=x["MfeCeilingR"], maeMin=x["MaeFloorR"], maeMax=x["MaeCeilingR"])


def periods(rows):
    months = sorted({d["month"] for d in rows})
    for group, size in (("month", 1), ("semester", 6), ("cycle", 12), ("half", 18), ("total", 36)):
        for i in range(0, len(months), size):
            interval = months[i:i+size]
            sub = [r for r in rows if r["month"] in interval]
            for partition in ("main", "appendix", "calendar"):
                cut = [r for r in sub if partition == "calendar" or r["main"] == (partition == "main")]
                yield dict(group=group, start=interval[0], end=interval[-1], partition=partition, **stats(cut))


def diagnostics(rows):
    main = [r for r in rows if r["main"]]
    closed = [r for r in main if r["value"] is not None]
    pos = sorted((r for r in closed if r["value"] > 0), key=lambda r: -r["value"])
    neg = [r for r in closed if r["value"] < 0]
    monthly = [r for r in periods(rows) if r["group"] == "month" and r["partition"] == "calendar"]
    best = max(monthly, key=lambda r: r["S"])
    total = stats(main)["S"]
    win = sum(r["value"] for r in pos)
    for name, sub in (("withoutWinner", [r for r in main if r != pos[0]]),
                      ("withoutMonth", [r for r in main if r["month"] != best["start"]])):
        print(name, stats(sub))
    print("best", pos[0]["day"], pos[0]["value"], best["start"], best["S"],
          "weights", pos[0]["value"]/win, sum(r["value"] for r in pos[:3])/win)
    print("informative", sum(any(r["value"] is not None for r in rows[i:i+5]) for i in range(0,len(rows)-4,5)))
    print("sensitivity", [(total-f*len(closed), total/len(closed)-f) for f in (.05,.10)])
    for name, sub in (("all", monthly), ("active", [m for m in monthly if m["opened"]]),
                      ("complete", [m for m in monthly if not m["U"] and m["opened"]])):
        values = sorted(m["S"] for m in sub)
        print(name, len(values), [values[math.ceil(p*len(values))-1] for p in (.25,.75)], median(values),
              "sum", sum(values), "positive", sum(x > 0 for x in values), "negative", sum(x < 0 for x in values),
              "run", max((len(list(g)) for k,g in groupby((m["S"] < 0 for m in sub)) if k), default=0))
    print("no trades / incomplete", sum(not m["opened"] for m in monthly), sum(m["U"]>0 for m in monthly))
    for lag in (1, 5, 10):
        pairs = [(a["value"] or 0, b["value"] or 0) for a,b in zip(rows, rows[lag:])
                 if a["main"] and b["main"] and a["known"] and b["known"]]
        print("observed lag", lag, len(pairs), correlation(*zip(*pairs)))
    print("exit clocks", Counter(local(r["t"]["ExitEvidenceCloseUtc"])[:2] for r in closed))
    print("losing streaks",Counter(len(list(g)) for k,g in groupby((r["value"] < 0 for r in closed)) if k))
    print("reasons", Counter(r["x"]["Reason"] for r in main))
    for name, group in (("all", closed), ("wins", pos), ("losses", neg)):
        risk = [abs(r["t"]["Stop"]-r["t"]["EntryPrice"]) for r in group]
        reward = [abs(r["t"]["Target"]-r["t"]["EntryPrice"])/v for r,v in zip(group,risk)]
        signal = [next(e["Boundary"] for e in r["x"]["Events"] if e["Rule"] == "Reserve") for r in group]
        before = [abs(r["t"]["Target"]-s)/abs(r["t"]["Stop"]-s) for r,s in zip(group, signal)]
        print(name, "reserve median & change", median(before), sum(a>b for a,b in zip(before,reward)),
              Counter((a<1,b<1) for a,b in zip(before,reward)))
        print("median opening side difference / risk",
              median(r["x"]["OpeningAskMinusBid"]/v for r,v in zip(group,risk)))
        exposure = [(datetime.fromisoformat(r["t"]["ExitEvidenceCloseUtc"])-
                     datetime.fromisoformat(r["t"]["EntryUtc"])).total_seconds()/60 for r in group]
        print(name, "mean R", mean(r["value"] for r in group), "exposure", sum(exposure), median(exposure),
              "risk mean median",mean(risk),median(risk), "TP mean median <1",mean(reward),median(reward),
              sum(x<1 for x in reward))
        print({key:round(mean(r["x"][key] for r in group),6) for key in
               ("MfeFloorR","MfeCeilingR","MaeFloorR","MaeCeilingR","OpeningAskMinusBid","ExitBarCloseAskMinusBid")})
    print("clock min/max", min(local(r["t"]["ExitEvidenceCloseUtc"]) for r in closed),
          max(local(r["t"]["ExitEvidenceCloseUtc"]) for r in closed))


if __name__ == "__main__":
    monitor.guard(monitor.resources(), True)
    c.check(np.__version__ == "2.5.5", "Pinned statistics environment")
    rows = list(observations())
    REPORT.mkdir(exist_ok=True)
    emit("sessions", list(ledger(rows)))
    emit("periods", list(periods(rows)))
    emit("bootstrap", bootstrap(rows, 5)+bootstrap(rows, 10))
    diagnostics(rows)
