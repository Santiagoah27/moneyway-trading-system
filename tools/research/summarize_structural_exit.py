"""Paired Development summary. The raw replay alone determines reservations and outcomes."""
import hashlib
import json
from collections import Counter
from pathlib import Path
from statistics import median

ROOT = Path(__file__).resolve().parents[2] / "docs/research"
ARMS = "ABCDEF"


def stats(values):
    data = list(values)
    return [len(data), round(min(data), 9), round(median(data), 9), round(max(data), 9)] if data else [0, None, None, None]


def identity(x):
    return (x["key"], x["marketEventId"], x["referenceKey"])


def counts(rows):
    data = list(rows)
    return dict(branches=len(data), candidates=len({r["key"] for r in data}),
                events=len({r["marketEventId"] for r in data}), dates=len({r["key"][:8] for r in data}))


def protection(rows, i):
    def pick(r, arm=i):
        return r["study"]["choices"][arm]

    old = [r for r in rows if pick(r, 0)["state"] == "StructuralTargetConsumed"]
    rescued = [r for r in old if pick(r)["geometry"]]
    actual = [r for r in rows if pick(r)["geometry"]]
    prices = [pick(r)["geometry"] for r in actual]
    return dict(states=Counter(pick(r)["state"] for r in rows), consumed=counts(old), recovered=counts(rescued),
                notRecovered=counts(r for r in old if not pick(r)["geometry"]),
                changedPrice=sum(pick(r)["price"] != pick(r, 0)["price"] for r in rows),
                changedIds=sum(pick(r)["ids"] != pick(r, 0)["ids"] for r in rows),
                geometry=counts(actual), added=[identity(r) for r in actual if not pick(r, 0)["geometry"]],
                removed=[identity(r) for r in rows if pick(r, 0)["geometry"] and not pick(r)["geometry"]],
                risk=stats(g["riskPoints"] for g in prices), reward=stats(g["rewardPoints"] for g in prices),
                ratio=stats(g["rewardToRisk"] for g in prices))


def economy(days, arm):
    decisions = []
    for day in sorted(days, key=lambda d: d["day"]):
        result, = [s for s in day["results"] if s["arm"] == arm]
        if (result["reservation"] or {}).get("reservedAtUtc"):
            decisions.append(dict(date=day["day"], **result))
    trades, resolved = [], []
    equity = peak = drawdown = 0
    for decision in decisions:
        x = decision["outcome"]
        if not x or not x["entryUtc"]:
            continue
        risk = round(abs(x["entryPrice"] - x["stop"]), 8)
        reward = round(abs(x["target"] - x["entryPrice"]), 8)
        assert risk > 0 and reward > 0
        trades.append(dict(day=decision["date"], risk=risk, reward=reward, ratio=reward / risk,
                           status=x["status"], gross=x["grossR"]))
        if x["status"] in ("StopLoss", "TakeProfit"):
            gross = x["grossR"]
            assert abs(abs(x["exitPrice"] - x["entryPrice"]) / risk - abs(gross)) < 1e-8
            resolved.append(gross)
            equity += gross
            peak = max(equity, peak)
            drawdown = max(drawdown, peak - equity)
        else:
            assert x["grossR"] is None
    wins = [r for r in resolved if r > 0]
    losses = [r for r in resolved if r < 0]
    states = Counter((d["outcome"] or {}).get("status", "NoEntry") for d in decisions)
    return dict(reserved=len(decisions), noEntry=len(decisions) - len(trades), entries=len(trades),
                statuses=states, resolved=len(resolved), gross=equity if resolved else None,
                winRate=len(wins) / len(resolved) if resolved else None,
                expectancy=equity / len(resolved) if resolved else None,
                averageWin=sum(wins) / len(wins) if wins else None, averageLoss=sum(losses) / len(losses) if losses else None,
                profitFactor=sum(wins) / -sum(losses) if losses else None, maxDrawdown=drawdown if resolved else None,
                frequency=len(trades) / len(days), abstention=1 - len(trades) / len(days),
                distances={v: stats(t[v] for t in trades) for v in ("risk", "reward", "ratio")},
                trades=trades, reasons={d["date"]: d["reason"] for d in decisions})


def stop_audit(r):
    s = r["study"]
    relation = "HigherLow" if s["buy"] else "LowerHigh"
    relevant = [p for p in s["stops"] if p["relation"] == relation]
    active = [p for p in relevant if not p["lost"]]
    return dict(key=r["key"], event=r["marketEventId"], at=s["at"], reason=s["stopReason"],
                confirmed=len(s["stops"]), required=len(relevant), broken=len(relevant) - len(active),
                protectiveSurvivors=sum(p["protective"] for p in active),
                latest=active[-1] if active else None, pending=s["pendingExtreme"],
                lastLoss=max((p["lost"] for p in relevant if p["lost"]), default=None),
                lastConfirmed=s["stops"][-1] if s["stops"] else None, trigger=r["trigger"], fvg=r["fvg"])


