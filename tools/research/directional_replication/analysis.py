"""Offline estimation only. Read the new archive after full blind admission."""
import collections
from fractions import Fraction
import json
import os
from pathlib import Path
import statistics
import sys
import time

import custody as c
import monitor
from control import STATION as ST, HALT, Reference, coverage, release, RELEASE_SHA256

sys.path.insert(0, str(ST.parent / "nq-structural-resumption-v1-e507be86/stats"))
import numpy as np


c.check(np.__version__ == "2.5.5", "Statistical runtime drift")
HOME = Path(os.environ["LOCALAPPDATA"]) / "Programs/JForex4"
ROOT = ST / "quarantine"


def observe(days, mask, data):
    from primitives import opening
    prior = None
    rows = []
    for day, cycle, first, size in days:
        r = dict(day=day, cycle=cycle, state="Closed", status="Closed", y=None, up=None)
        if cycle >= 0:
            rows.append(r)
        if not size:
            continue
        bars = [data.get(k) for k in range(first, first+30)]
        prior, state = opening(bars, mask[first:first+30], prior)
        if cycle < 0:
            continue
        final = first+size-1
        r.update(state=state, status=state, missingInside=mask[first+30:final].count(0),
                 suspension=day == HALT)
        if state not in ("High", "Reference"):
            continue
        if not mask[final]:
            r["status"] = "MissingClose"
            continue
        b0, a0 = bars[-1][3:]
        b1, a1 = data[final][3:]
        c.check(0 < b0 <= a0 and 0 < b1 <= a1, "Crossed endpoints")
        signed = 10000*(b1-b0)/b0
        spread = 10000*max(a0-b0, a1-b1)/b0
        r.update(y=signed, up=int(signed > 0), spread=spread, adjusted=signed-spread,
                 proxy=10000*(b1-a0)/b0, status="Observed")
    return rows


def aggregate(rows):
    if not rows:
        return dict(n=0, mean=None, proxy=None, adjusted=None)
    avg = lambda key: float(sum(x[key] for x in rows)/len(rows))
    return dict(n=len(rows), mean=avg("y"), median=float(statistics.median(x["y"] for x in rows)),
                up=avg("up"), ties=sum(x["y"] == 0 for x in rows),
                spread=avg("spread"), adjusted=avg("adjusted"), proxy=avg("proxy"))


def summarize(rows):
    valid = [x for x in rows if x["y"] is not None]
    h, r = [[x for x in valid if x["state"] == k] for k in ("High", "Reference")]
    delta = float(statistics.mean(x["y"] for x in h)-statistics.mean(x["y"] for x in r)) if h and r else None
    return dict(nominal=len(rows), high=aggregate(h), reference=aggregate(r), unconditional=aggregate(valid),
                delta=delta, status=dict(collections.Counter(x["status"] for x in rows)),
                censoredByState=dict(collections.Counter(x["state"] for x in rows if x["status"] == "MissingClose")),
                interiorGaps=sum(bool(x.get("missingInside")) for x in rows))


def classify(bounds, vetoes):
    if any(lo is None or hi is None for lo, hi in bounds):
        return "Inconclusive", "Undefined"
    if all(hi <= 0 for _, hi in bounds):
        return "Unfavorable", "Unfavorable"
    if all(lo > 0 for lo, _ in bounds):
        return ("Unfavorable" if vetoes else "Favorable"), "Positive"
    return "Inconclusive", "Inconclusive"


