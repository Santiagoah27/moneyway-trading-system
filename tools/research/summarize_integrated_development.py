"""Summarize the sealed Development replay. Inputs are ordered, one row per session."""
import hashlib
import json
import sys
from collections import Counter
from decimal import Decimal
from pathlib import Path

SEAL = "80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38"
ARMS = ("v2", "v3", "integrated")


def mean(values):
    return sum(values) / len(values) if values else None


def metrics(rows, arm):
    attempts = [row[arm] for row in rows if row[arm]["reservedAtUtc"]]
    trades = [row[arm]["outcome"] for row in rows if (row[arm]["outcome"] or {}).get("entryUtc")]
    counts = Counter(t["status"] for t in trades)
    returns = [t["grossR"] for t in trades if t["grossR"] is not None]
    wins = [r for r in returns if r > 0]
    losses = [r for r in returns if r < 0]
    assert len(returns) == counts["TakeProfit"] + counts["StopLoss"]
    assert len(trades) == len(returns) + counts["Incomplete"] + counts["Unresolved"]
    peak = equity = drawdown = Decimal(0)
    for value in returns:
        equity += value
        peak = max(peak, equity)
        drawdown = max(drawdown, peak - equity)
    pending = sum((a["outcome"] or {}).get("status") == "Incomplete" and
                  not a["outcome"]["entryUtc"] for a in attempts)
    return dict(reserved=len(attempts), rejected=len(attempts) - len(trades) - pending, pending=pending,
                entries=len(trades), absent=len(rows) - len(trades), entryRate=len(trades) / len(rows),
                abstentionRate=1 - len(trades) / len(rows), tp=counts["TakeProfit"], sl=counts["StopLoss"],
                ambiguous=counts["Unresolved"], incomplete=counts["Incomplete"], resolved=len(returns),
                winRate=counts["TakeProfit"] / len(returns) if returns else None,
                grossR=equity if returns else None, expectancy=mean(returns),
                meanWin=mean(wins), meanLoss=mean(losses),
                profitFactor=-sum(wins) / sum(losses) if losses else None,
                drawdown=drawdown if returns else None)


def summarize(rows):
    candidates = [c for row in rows for c in row["candidates"]]
    assert len({c["candidateId"] for c in candidates}) == len(candidates)
    stages = {}
    for key in ("demonstratedIntervals", "confirmed", "resolved", "fvg", "pullback", "aligned",
                "geometry", "equality", "revisions"):
        stages[key] = dict(candidates=sum(bool(c[key]) for c in candidates),
                           sessions=sum(any(c[key] for c in row["candidates"]) for row in rows))
    return dict(sessions=len(rows), comparable=sum(row["complete"] for row in rows),
                h1FailuresByOffset={offset: sum(row["controls"][i] < 15 for row in rows)
                                    for i, offset in enumerate(("0", "2"))},
                intervals=sum(c["demonstratedIntervals"] for c in candidates),
                revisions=sum(c["revisions"] for c in candidates), stages=stages,
                first=Counter(c["first"] for c in candidates), terminal=Counter(c["stop"] for c in candidates),
                independent=Counter(b for c in candidates for b in c["blockers"]),
                triggers=Counter(c["trigger"] for c in candidates if c["trigger"]),
                controls={arm: Counter(row[arm]["firstBlocker"] for row in rows if row[arm]["firstBlocker"])
                          for arm in ARMS[:2]}, metrics={arm: metrics(rows, arm) for arm in ARMS})


def main(path):
    protocol = Path(__file__).resolve().parents[2] / "docs/research/nasdaq-integrated-development-v1.json"
    text = protocol.read_text(encoding="utf-8")
    assert hashlib.sha256(text.encode()).hexdigest() == SEAL
    dates = [day for packet in json.loads(text)["population"] for day in packet["sessions"]]
    rows = [json.loads(line, parse_float=Decimal) for line in path.read_text(encoding="utf-8").splitlines()]
    assert [row["day"] for row in rows] == sorted(set(dates)) and len(rows) == 64
    report = {"protocol": SEAL, "all": summarize(rows)}
    for month in ("07", "08", "10"):
        report[month] = summarize([row for row in rows if row["day"][5:7] == month])
    print(json.dumps(report, default=float, indent=2, sort_keys=True))


if __name__ == "__main__":
    main(Path(sys.argv[1]))
