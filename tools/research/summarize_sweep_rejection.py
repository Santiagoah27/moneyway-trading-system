"""Reconcile the frozen A/B Development ledgers. No market data loader or trading logic."""
import csv
import hashlib
import io
import json
import statistics
import sys
from collections import Counter
from datetime import datetime
from decimal import Decimal as D
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2] / "docs" / "research"
STUDY = ROOT / "nasdaq-liquidity-sweep-rejection-baseline-v1"
CONTROL = ROOT / "nasdaq-integrated-v5-causal-lifecycle-v1.ndjson"
LONDON = ROOT / "nasdaq-wickfill-scenario-2-sell-v1" / "observations.tsv"


def pinned(path, digest):
    text = path.read_text(encoding="utf-8")
    if hashlib.sha256(text.encode()).hexdigest() != digest:
        raise ValueError(f"Unexpected ledger: {path.name}")
    return text


def index(path, digest):
    records = [json.loads(line, parse_float=D) for line in pinned(path, digest).splitlines()]
    days = {x["day"]: x for x in records}
    assert len(days) == len(records) == 75
    return days


def fmt(value):
    return "ND" if value is None else format(value, ".8f") if isinstance(value, D) else value


def attributes(events, take, cut):
    # Only documentary transitions on the same crossing, visible at the return.
    prefix = [e for e in events if e["key"] == take["key"] and
              datetime.fromisoformat(e["availableAtUtc"]) <= datetime.fromisoformat(cut)]
    crossed, = [e for e in prefix if e["to"] == "Crossed"]
    assert crossed["availableAtUtc"] == take["available"] and crossed["reason"] == take["category"]
    context, = [e for e in prefix if e["to"] == "Context"]
    evidence = [v for e in prefix if e["to"] == "Confirmation" for v in e["evidence"]]
    return dict(h4=context["reason"], sc=any(v.startswith("SC/") for v in evidence),
                ifvg=any(v.startswith("IFVG/") for v in evidence),
                continuation=any(e["to"] == "OptionalContinuation" and e["reason"] != "Absent" for e in prefix),
                alignment=any(e["to"] == "FirstRealignment" for e in prefix))


def excursion(outcome, path, arm):
    risk = abs(outcome["entryPrice"] - outcome["stop"])
    assert risk > 0 and path
    if arm == "A":
        bounds = [path[k] for k in ("mfe", "mfeEnvelope", "mae", "maeEnvelope")]
    else:
        bounds = [path[k + "Points"] for k in ("mfeLower", "mfeUpper", "maeLower", "maeUpper")]
    fav, fav_hi, adv, adv_hi = [D(x) / risk for x in bounds]
    # A resolved exit price itself is known even when order inside the exit bar is not.
    realized = outcome["grossR"]
    if realized is not None:
        fav = max(fav, realized)
        adv = max(adv, -realized)
    assert 0 <= fav <= fav_hi and 0 <= adv <= adv_hi
    return dict(risk=risk, mfeMin=fav, mfeMax=fav_hi, maeMin=adv, maeMax=adv_hi)


def compare():
    a = index(CONTROL, "dd9f3acad5060aa3bb4de15481de8fa143db01df6bde56e20c279af62abbc595")
    b = index(STUDY / "development.ndjson", "73f345c3b77c5d31d5d777186a6b170cf6128f7e947cb935c5329da0d1098188")
    assert a.keys() == b.keys()
    anchors = list(csv.DictReader(io.StringIO(pinned(LONDON,
        "d89184f68743c5a0cccf398cc3b4ad5caf43e7bc2482b1318dd9313914f272de")), delimiter="\t"))
    daily, trades, pairs = [], [], []
    for day in sorted(b):
        row = b[day]
        assert a[day]["packetSha256"] == row["packetSha256"] and a[day]["horizon"] == row["horizon"]
        assert not any(row[k] for k in ("entryAuthorized", "operationalSignal", "canonicalAdmissionPermitted", "brokerExecution"))
        win, = [w for w in a[day]["windows"] if w["window"] == "AuditedWindow"]
        lane, = [x for x in win["series"] if x["label"].endswith("/Session-B/SC-B1/P1T1/SL-A/TP-B")]
        arm = lane["arm"]
        decision = row["decision"]
        take, signal = decision["take"], decision["return"]
        first = sorted((x["crossNative"], x["side"], x["reference"]) for x in anchors
                       if x["day"] == day and x["londonEnd"] == "08:00" and x["cross"] != "ND")
        if take:
            assert (take["minute"], take["category"], take["level"]) == (
                "M1/" + first[0][0], first[0][1], D(first[0][2]))
        else:
            assert not first or decision["state"] == "AmbiguousFirstSweep"
        marks = dict.fromkeys(("h4", "sc", "ifvg", "continuation", "alignment"))
        if signal:
            marks = attributes(win["tables"][lane["timeline"]], take, signal["at"])
        outcomes = {"A": arm["slot"]["outcome"] or {}, "B": row["outcome"] or {}}
        opened = {k: bool(v.get("entryUtc")) for k, v in outcomes.items()}
        daily.append(dict(day=day, a=opened["A"], b=opened["B"], key=take and take["key"],
                          returned=bool(signal), decision=decision["state"], cutoff=decision["asOfUtc"],
                          outcome=outcomes["B"].get("reason"), **marks))
        if all(opened.values()):
            left, right = outcomes["A"], outcomes["B"]
            pairs.append(dict(day=day, sameCross=take["key"] in arm["slot"]["keys"],
                              sameDirection=left["direction"] == right["direction"],
                              aKeys="|".join(arm["slot"]["keys"]), bKey=take["key"],
                              aEntry=left["entryUtc"], bEntry=right["entryUtc"],
                              bExitKnown=right["exitEvidenceCloseUtc"],
                              bResolvedBeforeA=(right["exitEvidenceCloseUtc"] < left["entryUtc"]
                                                if right["exitEvidenceCloseUtc"] and right["grossR"] is not None else None),
                              aR=left["grossR"], bR=right["grossR"]))
        for name, v in outcomes.items():
            if not opened[name]:
                continue
            path = arm["observation"]["path"] if name == "A" else row["excursion"]
            trades.append(dict(day=day, arm=name, side=v["direction"], entry=v["entryUtc"],
                               price=v["entryPrice"], stop=v["stop"], target=v["target"],
                               state=v["status"], r=v["grossR"], **excursion(v, path, name)))
    return daily, trades, pairs


