"""Offline receipt and seal simulator. All times and bilateral events are injected fixtures."""
from dataclasses import dataclass
from datetime import date
import json
import math
import os

from . import inference as model
from .inference import MINUTE, IntegrityError, Unavailable, digest, require


@dataclass(frozen=True)
class Bar:
    side: str
    opened_ms: int
    received_ms: int
    ohlcv: tuple
    symbol: str = model.SYMBOL
    interval: str = "M1"


@dataclass(frozen=True)
class Snapshot:
    day: str
    calendar: dict
    pairs: dict
    suspended: frozenset = frozenset()


def encode(value):
    return (json.dumps(value, sort_keys=True, allow_nan=False, separators=(",", ":")) + "\n").encode()


def _mark(pair, t, now, receipts, *, history_open=None):
    """Admit a completed bilateral M1. No replacement with a later or earlier bar."""
    if not isinstance(pair, tuple) or len(pair) != 2:
        raise Unavailable("IncompletePair")
    sides = []
    for expected, bar in zip(("BID", "ASK"), pair, strict=True):
        if (not isinstance(bar, Bar) or bar.side != expected or bar.symbol != model.SYMBOL
                or bar.interval != "M1" or type(bar.opened_ms) is not int or bar.opened_ms != t):
            raise Unavailable("InvalidBarIdentity")
        stamp = bar.received_ms
        if type(stamp) is not int:
            raise Unavailable("TemporalIncident")
        if (not isinstance(bar.ohlcv, tuple) or len(bar.ohlcv) != 5
                or not all(type(p) in (float, int) and math.isfinite(p) for p in bar.ohlcv)):
            raise Unavailable("InvalidBidAsk")
        receipts.append(dict(openUtcMs=t, receivedUtcMs=stamp, side=expected,
                             payloadSha256=digest(encode(bar.ohlcv))))
        if stamp < t + MINUTE or stamp > now:
            raise Unavailable("TemporalIncident")
        if history_open is not None:
            if stamp < history_open - 30 * MINUTE:
                raise Unavailable("TemporalIncident")
            if stamp >= history_open:
                raise Unavailable("LateReceipt")
        elif stamp >= t + 2 * MINUTE:
            raise Unavailable("LateReceipt")
        o, h, low, c, v = bar.ohlcv
        if not 0 < low <= min(o, c) <= max(o, c) <= h or v < 0:
            raise Unavailable("InvalidBidAsk")
        if v == 0:
            raise Unavailable("ActivityIndeterminate")
        sides.append(bar.ohlcv)
    bid, ask = sides
    if any(b > a for b, a in zip(bid[:4], ask[:4], strict=True)):
        raise Unavailable("InvalidBidAsk")
    return model.Mark(bid[0], bid[3], ask[0], ask[3])


def _prediction(snapshot, manifest, now):
    record = dict(mode="SyntheticOnly", candidate=model.CANDIDATE, manifestLF=manifest,
                  modelLF=model.MODEL_SHA256, dateET=snapshot.day, source=model.SYMBOL,
                  period="M1", observedUtcMs=now, receipts=[], decision=None)
    try:
        plan = model.schedule(snapshot.calendar, snapshot.day)
        record.update(calendar=plan.calendar, decisionUtcMs=plan.start + 30 * MINUTE,
                      entryUtcMs=plan.entry, closeUtcMs=plan.last + MINUTE)
        if not record["decisionUtcMs"] <= now < plan.entry:
            raise Unavailable("OutsideWindow")
        marks = {}
        for t in plan.history + plan.opening:
            record["checkingUtcMs"] = t
            if t in snapshot.suspended:
                raise Unavailable("SuspendedMinute")
            if t not in snapshot.pairs:
                raise Unavailable("ContextIncomplete" if t < plan.start else "OpeningIncomplete")
            marks[t] = _mark(snapshot.pairs[t], t, now, record["receipts"],
                             history_open=plan.start if t < plan.start else None)
        record.update(model.infer(plan, marks))
        del record["checkingUtcMs"]
        record["status"] = "Scored"
    except Unavailable as issue:
        record.update(status="ND", reason=str(issue))
    return record


def _status(prediction, receipt, checked):
    decision = prediction["decision"]
    reason = prediction.get("reason")
    if not prediction["observedUtcMs"] <= receipt["recordedUtcMs"] <= checked:
        reason = "TemporalIncident"
    elif decision and checked >= prediction["entryUtcMs"]:
        reason = "LateSeal"
    return dict(mode="SyntheticOnly", receiptSha256=digest(encode(receipt)), verifiedUtcMs=checked,
                status="ND" if reason else "Accepted", decision=None if reason else decision,
                reason=reason)


