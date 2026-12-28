"""Paired Development summaries from verified traces only. No replay or price exports."""
import json
from statistics import mean, median

from run import DOC, VAULT, PASSES, PLAN, c, control, monitor, verify_control, reconcile
import report as original


def observations():
    verify_control()
    proof = json.loads(c.read(VAULT / "verified.json"))
    c.check(proof["freeze"] == c.digest(c.read(PLAN)), "Candidate seal")
    for name in PASSES:
        c.check(c.digest(c.read(VAULT / (name+".jsonl"))) == proof[name]["sha256"] == proof["primary"]["sha256"],
                "Pass integrity")
    with (VAULT / "primary.jsonl").open() as candidate, (control.VAULT / "primary.jsonl").open() as base:
        for a, line, prior in zip(original.observations(), candidate, base, strict=True):
            item = json.loads(line)
            reconcile(json.loads(prior), item, proof["freeze"])
            x = item["result"]
            t = x["Trade"] or {}
            b = dict(a, x=x, t=t, opened=t.get("EntryUtc") is not None, value=t.get("GrossR"),
                     known=x["State"] in ("NoTrade", "Resolved"), internal=item["pivot"])
            yield a, b


def ret(row):
    if row["x"]["State"] == "NoTrade":
        return 0
    return row["value"]


def category(a, b):
    if a["opened"] and b["opened"]:
        if a["x"]["References"] != b["x"]["References"] or a["t"]["Direction"] != b["t"]["Direction"]:
            return "Replaced"
        first, second = a["t"]["EntryUtc"], b["t"]["EntryUtc"]
        return "Preserved" if first == second else "Earlier" if second < first else "Later"
    if not a["known"] or not b["known"]:
        return "Unknown"
    if a["opened"] or b["opened"]:
        return "Removed" if a["opened"] else "New"
    return "BothAbstain"


def delta(a, b):
    if ret(a) is None or ret(b) is None:
        return None
    return ret(b)-ret(a)


def geometry(row):
    trade = row["t"]
    if not row["opened"]:
        return dict(signalRR=None, openRR=None, risk=None, reward=None, waitPoints=None)
    signal = next(e["Boundary"] for e in row["x"]["Events"] if e["Rule"] == "Reserve")
    entry, sl, tp = trade["EntryPrice"], trade["Stop"], trade["Target"]
    risk, reward = abs(entry-sl), abs(tp-entry)
    return dict(signalRR=abs(tp-signal)/abs(sl-signal), openRR=reward/risk, risk=risk, reward=reward,
                waitPoints=abs(entry-sl)-abs(signal-sl))


def comparison(a, b):
    pivot = b["internal"] or {}
    t = b["t"]
    mechanism = "SwingOnly" if pivot else "Range" if any(
        e["Rule"] == "Reserve" for e in b["x"]["Events"]) else "-"
    def clock(stamp):
        return control.local(stamp) if stamp else "-"
    signal = next((e["KnownUtc"] for e in b["x"]["Events"] if e["Rule"] == "Reserve"), None)
    return dict(day=a["day"], match=category(a, b), mechanism=mechanism,
                controlState=a["x"]["State"], controlR=a["value"], candidateR=b["value"], sessionDelta=delta(a,b),
                pivotOpen=clock(pivot.get("ExtremeOpenUtc")), pivotKnown=clock(pivot.get("ConfirmedUtc")),
                reserve=clock(signal), open=clock(t.get("EntryUtc")), knownOpen=clock(t.get("EntryEvidenceCloseUtc")),
                **geometry(b))


def emit(name, rows):
    data = control.audit.table([{k: original.fmt(v) for k,v in row.items()} for row in rows])
    path = DOC / (name+".tsv")
    if not path.exists():
        c.write(path, data)
    c.check(control.canonical(path) == data, "Published table drift")
    print(name, len(rows), c.digest(data))


def robustness(group, label):
    trades = [r for r in group if r["value"] is not None]
    closed = [r["value"] for r in trades]
    metrics = [geometry(r) for r in trades]
    months = sorted({r["month"] for r in group})
    sums = [original.stats([r for r in group if r["month"] == month]) for month in months]
    wins = [v for v in closed if v>0]
    losses = [v for v in closed if v<0]
    return dict(arm=label, **original.stats(group), perMonth=len(trades)/len(months),
                hitRate=len(wins)/len(trades), avgWin=mean(wins), avgLoss=mean(losses),
                reserveMedian=median(m["signalRR"] for m in metrics), openMedian=median(m["openRR"] for m in metrics),
                meanRisk=mean(m["risk"] for m in metrics), meanReward=mean(m["reward"] for m in metrics),
                medianMonth=median(m["S"] for m in sums), posMonths=sum(m["S"]>0 for m in sums),
                negMonths=sum(m["S"]<0 for m in sums), inactive=sum(not m["opened"] for m in sums),
                withoutBest=sum(closed)-max(wins), withoutBestMonth=sum(closed)-max(m["S"] for m in sums),
                sensitivity05=sum(closed)-.05*len(closed), sensitivity10=sum(closed)-.10*len(closed))


def uncertainty(pairs):
    # Keep all calendar positions. Only observed paired sessions enter the denominator.
    diff = [dict(a, value=delta(a,b), known=delta(a,b) is not None, opened=delta(a,b) is not None)
            for a,b in pairs]
    for length in (5,10):
        trial = original.bootstrap([b for a,b in pairs], length)
        paired = original.bootstrap(diff, length)
        for row in trial:
            yield dict(arm="candidate", **row)
        for row in paired:
            c.check(row["startsSha256"] == trial[0]["startsSha256"], "Nonpaired draws")
            if row["metric"] == "observed":
                yield dict(arm="candidateMinusControl", **row)


if __name__ == "__main__":
    monitor.guard(monitor.resources(), True)
    c.check(original.np.__version__ == "2.5.5", "Statistics version")
    pairs = list(observations())
    c.check(len(pairs) == 782, "Incomplete population")
    rows = [b for a,b in pairs]
    emit("pairs", [comparison(a,b) for a,b in pairs])
    emit("sessions", list(original.ledger(rows)))
    emit("periods", list(original.periods(rows)))
    emit("summary", [robustness([pair[i] for pair in pairs if pair[i]["main"]], arm)
                     for i,arm in enumerate(("control","candidate"))])
    emit("bootstrap", list(uncertainty(pairs)))
    original.diagnostics(rows)