def main():
    path = ROOT / "nasdaq-structural-tp-v1.ndjson"
    raw = path.read_text(encoding="utf8")
    days = [json.loads(line) for line in raw.splitlines()]
    assert len(days) == len({d["day"] for d in days}) == 64
    groups = {k: [r for d in days for r in d["inventory"] if r["arm"] == k] for k in "ABE"}
    result = dict(sha256=hashlib.sha256(raw.encode()).hexdigest())
    assert result["sha256"] == "0de37e48cdb813488ac9ba0854e36a8a5dc7d5e709316454d157b1e392eaf7e9"
    unique = {}
    for k, rows in groups.items():
        assert len(rows) == len({identity(r) for r in rows})
        for r in rows:
            study = r["study"]
            unique[identity(r)] = r
            assert all(l["known"] <= study["at"] and (not l["firstContact"] or l["firstContact"] <= study["at"])
                       for l in study["levels"])
            assert [x["arm"] for x in study["choices"]] == list(ARMS)
            for choice in study["choices"]:
                g = choice["geometry"]
                if g:
                    assert g["stop"] == study["stop"] and g["entryReference"] == study["signal"]
                    assert abs(g["rewardPoints"] / g["riskPoints"] - g["rewardToRisk"]) < 1e-9
                    if choice["arm"] != "F":
                        for target in choice["ids"]:
                            level, = [l for l in study["levels"] if l["id"] == target]
                            assert level["favorable"] and level["status"] == "Untouched" and level["firstContact"] is None
        result[k] = {}
        for name, pool in (("all", rows), ("primary", [r for r in rows if r["resolved"]]),
                           ("shared", [r for r in rows if not r["resolved"]])):
            result[k][name] = dict(population=counts(pool), policies={v: protection(pool, i) for i, v in enumerate(ARMS)})
    result["union"] = counts(unique.values())
    result["economy"] = {arm: economy(days, arm) for arm in
                         [s + p for s in "AB" for p in ARMS] + ["EA"]}
    assert result["A"]["primary"]["population"]["branches"] == 11
    assert result["B"]["all"]["population"]["branches"] == 22
    assert result["B"]["all"]["policies"]["A"]["consumed"]["events"] == 9
    assert result["B"]["all"]["policies"]["A"]["consumed"]["branches"] == 13
    assert result["economy"]["AA"]["entries"] == 1
    assert round(result["economy"]["AA"]["gross"], 6) == 0.290248
    assert next(t for t in result["economy"]["EA"]["trades"] if t["day"] == "2026-08-14")["gross"] == -1
    july, = [x for x in groups["A"] if x["key"].startswith("20260720/AH")]
    original = july["study"]["choices"][0]
    assert original["price"] == 28722 and original["state"] == "StructuralTargetConsumed"
    ref, = [l for l in july["study"]["levels"] if l["id"] in original["ids"]]
    assert ref["known"][11:16] == "08:00" and ref["firstContact"][11:16] == "08:32"
    result["stops"] = [stop_audit(r) for r in groups["B"] if not r["study"]["stopId"]]
    assert len(result["stops"]) == 6
    assert all(x["reason"] == "AllBroken" and x["required"] == x["broken"] for x in result["stops"])
    assert all(result["economy"]["A" + k] == result["economy"]["B" + k] for k in ARMS)
    assert result["economy"]["AB"]["entries"] == 2
    assert result["economy"]["AE"]["gross"] is None
    assert result["economy"]["AC"]["statuses"]["Incomplete"] == 1
    assert all(t["gross"] is None for t in result["economy"]["AE"]["trades"])
    assert result["B"]["all"]["policies"]["B"]["recovered"]["branches"] == 13
    assert result["B"]["all"]["policies"]["B"]["recovered"]["events"] == 9
    assert july["study"]["choices"][1]["price"] == 28697.7
    for d in days:
        for s in d["results"]:
            out = s["outcome"]
            if not out or not out["entryUtc"]:
                continue
            match, = [r for r in d["inventory"] if r["arm"] == s["arm"][0] and r["resolved"]
                      and r["study"]["at"] == out["availableAtUtc"] and r["study"]["stopId"] == out["stopPivotId"]]
            choice = match["study"]["choices"][ARMS.index(s["arm"][1])]
            assert choice["price"] == out["target"] and choice["ids"] == out["targetReferenceIds"]
            assert match["study"]["stop"] == out["stop"]
    result["inventory"] = {frame: Counter(l["status"] for r in groups["B"] for l in r["study"]["levels"]
                                          if l["frame"] == frame and l["favorable"])
                           for frame in ("M5", "H1", "H4", "Session")}
    print(json.dumps(result, sort_keys=True, separators=(",", ":")))


if __name__ == "__main__":
    main()
