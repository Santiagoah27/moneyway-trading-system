"""Paired virtual accounting. Exposure is fixed at USD 10,000 for illustration only."""
import math
from statistics import mean

from reduced_buy_v1.inference import require


def row(day, accepted, entry, exit_mark, incidents):
    side = accepted.get("decision")
    require(side in (None, "BUY", "ABSTAIN"), "Policy")
    price = entry.ask_open if entry else None
    final = exit_mark.bid_close if exit_mark else None
    value = control = crossing = gross = None
    state = "ND"
    if side:
        if entry and exit_mark:
            scale = 10000 / entry.opening
            control = (final - price) * scale
            gross = (exit_mark.closing - entry.opening) * scale
            crossing = (price-entry.bid_open + exit_mark.ask_close-final) * scale / 2
            require(abs(gross - crossing - control) < 1e-8, "Crossing applied once")
        if side == "ABSTAIN":
            state, value = side, 0.
        elif not entry:
            state = "EntryUnknown"
        elif not exit_mark:
            state = "Censored"
        else:
            state, value = "Resolved", control
    # USD 10,000 fixed notional times bp / 10,000. No compounding.
    return dict(day=day, decision=side, status=state,
                technical="Incident" if incidents else "OK", timelyDecision=side is not None,
                endpointsComplete=control is not None,
                forecastBp=accepted.get("forecastBp"),
                estimateBp=accepted.get("costBp"), entryAsk=price, exitBid=final,
                virtualEntry=price if side == "BUY" else None,
                virtualExit=final if side == "BUY" and entry else None,
                grossControlBp=gross, crossingBp=crossing, policyBp=value, controlBp=control,
                illustrativeUSD=value, controlUSD=control,
                pairedBp=None if control is None else value-control, incidents=list(incidents))


def _avg(xs):
    return mean(xs) if xs else None


def metrics(rows, control=False):
    carry = peak = 0.
    key = "controlBp" if control else "policyBp"
    known = [r for r in rows if r[key] is not None]
    signals = [r for r in rows if r["decision"] and (control or r["decision"] == "BUY")]
    opened = [r for r in signals if r["entryAsk"] is not None]
    trades = [r[key] for r in signals if r[key] is not None]
    wins, losses = [v for v in trades if v > 0], [v for v in trades if v < 0]
    dd = 0.
    for r in known:
        carry += r[key]
        peak = max(peak, carry)
        dd = max(dd, peak - carry)
    total = math.fsum(trades) if known else None
    resolved = [r for r in signals if r[key] is not None]
    return dict(signals=len(signals), opened=len(opened), resolved=len(trades),
                frequency=len(signals)/len(rows) if rows else None,
                wins=len(wins), losses=len(losses), flat=trades.count(0),
                meanWinBp=_avg(wins), meanLossBp=_avg(losses),
                profitFactor=sum(wins)/-sum(losses) if losses else None,
                known=len(known), unknown=len(rows)-len(known), partial=len(known)!=len(rows),
                coverage=len(known)/len(rows) if rows else None,
                resolution=len(trades)/len(signals) if signals else None,
                perTradeBp=_avg(trades), perSessionBp=_avg([r[key] for r in known]),
                sumBp=total, cumulativeBp=carry if known else None,
                illustrativeUSD=total, endingReferenceUSD=10000+total if known else None,
                drawdownBp=dd if known else None,
                meanExpectedCostBp=_avg([r["estimateBp"] for r in resolved]),
                meanCostErrorBp=_avg([r["crossingBp"] - r["estimateBp"] for r in resolved]),
                meanCrossingBp=_avg([r["crossingBp"] for r in resolved]),
                costBp=sum(r["crossingBp"] for r in resolved) if known else None,
                stressBp={str(k): total-k*len(trades) if known else None for k in (1, 2)})


def summary(rows, planned):
    pairs = [r for r in rows if r["pairedBp"] is not None]
    abstained = [r["pairedBp"] for r in pairs if r["decision"] == "ABSTAIN"]
    diffs = [r["pairedBp"] for r in pairs]
    return dict(planned=planned, elapsed=len(rows), remaining=planned-len(rows),
                observed=sum(r["decision"] is not None for r in rows),
                abstentions=sum(r["decision"] == "ABSTAIN" for r in rows),
                incidents=sum(bool(r["incidents"]) for r in rows),
                policy=metrics(rows), alwaysBuy=metrics(rows, True),
                paired=len(pairs), pairedSumBp=math.fsum(diffs) if pairs else None,
                incrementalPerSessionBp=_avg(diffs),
                avoidedLossBp=sum(max(0., x) for x in abstained) if abstained else None,
                forgoneGainBp=sum(max(0., -x) for x in abstained) if abstained else None,
                savedCrossingBp=sum(r["crossingBp"] for r in pairs
                                    if r["decision"] == "ABSTAIN") if pairs else None)


def report(records, census, through):
    """Month and campaign to date. A missed past open stays unknown in the denominator."""
    require(through in census and list(census) == sorted(set(census)), "Census")
    days = [d for d in census if d <= through]
    index = {r["day"]: r for r in records}
    require(len(index) == len(records) and index.keys() <= set(days), "Duplicate or out of scope")
    rows = [index[d] if d in index else row(d, {}, None, None, ["MissingSession"]) for d in days]
    months = {d[:7] for d in days}
    return dict(daily=rows, cumulative=summary(rows, len(census)),
                months={k: summary([r for r in rows if r["day"].startswith(k)],
                                   sum(d.startswith(k) for d in census)) for k in sorted(months)})