def summarize(trades, days):
    seq = [D(t["r"]) for t in trades if t["r"] is not None]
    wins, losses = [x for x in seq if x > 0], [x for x in seq if x < 0]
    equity = high = dd = D(0)
    for x in seq:
        equity += x
        high = max(high, equity)
        dd = max(dd, high - equity)
    n = len(trades)
    return dict(dates=days, opens=n, per20=D(20*n)/days if days else None,
                wins=len(wins), losses=len(losses), incomplete=n-len(seq),
                knownR=equity if seq else None, knownPerDate=equity/days if seq and days else None,
                expectation=equity/len(seq) if seq else None,
                avgWin=statistics.mean(wins) if wins else None, avgLoss=statistics.mean(losses) if losses else None,
                pf=sum(wins)/-sum(losses) if losses else None, maxDD=dd if seq else None,
                withoutBest=equity-max(wins) if wins and len(seq)>1 else None,
                bestShare=max(wins)/sum(wins) if wins else None,
                **{k: statistics.mean(t[k] for t in trades) if trades else None
                   for k in ("mfeMin", "mfeMax", "maeMin", "maeMax")}, netR=None)


def tables():
    daily, trades, pairs = compare()
    stats, evidence = [], []
    for arm in ("A", "B"):
        for period in ["all"] + sorted({x["day"][:7] for x in daily}):
            days = {x["day"] for x in daily if period == "all" or x["day"].startswith(period)}
            picked = [x for x in trades if x["arm"] == arm and x["day"] in days]
            stats.append(dict(arm=arm, period=period, **summarize(picked, len(days))))
    for field in ("h4", "sc", "ifvg", "continuation", "alignment"):
        groups = ("Passed", "Contrary", "Indeterminate", "MissingCoverage", "Conflict", "OppositeAlternative") if field == "h4" else (True, False)
        for group in groups:
            days = {x["day"] for x in daily if x[field] == group and x["returned"]}
            picked = [x for x in trades if x["day"] in days and x["arm"] == "B"]
            evidence.append(dict(attribute=field, documented=group, **summarize(picked, len(days))))
        assert sum(x["opens"] for x in evidence if x["attribute"] == field) == sum(t["arm"] == "B" for t in trades)
    print("A/B opens", Counter((d["a"], d["b"]) for d in daily))
    return {"daily": daily, "trades": trades, "metrics": stats, "context": evidence, "overlap": pairs}


if __name__ == "__main__":
    if not __debug__ or sys.argv[1:] not in ([], ["--export"]):
        raise SystemExit("Use python -B summarize_sweep_rejection.py [--export]")
    for name, data in tables().items():
        text = io.StringIO()
        writer = csv.writer(text, delimiter="\t", lineterminator="\n")
        writer.writerow(data[0])
        writer.writerows([fmt(x) for x in row.values()] for row in data)
        dest = STUDY / (name + ".tsv")
        if "--export" in sys.argv and not dest.exists():
            with dest.open("x", encoding="utf-8", newline="") as f:
                f.write(text.getvalue())
        assert dest.read_text(encoding="utf-8") == text.getvalue(), dest
        print(name, len(data))
