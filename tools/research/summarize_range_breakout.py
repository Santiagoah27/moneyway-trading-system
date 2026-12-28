"""Compare independent A/B/C ledgers by Development date. Never construct a combined trade."""
import csv
import io
import sys
from collections import Counter
from pathlib import Path

from summarize_sweep_rejection import CONTROL, compare, excursion, fmt, index, pinned, summarize

STUDY = Path(__file__).resolve().parents[2] / "docs/research/nasdaq-range-breakout-continuation-v1"


def tables():
    pinned(STUDY / "protocol.md", "6ad18983c0a77122fbb7446faf2df1947c7a02327fcc23449cfc62bd39481221")
    a = index(CONTROL, "dd9f3acad5060aa3bb4de15481de8fa143db01df6bde56e20c279af62abbc595")
    control, trades, _ = compare()
    breakout = index(STUDY / "development.ndjson", "193a959065690d9de8823584f6e84e5d6be3394abc9dc11588855b2537a89bd2")
    assert breakout.keys() == a.keys()
    dates = []
    for baseline in control:
        day = baseline["day"]
        c = breakout[day]
        assert c["horizon"] == a[day]["horizon"] and c["packetSha256"] == a[day]["packetSha256"]
        assert not any(c[k] for k in ("entryAuthorized", "operationalSignal", "canonicalAdmissionPermitted", "brokerExecution"))
        win, = [w for w in a[day]["windows"] if w["window"] == "AuditedWindow"]
        lane, = [s for s in win["series"] if s["label"].endswith("/Session-B/SC-B1/P1T1/SL-A/TP-B")]
        events = win["tables"][lane["timeline"]]
        d = c["decision"]
        signal = d["signal"]
        sl, tp = d["protection"], d["target"]
        outcome = c["outcome"] or {}
        entered = outcome.get("entryUtc") is not None
        opportunities = (any(e["to"] == "FirstRealignment" for e in events), baseline["returned"], bool(signal))
        opens = (baseline["a"], baseline["b"], entered)
        assert all(not opened or seen for opened, seen in zip(opens, opportunities))
        if entered:
            assert d["reserved"] and sl["status"] == "Active" and outcome["stopPivotId"] == sl["pivot"]["id"]
            assert outcome["targetReferenceIds"] == tp["ids"] and tp["price"] == outcome["target"]
            trades.append(dict(day=day, arm="C", side=outcome["direction"], entry=outcome["entryUtc"],
                               price=outcome["entryPrice"], stop=outcome["stop"], target=outcome["target"],
                               state=outcome["status"], r=outcome["grossR"],
                               **excursion(outcome, c["excursion"], "C")))
        def members(bits):
            return "".join(k for k, value in zip("ABC", bits) if value) or "-"
        dates.append(dict(day=day, opportunities=members(opportunities), opens=members(opens),
                          state=d["state"], cutoff=d["asOfUtc"], side=signal and signal["category"],
                          crossingsThroughCut=d["crossings"], preWindow=len(d["preWindow"]),
                          width=d["range"]["width"], barRange=signal and signal["barRange"],
                          h4=signal and d["context"]["decision"], m5=sl and sl["latestRelation"],
                          fvg=signal and len(signal["fvgIds"]), counterM1=signal and len(signal["counterBodies"]),
                          sl=sl and sl["status"], tp=tp and tp["status"],
                          sources=tp and "|".join(tp["categories"]) or None, outcome=outcome.get("reason"),
                          grossR=outcome.get("grossR")))
    metrics = []
    for arm in "ABC":
        for period in ["all"] + sorted({x["day"][:7] for x in dates}):
            days = [x for x in dates if period == "all" or x["day"].startswith(period)]
            selected = [t for t in trades if t["arm"] == arm and (period == "all" or t["day"].startswith(period))]
            assert len(selected) == sum(arm in x["opens"] for x in days) == len({x["day"] for x in selected})
            metrics.append(dict(arm=arm, period=period, opportunities=sum(arm in x["opportunities"] for x in days),
                                **summarize(selected, len(days))))
    for field in ("opportunities", "opens"):
        print(field, Counter(x[field] for x in dates))
    return dict(daily=dates, trades=sorted(trades, key=lambda t: (t["day"], t["arm"])), metrics=metrics)


if __name__ == "__main__":
    if not __debug__ or sys.argv[1:] not in ([], ["--export"]):
        raise SystemExit("Use python -B summarize_range_breakout.py [--export]")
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
