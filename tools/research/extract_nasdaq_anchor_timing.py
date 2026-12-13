"""Extract diagnostics for the frozen August protocol from offline Worker output."""
import argparse
import hashlib
import json
from collections import Counter
from datetime import datetime, timedelta
from decimal import Decimal
from pathlib import Path
from statistics import median

PROTOCOL = "MW-NQ-ANCHOR-M5-TIMING-DEV-202608-V1"
PROTOCOL_SHA = "9db882bce0bf6d61dee433297689c124b3260d47ae0480326ae288109ad14cb3"
PACKET_SHA = "f74feac2cc7e02c0d5cfd627c77dde7dab99cfc3ad54894d40e3f104d09f59c1"
MINUTE = timedelta(minutes=1)


def require(ok, message):
    if not ok:
        raise ValueError(message)


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read(path):
    return json.loads(path.read_bytes(), parse_float=Decimal)


def instant(value):
    return datetime.fromisoformat(value) if value else None


def lag(start, end):
    if start is None or end is None:
        return None
    value = Decimal((end - start) // timedelta(microseconds=1)) / 60_000_000
    require(value >= 0, "Negative event interval")
    return value


def native(utc, offset):
    return int(utc.timestamp()) + offset * 3600 if utc else None


def anchor_at_confirmation(history, lifecycle, offset):
    trigger = lifecycle["trigger"]
    if not trigger:
        return None, "NoAcceptedM5Confirmation"
    close = instant(trigger["candle"]["closeTimeUtc"])
    prior = [a for a in history if instant(a["candle"]["closeTimeUtc"]) < close]
    if not prior or any(instant(a["candle"]["closeTimeUtc"]) == close for a in history):
        return None, "AnchorOrderUnverified"
    anchor = prior[-1]
    observations = {m["observation"]["id"] for m in anchor["members"]}
    matching = [b for b in lifecycle["confirmationBranches"] if any(
        c["marketEventId"] == trigger["marketEventId"] and instant(c["confirmedAtUtc"]) == close
        for c in b["confirmations"])]
    accepted = [t for t in lifecycle["transitions"] if t["reason"] == "UniqueM5TriggerObserved"
                and instant(t["atUtc"]) == close and trigger["marketEventId"] in t["evidenceIds"]]
    if not matching or not all(b["observationId"] in observations for b in matching) or len(accepted) != 1:
        return None, "AnchorConfirmationLinkUnverified"
    return {
        "anchor": anchor,
        "nativeOpen": native(instant(anchor["candle"]["openTimeUtc"]), offset),
        "confirmationObservationIds": [b["observationId"] for b in matching],
        "evaluatorCutUtc": accepted[0]["atUtc"],
    }, None


def excursion(outcome, cutoff, minutes, offset):
    if not outcome or not outcome["entryUtc"]:
        return None
    entry = instant(outcome["entryUtc"])
    exit_close = instant(outcome["exitEvidenceCloseUtc"])
    end = exit_close or cutoff
    entry_price, stop, target = (outcome[k] for k in ("entryPrice", "stop", "target"))
    risk = abs(entry_price - stop)
    require(risk > 0 and entry < end, "Invalid risk or excursion horizon")
    count = (end - entry) // MINUTE
    bars = [minutes[native(entry + i * MINUTE, offset)] for i in range(count)]
    require(bars[0]["open"] == entry_price, "Modeled entry disagrees with source M1")
    bullish = outcome["direction"] == "Bullish"

    def bounds(ranges):
        favorable, adverse = [Decimal(0)], [Decimal(0)]
        for high, low in ranges:
            favorable.append(high - entry_price if bullish else entry_price - low)
            adverse.append(entry_price - low if bullish else high - entry_price)
        return [max(favorable), max(adverse)]

    prior = bars[:-1] if exit_close else bars
    ranges = [(bar["high"], bar["low"]) for bar in prior]
    low = high = bounds(ranges)
    if exit_close:
        bar = bars[-1]
        opening = outcome["reason"] in {"StopAtAdverseOpen", "TargetAtMarketableOpen"}
        hit = outcome["exitPrice"]
        points = ranges + [(bar["open"], bar["open"])]
        if hit is not None:
            require(hit == bar["open"] if opening else bar["low"] <= hit <= bar["high"],
                    "Modeled exit disagrees with source M1")
            points.append((hit, hit))
        low = bounds(points)
        high = low if opening else bounds(ranges + [(bar["high"], bar["low"])])
    require(all(a <= b for a, b in zip(low, high)), "Invalid excursion bounds")
    return {"throughUtc": end.isoformat(), "durationMinutes": count,
            "contactDurationMinutes": [count - 1, count] if exit_close else None, "riskPoints": risk,
            "rewardPoints": abs(target - entry_price),
            "mfePoints": [low[0], high[0]], "maePoints": [low[1], high[1]],
            "mfeR": [low[0] / risk, high[0] / risk], "maeR": [low[1] / risk, high[1] / risk]}


def extract_arm(row, cutoff, minutes, offset):
    sim = row["simulation"]
    life = sim["lifecycle"]
    history = row["anchorHistory"]
    require([native(instant(a["candle"]["openTimeUtc"]), offset) for a in history] == row["anchorNativeOpens"],
            "Anchor native identities disagree")
    require(all(instant(x["candle"]["closeTimeUtc"]) < instant(y["candle"]["closeTimeUtc"])
                for x, y in zip(history, history[1:])), "Anchor order disagrees")
    initial, last = (history[0], history[-1]) if history else (None, None)
    linked, reason = anchor_at_confirmation(history, life, offset)
    trigger, realignment = life["trigger"], life["realignment"]
    entry = row["outcome"]
    entry_at = instant(entry["entryUtc"]) if entry else None
    confirmation = instant(trigger["candle"]["closeTimeUtc"]) if trigger else None
    take_at = instant(initial["candle"]["closeTimeUtc"]) if initial else None
    anchor_at = instant(linked["anchor"]["candle"]["closeTimeUtc"]) if linked else None
    realignment_at = instant(realignment["confirmedAtUtc"]) if realignment else None
    if entry_at:
        require(realignment_at == instant(sim["reservedAtUtc"]) and entry_at == realignment_at + MINUTE
                and instant(entry["entryEvidenceCloseUtc"]) == entry_at + MINUTE, "Entry timing disagrees")
    return {"take": life["initiatingTakeGroup"], "sequenceId": life["sequenceId"], "direction": life["direction"],
            "initialAnchor": initial, "anchorHistory": history, "anchorNativeOpens": row["anchorNativeOpens"],
            "anchorRevisions": max(0, len(history) - 1), "lastObservedAnchor": last, "anchorAtConfirmation": linked,
            "anchorTimingUnavailableReason": reason, "m5Confirmation": trigger,
            "confirmationBranches": life["confirmationBranches"], "continuationFvg": life["optionalContinuationFvgIds"],
            "m1Pullback": [t for t in life["transitions"] if t["reason"] == "PullbackObserved"],
            "realignment": realignment, "bracket": sim["signalBracket"], "reservation": sim["reservedAtUtc"],
            "modeledEntry": {"outcome": entry, "nativeOpen": row["entryNativeOpen"],
                             "entryEvidenceCloseUtc": entry["entryEvidenceCloseUtc"]} if entry_at else None,
            "timingMinutes": {"takeToLastAnchor": lag(take_at, instant(last["candle"]["closeTimeUtc"])) if last else None,
                              "takeToConfirmationAnchor": lag(take_at, anchor_at),
                              "anchorToM5": lag(anchor_at, confirmation), "m5ToM1": lag(confirmation, realignment_at),
                              "m1ToEntry": lag(realignment_at, entry_at), "takeToEntry": lag(take_at, entry_at)},
            "lifecycleTerminal": life["transitions"][-1], "firstBlocker": row["firstBlocker"],
            "originalOutcome": sim["outcome"], "followUpOutcome": entry, "exitNativeOpen": row["exitNativeOpen"],
            "excursionBounds": excursion(entry, cutoff, minutes, offset)}


def interval_stats(rows):
    times = sorted(r["timingMinutes"]["anchorToM5"] for r in rows if r["timingMinutes"]["anchorToM5"] is not None)
    return {"available": len(times), "sessions": len(rows), "missingInSessions": len(rows) - len(times),
            "confirmed": sum(bool(r["m5Confirmation"]) for r in rows),
            "minMedianMax": [times[0], median(times), times[-1]] if times else None}


def summarize(rows):
    settled = [r["followUpOutcome"]["grossR"] for r in rows if r["followUpOutcome"]
               and r["followUpOutcome"]["grossR"] is not None]
    running = peak = drawdown = Decimal(0)
    for value in settled:
        running += value
        peak = max(peak, running)
        drawdown = max(drawdown, peak - running)
    groups = {
        "noM5": lambda r: not r["m5Confirmation"],
        "m5WithoutM1": lambda r: r["m5Confirmation"] and not r["realignment"],
        "m1WithoutEligibleBracket": lambda r: r["realignment"] and not (r["bracket"] and r["bracket"]["bracketEligible"]),
        "eligibleBracketWithoutEntry": lambda r: r["bracket"] and r["bracket"]["bracketEligible"] and not r["modeledEntry"],
        "entry": lambda r: r["modeledEntry"],
    }
    for status in ("TakeProfit", "StopLoss", "Incomplete", "Unresolved"):
        groups[status] = lambda row, status=status: row["followUpOutcome"] and row["followUpOutcome"]["status"] == status
    return {"sessions": len(rows), "takes": sum(bool(r["take"]) for r in rows),
            "revisions": sum(r["anchorRevisions"] for r in rows), "m5": sum(bool(r["m5Confirmation"]) for r in rows),
            "m1": sum(bool(r["realignment"]) for r in rows),
            "brackets": sum(bool(r["bracket"] and r["bracket"]["bracketEligible"]) for r in rows),
            "reservations": sum(bool(r["reservation"]) for r in rows),
            "entries": sum(bool(r["modeledEntry"]) for r in rows),
            "original": Counter(r["originalOutcome"]["status"] for r in rows if r["modeledEntry"]),
            "followUp": Counter(r["followUpOutcome"]["status"] for r in rows if r["modeledEntry"]),
            "firstBlockers": Counter(r["firstBlocker"] or "Settled" for r in rows),
            "resolved": len(settled), "grossR": sum(settled) if settled else None,
            "expectancyR": sum(settled) / len(settled) if settled else None,
            "maxDrawdownR": drawdown if settled else None, "netR": None,
            "interval": interval_stats(rows),
            "intervalByStageAndComplement": {
                name: {"stage": interval_stats([r for r in rows if includes(r)]),
                       "complement": interval_stats([r for r in rows if not includes(r)])}
                for name, includes in groups.items()
            }}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("packet", "report", "worker", "output"):
        parser.add_argument(name, type=Path)
    parser.add_argument("--commit", required=True)
    args = parser.parse_args()
    require(digest(args.packet) == PACKET_SHA, "August packet hash mismatch")
    packet, report = read(args.packet), read(args.report)
    require(report["schema"] == "moneyway.nasdaq-historical-lifecycle-comparison.v1"
            and report["packetSha256"] == PACKET_SHA and report["datasetId"] == "development-2026-08"
            and [h["offsetHours"] for h in report["hypotheses"]] == [0, 2, 3]
            and report["availabilityModel"] == "NominalBarCloseResearchOnly"
            and not any(report[k] for k in ("authenticatedTemporalAvailability", "canonicalAdmissionPermitted",
                                            "operationalSignal", "prospectiveExecutionEligible", "independentDatasetQualified")),
            "Report is outside the frozen protocol")
    frames = {f["timeframe"]: {b["originalTime"]: b for b in f["bars"]} for f in packet["frames"]}
    require({k: len(v) for k, v in frames.items()} == {"H4": 144, "H1": 552, "M5": 6624, "M1": 33120},
            "Unexpected August frame counts")
    hypotheses = []
    for h in report["hypotheses"]:
        offset = h["offsetHours"]
        require([s["date"] for s in h["sessions"]] == packet["sessions"] and len(h["sessions"]) == 21,
                "August census disagrees")
        pairs = []
        for s in h["sessions"]:
            prep = datetime.fromisoformat(s["date"] + "T08:00:00-05:00")
            coverage = {}
            for frame, lookback, end, period in (("H1", 900, 0, 60), ("M5", 360, 210, 5), ("M1", 360, 210, 1)):
                start = native(prep - lookback * MINUTE, offset)
                keys = range(start, native(prep + end * MINUTE, offset), period * 60)
                coverage[frame] = {"expected": len(keys), "missingNativeOpens": [k for k in keys if k not in frames[frame]]}
            h4 = [k for k in sorted(frames["H4"]) if native(prep - 40 * 60 * MINUTE, offset) <= k
                  and k + 14400 <= native(prep, offset)]
            coverage["H4Diagnostic"] = {"nativeOpens": h4, "discontinuities": [[a, b] for a, b in zip(h4, h4[1:]) if b - a != 14400],
                                        "exactCloseAvailable": bool(h4 and h4[-1] + 14400 == native(prep, offset))}
            start_m5 = native(prep - 360 * MINUTE, offset)
            for k in range(start_m5, native(prep + 210 * MINUTE, offset), 300):
                bars = [frames["M1"].get(k + i * 60) for i in range(5)]
                if all(bars) and k in frames["M5"]:
                    v = frames["M5"][k]
                    require((bars[0]["open"], max(b["high"] for b in bars), min(b["low"] for b in bars), bars[-1]["close"])
                            == (v["open"], v["high"], v["low"], v["close"]), "Inconsistent M1/M5 OHLC")
            cutoff = instant(s["continuousObservationCutUtc"])
            entry_cut = prep + 210 * MINUTE
            require(entry_cut == instant(s["entryObservationCutUtc"]), "Entry cutoff disagrees")
            end = min(prep.replace(hour=0) + timedelta(days=1),
                      instant(report["rawEnd"]) - timedelta(hours=offset))
            through = entry_cut
            while through < end and native(through, offset) in frames["M1"]:
                through += MINUTE
            require(through == cutoff, "Continuous follow-up cutoff disagrees")
            a, b = (extract_arm(s[arm], cutoff, frames["M1"], offset) for arm in ("v2", "v3"))
            require(a["sequenceId"] == b["sequenceId"] and a["direction"] == b["direction"], "Paired take disagrees")
            entry_a, entry_b = (x["modeledEntry"] for x in (a, b))
            shared = bool(entry_a and entry_b and all(entry_a["outcome"][k] == entry_b["outcome"][k]
                          for k in ("entryUtc", "entryPrice", "direction", "stop", "target", "stopPivotId", "targetReferenceIds", "realignmentId")))
            x, y = (r["timingMinutes"]["anchorToM5"] for r in (a, b))
            pairs.append({"date": s["date"], "coverage": coverage, "entryCutUtc": s["entryObservationCutUtc"],
                          "continuousCutUtc": s["continuousObservationCutUtc"], "v2": a, "v3": b,
                          "pairedComparison": {"extension": a["firstBlocker"] == "UnresolvedSameSideAnchorReplacement",
                                               "entry": "Shared" if shared else "Different" if entry_a and entry_b else
                                               "V2Only" if entry_a else "V3Only" if entry_b else "None",
                                               "intervalDeltaV3MinusV2": y - x if x is not None and y is not None else None}})
        hypotheses.append({"offsetHours": offset, "sessions": pairs,
                           "summary": {arm: summarize([p[arm] for p in pairs]) for arm in ("v2", "v3")},
                           "extensionsV3": summarize([p["v3"] for p in pairs if p["pairedComparison"]["extension"]])})
    result = {"schema": "moneyway.nasdaq.anchor-confirmation-timing.v1", "protocolId": PROTOCOL,
              "protocolSha256": PROTOCOL_SHA, "commit": args.commit, "datasetId": report["datasetId"],
              "packetSha256": PACKET_SHA, "sourcePins": report["sourcePins"], "workerSha256": digest(args.worker),
              "reportSha256": digest(args.report), "availabilityModel": report["availabilityModel"],
              "hypotheses": hypotheses}
    with args.output.open("x", encoding="utf-8", newline="\n") as f:
        f.write(json.dumps(result, indent=2, ensure_ascii=False, default=str) + "\n")


if __name__ == "__main__":
    main()