def _write(folder, name, obj):
    raw = encode(obj)
    path = folder / name
    with path.open("xb") as out:
        out.write(raw)
        out.flush()
        os.fsync(out.fileno())
    require(path.read_bytes() == raw, "Write verification")
    return digest(raw)


def _folder(root, day):
    require(day == date.fromisoformat(day).isoformat(), "Invalid date")
    return root / model.CANDIDATE / day


def _time(value):
    require(type(value) is int and value > 0, "Invalid UTC clock")
    return value


def seal_fixture(root, snapshot, manifest, clock):
    """A single exclusive attempt. An interrupted folder cannot be resumed as a new prediction."""
    model.verify_package(manifest)
    folder = _folder(root, snapshot.day)
    try:
        folder.mkdir(parents=True, exist_ok=False)
    except FileExistsError as error:
        raise IntegrityError("DuplicateAttempt") from error
    prediction = _prediction(snapshot, manifest, _time(clock()))
    pin = _write(folder, "prediction.json", prediction)
    receipt = dict(predictionSha256=pin, recordedUtcMs=_time(clock()))
    _write(folder, "receipt.json", receipt)
    # This sample follows both read-backs. The draft alone never admits a decision.
    status = _status(prediction, receipt, _time(clock()))
    return _write(folder, "status.json", status)


def replay(root, snapshot, manifest, status_pin):
    """Verify the trusted terminal digest, prefix, both receipts and acceptance without writing."""
    model.verify_package(manifest)
    folder = _folder(root, snapshot.day)

    def read(name, expected):
        try:
            raw = (folder / name).read_bytes()
            require(digest(raw) == expected, "Broken seal")
            return json.loads(raw)
        except (OSError, json.JSONDecodeError) as error:
            raise IntegrityError("Incomplete seal") from error

    status = read("status.json", status_pin)
    receipt = read("receipt.json", status["receiptSha256"])
    prediction = read("prediction.json", receipt["predictionSha256"])
    check = _prediction(snapshot, manifest, _time(prediction["observedUtcMs"]))
    require(encode(prediction) == encode(check), "Replay mismatch")
    require(_status(check, receipt, _time(status["verifiedUtcMs"])) == status, "Invalid acceptance")
    return status


def settle_fixture(root, snapshot, manifest, status_pin, endpoints, now):
    """Only synthetic endpoint arithmetic. Does not persist, route or place exposures."""
    status = replay(root, snapshot, manifest, status_pin)
    decision = status["decision"]
    result = dict(mode="SyntheticOnly", statusSha256=status_pin, decision=decision,
                  policyBp=None, alwaysBuyBp=None, receipts=[], asOfUtcMs=_time(now))
    if decision is None:
        return dict(result, status="ND", reason=status["reason"])
    plan = model.schedule(snapshot.calendar, snapshot.day)
    if decision == "ABSTAIN":
        result.update(status="ABSTAIN", policyBp=0.0)
    marks, issues = {}, {}
    for t in (plan.entry, plan.last):
        if now < t + MINUTE:
            issues[t] = "Waiting"
            continue
        try:
            if t in snapshot.suspended:
                raise Unavailable("SuspendedMinute")
            marks[t] = _mark(endpoints.get(t), t, now, result["receipts"])
        except Unavailable as issue:
            issues[t] = str(issue)
    if issues:
        first = min(issues)
        fault = "EntryUnknown" if first == plan.entry else "Censored"
        if now < first + 2 * MINUTE:
            fault = "Waiting"
        if decision == "BUY":
            result["status"] = fault
        return dict(result, controlStatus=fault, incidents=issues)
    entry, bar = marks[plan.entry], marks[plan.last]
    scale = 10000 / entry.opening
    buy = (bar.bid_close - entry.ask_open) * scale
    gross = (bar.closing - entry.opening) * scale
    spread = (entry.ask_open - entry.bid_open + bar.ask_close - bar.bid_close) * scale / 2
    require(abs(gross - spread - buy) < 1e-8, "Bilateral identity")
    result.update(controlStatus="Resolved", alwaysBuyBp=buy, grossBp=gross, crossingBp=spread)
    if decision == "BUY":
        result.update(status="Resolved", policyBp=buy)
    return result