def evaluate(rows, sample):
    from primitives import draws, interval
    whole = summarize(rows)
    by_year = [[r for r in rows if r["cycle"] == i] for i in range(7)]
    halves = [summarize([r for r in rows if (r["day"] < "2015-06-01") == left])
              for left in (True, False)]
    years = [summarize(g) for g in by_year]
    out = dict(overall=whole, cycles=years, halves=halves, verdict="Inconclusive")
    if any(x["delta"] is None for x in years+halves):
        return out
    for size, name in [(6, "semesters"), (1, "months")]:
        groups = collections.defaultdict(list)
        for r in rows:
            y, m = map(int, r["day"][:7].split("-"))
            groups[((y-2011)*12+m-12)//size].append(r)
        out[name] = {g[0]["day"][:7]: summarize(g) for g in groups.values()}
    weights = {r["day"]: r["y"]/(whole["high"]["n"] if r["state"] == "High"
                                  else -whole["reference"]["n"]) for r in rows if r["y"] is not None}
    for i, group in enumerate(by_year):
        years[i]["contribution"] = float(sum(weights.get(r["day"], 0) for r in group))
        years[i]["without"] = summarize([r for r in rows if r["cycle"] != i])["delta"]
    c.check(abs(sum(y["contribution"] for y in years)-whole["delta"]) < 1e-8, "Contribution drift")
    annual = [y["delta"] for y in years]
    out["heterogeneity"] = dict(low=min(annual), high=max(annual), sd=statistics.stdev(annual),
                                 positive=sum(y > 0 for y in annual), zero=annual.count(0),
                                 negative=sum(y < 0 for y in annual))
    vetoes = []
    for length, name in [(10, "day"), (7, "month")]:
        scores = collections.defaultdict(Fraction)
        for d, w in weights.items():
            scores[d[:length]] += w
        best = max(scores, key=scores.get)
        rest = summarize([r for r in rows if not r["day"].startswith(best)])
        out[name] = dict(removed=best, delta=rest["delta"])
        if rest["delta"] is None:
            return out
        if rest["delta"] <= 0:
            vetoes.append(name)
    for i, part in enumerate([whole]+halves):
        if i and part["delta"] <= 0:
            vetoes.append("half"+str(i))
        for key in ("adjusted", "proxy"):
            if part["high"][key] <= 0:
                vetoes.append(key+str(i))
    if whole["high"]["proxy"] <= whole["unconditional"]["proxy"]:
        vetoes.append("unconditional")
    bounds = []
    for length in (5, 10):
        sample()
        values = draws(rows, length, 49999)[:, 0]
        bounds.append(interval(whole["delta"], values, .05))
    verdict, sign = classify(bounds, vetoes)
    out.update(bounds=bounds, vetoes=vetoes, verdict=verdict, association=sign,
               belowPlanning=all(u is not None and u < 10 for _, u in bounds))
    return out


def extract(queries, ref, sample):
    wanted = set()
    for _, cycle, t, n in ref.days:
        if n:
            wanted.update(range(t, t+30))
            if cycle >= 0:
                wanted.add(t+n-1)
    data = {}
    for q in queries:
        sample()
        base = ROOT / f"{(q.seq+1)//2:02}.sealed"
        raw = c.read(base / (q.side+".csv"))
        c.check(c.digest(raw) == json.loads(c.read(base / (q.side+".json")))["sha256"], "Archive drift")
        offset = (q.first-c.FIRST)//c.MINUTE
        for k, line in enumerate(raw.splitlines(), offset):
            if k not in wanted:
                continue
            fields = line.decode("ascii").split(",")
            if q.side == "BID":
                data[k] = tuple(map(Fraction, fields[1:5]))
            else:
                data[k] += (Fraction(fields[4]),)
    c.check(data.keys() == wanted and all(len(v) == 5 for v in data.values()), "Extraction drift")
    return observe(ref.days, ref.active, data)


def run():
    release(HOME)
    baseline = monitor.identity(HOME)
    try:
        initial = monitor.resources(baseline)
        monitor.guard(initial, True)
        minimum = initial[:3]
        peak = initial[3]

        def sample():
            nonlocal peak
            v = monitor.resources(baseline, initial[3])
            peak = max(peak, v[3])
            minimum[:] = map(min, minimum, v[:3])
            return v

        queries = c.schedule(ST / "proposed-blocks.tsv")
        box = HOME / "Strategies/files" / c.MAILBOX
        seal = c.digest(c.read(ROOT / "complete.json"))
        c.check(all((ROOT / f"{i:02}.sealed/pair.json").is_file() for i in range(1, 144)), "Unsealed")
        ref = Reference()
        archive = c.Custody(box, ROOT, queries, ref, sample, RELEASE_SHA256)
        c.check(archive.recover() is None, "Incomplete archive")
        counts = coverage(ref.days, ref.active, len(ref.active))
        c.check(counts["feasible"] and counts["valid"] == counts["upper"], "Coverage failure")
        admission = c.report(ST / "admission.json", dict(release=RELEASE_SHA256, archive=seal,
                             mask=c.digest(ref.active), coverage=counts, matched=sum(ref.index.values())))
        hashes = []
        for i in (1, 2):
            sample()
            release(HOME)
            c.check(c.digest(c.read(ROOT / "complete.json")) == seal, "Changed seal")
            c.write(ST / f"pass-{i}.start", admission.encode())
            start = time.monotonic()
            rows = extract(queries, ref, sample)
            c.check(len(rows) == 1827 and [sum(r["cycle"] == k and r["y"] is not None for r in rows)
                    for k in range(7)] == counts["valid"], "Pair drift")
            results = evaluate(rows, sample)
            hashes.append(c.report(ST / f"pass-{i}.json", dict(admission=admission, results=results)))
            c.report(ST / f"pass-{i}.timing", dict(seconds=time.monotonic()-start, resources=sample()))
        c.check(hashes[0] == hashes[1], "Reproduction mismatch")
        release(HOME)
        c.report(ST / "verified.json", dict(hashes=hashes, admission=admission, initial=initial,
                 final=sample(), minimum=minimum, growth=peak-initial[3]))
        print("Reproduced", hashes[0])
    finally:
        monitor.ctypes.windll.kernel32.CloseHandle(baseline)
