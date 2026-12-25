"""Join the frozen metadata inventory to the original R2 ledger. Never run an engine."""
import argparse
import csv
import json
import sys
from datetime import datetime, timedelta
from decimal import Decimal as D
from pathlib import Path

if __package__:
    from . import audit_nasdaq_provider_clock as clock
    from .audit_nasdaq_v5_attribution import identity, drawdown
else:
    import audit_nasdaq_provider_clock as clock
    from audit_nasdaq_v5_attribution import identity, drawdown

FREEZE = "79f1294b21509d9c34d5b0d9165d91f600f3ede7c1d2743283ffcf9268e13ad7"
ARCHIVE = Path("C:/MoneyWay/session/nasdaq-v5-exposed-benchmark-v1-r2-80d46c836dfc/results/summary")
LABELS = ("V4", "TP-A", "TP-B")
require = clock.require


def sealed_inventory():
    record = json.loads(clock.source.read_pin(clock.DIR / "freeze.json", FREEZE, True))
    for relative, digest in record["lfSha256"].items():
        raw = clock.source.read_pin(clock.source.ROOT / relative, digest, True)
        if relative.endswith("/sessions.tsv"):
            rows = list(csv.DictReader(raw.decode("ascii").splitlines(), delimiter="\t"))
    require(len(rows) == record["nominal"] and all(r["authentication"] == "Unverified" for r in rows),
            "Unknown calendar")
    return record, rows


def authorize(record, action):
    # This reader can attest an old result only. Even an owner signature for R2 grants no replay here.
    if action != "CheckArchive" or record.get("permission") != "ArchiveAndMetadataOnly" or any(
            record.get(k) is not False for k in ("economicReplay", "executableAuthorization",
                                                 "canonicalAdmission", "brokerExecution")):
        raise PermissionError("Not authorized")
    return record["archiveSha256"]


def fmt(x):
    return "ND" if x is None else f"{x:.6f}"


def close(x, y):
    require(abs(x - y) < D("1e-18"), (x, y))


def summarize(ledger, metrics, year, suffix, label):
    subset = [d for d in ledger if year == "All" or d["day"].startswith(year)]
    eligible = [d for d in subset if d["unavailable"] is None]
    positions = [d for d in eligible if d["position"]]
    returns = [d["sessionR"] for d in positions if d["sessionR"] is not None]
    sessions = [d["sessionR"] for d in eligible if d["sessionR"] is not None]
    winners = sorted((r for r in returns if r > 0), reverse=True)
    losers = [r for r in returns if r < 0]
    longest = streak = 0
    for d in subset:
        value = d["sessionR"]
        if value is None or value > 0:
            streak = 0
        elif value < 0:
            streak += 1
        longest = max(longest, streak)
    total = sum(returns)
    gross = metrics["gross"]
    require(metrics["scheduledSessions"] == len(subset) and metrics["dataUnavailable"] == len(subset) - len(eligible)
            and metrics["resolved"] == len(returns) and metrics["incomplete"] == len(positions) - len(returns)
            and gross["observableSessions"] == len(sessions) and metrics["net"] is None, "Denominators")
    close(total, gross["totalR"])
    close(drawdown(returns), gross["maximumDrawdownR"])
    close(total / len(returns), gross["outcomeExpectancyR"])
    close(total / len(sessions), gross["sessionExpectancyR"])
    close(-sum(winners) / sum(losers), gross["profitFactor"])
    return dict(windowEnd=suffix, year=year, arm=label, eligible=len(eligible), excluded=len(subset)-len(eligible),
                candidates=sum(d["candidates"] for d in eligible), positions=len(positions),
                frequency=fmt(len(positions) / len(eligible)), wins=len(winners), losses=len(losers),
                incomplete=len(positions)-len(returns), grossR=fmt(total), rPerClose=fmt(gross["outcomeExpectancyR"]),
                observable=len(sessions), rPerSession=fmt(gross["sessionExpectancyR"]), pf=fmt(gross["profitFactor"]),
                dd=fmt(drawdown(returns)), maxLossStreak=longest, withoutBest=fmt(total - sum(winners[:1])),
                withoutTwo=fmt(total - sum(winners[:2])), corrected="ND")


def transition(a, b, incident):
    if incident:
        require(not a["position"] and b["position"] and a["reason"] == "TargetTouchedBeforeModeledEntry",
                "Divergent reservation")
        return "StandaloneB"
    if not a["position"] and not b["position"]:
        return "Neither"
    require(a["position"] and b["position"] and identity(a["position"]) == identity(b["position"]), "Substitution")
    x, y = a["sessionR"], b["sessionR"]
    if None in (x, y):
        return "Censored"
    if x < 0 and y < 0:
        return "BothSL"
    if x > 0 and y < 0:
        return "TPtoSL"
    require(y >= x > 0, "Unexpected transition")
    return "Extended" if y > x else "SameTP"


def events(report, sessions, suffix):
    arms = [a["report"]["ledger"] for a in report["arms"]]
    incidents = {i["day"]: i for i in report["divergences"]}
    pairs = report["comparisons"][2]["pairs"]
    for screen, x, a, b, pair in zip(sessions, *arms, pairs, strict=True):
        day = screen["day"]
        require(day == x["day"] == a["day"] == b["day"] == pair["date"], "Date mismatch")
        for row in (x, a, b):
            reason = screen["A_" + suffix]
            require((row["unavailable"] or "Covered") == reason, day)
            if reason != "Covered":
                require(row["sessionR"] is None and not row["position"], day)
                continue
            prep = clock.preparation(datetime.fromisoformat(day))
            until = prep + timedelta(minutes=int(screen["A_" + suffix + "_Until"]))
            cutoff = prep + timedelta(minutes=180 if suffix == "1100" else 210)
            require(datetime.fromisoformat(row["horizon"]) == max(until, cutoff), day)
            if p := row["position"]:
                o = p["outcome"]
                end = datetime.fromisoformat(p["through"])
                require(end <= until and o["grossR"] == row["sessionR"], day)
                if row["sessionR"] is None:
                    require(end == until and o["status"] == "Incomplete", day)
                else:
                    require(o["exitEvidenceCloseUtc"] == p["through"], day)
            else:
                require(row["sessionR"] == 0, day)
        if not any(row["position"] for row in (x, a, b)):
            require(day not in incidents, day)
            continue
        result = transition(a, b, day in incidents)
        if day in incidents:
            i = incidents[day]
            require(i["verified"] and not i["pairedAttributionAllowed"] and i["pairedDifferenceR"] is None
                    and i["a"]["keys"] == i["b"]["keys"] and i["a"]["reserved"] == i["b"]["reserved"], day)
        if result in ("Censored", "StandaloneB"):
            require(pair["difference"] is None, day)
        elif result != "Neither":
            require(pair["sameEntry"], day)
            close(b["sessionR"] - a["sessionR"], pair["difference"])
        position = a["position"] or b["position"] or x["position"]
        require(all(identity(row["position"]) == identity(position)
                    for row in (x, a, b) if row["position"]), "Entry replacement")
        entry = datetime.fromisoformat(position["outcome"]["entryUtc"]).astimezone(clock.BOGOTA)
        item = dict(day=day, windowEnd=suffix, us=screen["US_" + suffix], eu=screen["EU_" + suffix],
                    usOffset=screen["USOffset"], transition=result, key=position["key"],
                    trigger=position["trigger"], side=position["outcome"]["direction"],
                    entryBogota=entry.strftime("%H:%M"))
        for label, row in zip(LABELS, (x, a, b)):
            p = row["position"]
            item[label] = p["outcome"]["status"] if p else "Absent"
            item[label + "_R"] = row["sessionR"] if p and row["sessionR"] is not None else "ND"
            item[label + "_minutes"] = p["minutes"] if p else "-"
            item[label + "_throughBogota"] = (datetime.fromisoformat(p["through"]).astimezone(clock.BOGOTA)
                                             .strftime("%H:%M") if p else "-")
        item["deltaBA"] = "ND" if result == "Neither" or pair["difference"] is None else pair["difference"]
        item["corrected"] = "ND"
        yield item


def check():
    record, sessions = sealed_inventory()
    digest = authorize(record, "CheckArchive")
    done = json.loads(clock.source.read_pin(ARCHIVE / "complete.json",
                      "db597ce3d93fb82ceb0181b6c06d65c9861e87df395f5dfd0525f15151f87adb"))
    require(done["first"] == done["second"] == digest and done["classification"] == record["scope"], "R2 passes")
    data = json.loads(clock.source.read_pin(ARCHIVE / "benchmark.json", digest), parse_float=D)
    require(data["scope"] == done["scope"] and not data["authenticatedAvailability"]
            and not data["independent"] and data["netR"] is None, "Unexpected archive")
    summary, positions = [], []
    for report, suffix in zip(data["reports"], clock.CUTS.values(), strict=True):
        for info, label in zip(report["arms"], LABELS, strict=True):
            arm = info["report"]
            row = summarize(arm["ledger"], arm["metrics"], "All", suffix, label)
            require(row["maxLossStreak"] == arm["longestLosses"] and row["candidates"] == arm["candidates"]
                    and row["positions"] == arm["positions"] and row["withoutTwo"] == fmt(info["breakdown"]["withoutTwoBestR"]), label)
            summary.append(row)
            for year in ("2022", "2023", "2024", "2025"):
                period, = (v for v in info["breakdown"]["byPeriod"] if v["period"] == year)
                summary.append(summarize(arm["ledger"], period["metrics"], year, suffix, label))
        positions.extend(events(report, sessions, suffix))
    return {"reference.tsv": summary, "openings.tsv": positions}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--emit", choices=("reference.tsv", "openings.tsv"))
    args = parser.parse_args()
    files = check()
    if args.emit:
        sys.stdout.buffer.write(clock.serialize(files[args.emit]))
    else:
        clock.verify(files)
