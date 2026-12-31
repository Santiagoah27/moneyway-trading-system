"""Stage B preparation only. Event-driven rehearsal with injected clock, inbox and witness."""
from dataclasses import asdict
import subprocess
import json
import os
from pathlib import Path
import secrets

from reduced_buy_v1 import inference as m
from reduced_buy_v1.proof import Bar, _mark, encode
from reduced_buy_v1.inference import MINUTE as M, require, Unavailable, digest
from . import ledger, timestamp

DOC = m.ROOT / "docs/research/nasdaq-reduced-shadow-v1"
CENSUS = "2cd1ea33544e4fe777c30678fa59a2996df72b64758f1ab526fc12c3df1162df"
STAGE_A = "2da85325100d3bf9dc76c1b9d843441cf4c40b90de8f20b275d4785f7871ed0b"
FLAGS = ("permission", "calendar", "privateStorage", "ntp", "timezone", "connected",
         "subscription", "localDemo", "readerIdentity", "witnessReady")
GENESIS = "0" * 64


def plans():
    data = json.loads(m.pinned(DOC / "census.json", CENSUS))
    require(data["stageA"] == m.verify_package(STAGE_A) and data["model"] == m.MODEL_SHA256
            and data["candidate"] == m.CANDIDATE
            and all(data[x] is False for x in ("active", "authorized", "orders")), "Scope")
    calendar = data["calendarET"]
    index, stamps = {}, set()
    for r in data["sessions"]:
        p = m.schedule(calendar, r["day"])
        require(p.start == r["cashOpenMs"] and list(p.history) == r["historyMs"]
                and [k for k, n in p.calendar if n][:-1] == r["prior"]
                and len(p.opening) == r["openingCount"]
                and (p.entry, p.last) == (r["entryMs"], r["lastMs"]), "Clock")
        index[p.day] = p
        stamps.update((*p.history, *p.opening, p.entry, p.last))
    require(list(index) == [k for k, v in calendar.items() if k >= "2027-01-04" and v]
            and len(index) == 19 and len(stamps) == data["uniquePairs"] == 711, "Census")
    return index


def verify_package(pin):
    spec = json.loads(m.pinned(DOC / "approval.json", pin))
    require(spec["stageA"] == STAGE_A and spec["census"] == CENSUS
            and spec["state"] == "PendingOwnerReview" and spec["active"] is False, "Approval")
    for name, expected in spec["filesLF"].items():
        f = (m.ROOT / name).resolve()
        require(f.is_relative_to(m.ROOT), "Package path")
        m.pinned(f, expected)
    from .inbox import render
    index = plans()
    require(spec["renderedJavaLF"] == {day: digest(render(day, index).encode("ascii"))
                                      for day in index}, "Dated reader")
    return index


class RFC3161:
    """No network client. Exchange accepts only DER, never raw decisions or the private salt."""
    def __init__(self, trust, exchange):
        self.trust, self.exchange = trust, exchange

    def issue(self, commitment):
        q = timestamp.request(self.trust, commitment)
        return dict(request=q.hex(), response=self.exchange(q).hex())

    def verify(self, commitment, token):
        return timestamp.verify(self.trust, commitment, bytes.fromhex(token["request"]),
                                bytes.fromhex(token["response"]))


class Journal:
    """Exclusive append-only files with readback on two roots. A split write blocks release."""
    def __init__(self, roots, day, previous):
        a, b = (Path(p).resolve() for p in roots)
        require(not a.is_relative_to(b) and not b.is_relative_to(a), "Separate roots")
        self.paths = [r / m.CANDIDATE / day for r in (a, b)]
        self.previous = previous
        self.day = day

    def reserve(self):
        for path in self.paths:
            try:
                path.mkdir(parents=True, exist_ok=False)
            except FileExistsError as exc:
                raise m.IntegrityError("DuplicateAttempt") from exc

    def append(self, event, body):
        raw = encode(dict(event=event, day=self.day, previous=self.previous, body=body))
        for path in self.paths:
            f = path / (event + ".json")
            with f.open("xb") as handle:
                handle.write(raw)
                handle.flush()
                os.fsync(handle.fileno())
            require(f.read_bytes() == raw, "Readback")
        self.previous = digest(raw)

    def read(self, event):
        files = [p / (event + ".json") for p in self.paths]
        require(all(f.is_file() and not f.is_symlink() for f in files), "Missing evidence")
        raw = files[0].read_bytes()
        require(raw == files[1].read_bytes(), "Copy mismatch")
        data = json.loads(raw)
        require(data["day"] == self.day and data["event"] == event
                and data["previous"] == self.previous, "Chain")
        self.previous = digest(raw)
        return data["body"]


def decode(raw, t):
    """Reader wire format: UTC open, side-specific receipts, BID then ASK OHLCV."""
    fields = raw.decode("ascii").strip().split(",")
    require(len(fields) == 13 and int(fields[0]) == t, "Reader identity")
    return tuple(Bar(side, t, int(fields[i+1]), tuple(map(float, fields[3+5*i:8+5*i])))
                 for i, side in enumerate(("BID", "ASK")))


def admission(checks):
    require(set(checks) == {*FLAGS, "disk", "ram", "headroom"}, "Unexpected telemetry")
    for flag in FLAGS:
        if checks.get(flag) is not True:
            raise Unavailable(flag)
    for name, limit in (("disk", 10), ("ram", 3), ("headroom", 6)):
        value = checks.get(name)
        if type(value) is not int or value < limit * 2**30:
            raise Unavailable(name)


def _observe(stream, plan, t, floor):
    history = t < plan.start
    deadline = plan.start if history else t + 2*M
    admission(stream.health())
    pair = stream.receive(t, deadline)
    now = stream.now()
    checks = stream.health()
    admission(checks)
    if not floor <= now < deadline:
        raise Unavailable("LateOrReversedClock")
    if stream.suspended(t):
        raise Unavailable("SuspendedMinute")
    _mark(pair, t, now, [], history_open=plan.start if history else None)
    return dict(at=now, bars=[asdict(b) for b in pair], checks=checks)


def unpack(item, t, floor, deadline, history=None):
    admission(item["checks"])
    require(floor <= item["at"] < deadline, "Invalid observation time")
    pair = tuple(Bar(**dict(b, ohlcv=tuple(b["ohlcv"]))) for b in item["bars"])
    return _mark(pair, t, item["at"], [], history_open=history)


def predict(plan, prefix, start):
    marks = {}
    for t, item in zip(plan.history + plan.opening, prefix, strict=True):
        history = plan.start if t < plan.start else None
        marks[t] = unpack(item, t, start, history or t+2*M, history)
        start = item["at"]
    return m.infer(plan, marks)


def verify_time(plan, receipt, window, verified):
    lo, hi = window
    require(plan.start+30*M <= receipt < plan.entry and receipt <= verified < plan.entry
            and plan.start+30*M <= lo < hi < plan.entry
            and receipt <= hi and lo <= verified, "UnprovenTime")


def _commitment(receipt_hash):
    return b"MoneyWay-shadow-v1\x00" + bytes.fromhex(receipt_hash)


def rehearse(roots, day, previous, pin, stream, witness):
    """Synthetic sessions only. No real clearance, scheduling or transport entry point."""
    index = verify_package(pin)
    require(day in index and stream.synthetic is True, "Rehearsal only")
    require(len(bytes.fromhex(previous)) == 32 and
            (day != next(iter(index)) or previous == GENESIS), "Prior custody")
    p = index[day]
    start = stream.now()
    initial = stream.health()
    admission(initial)
    require(p.start - 30*M <= start < p.start, "Missed preflight")
    journal = Journal(roots, day, previous)
    journal.reserve()
    journal.append("start", dict(package=pin, initial=initial, at=start, mode="SyntheticOnly"))
    issues, prefix, accepted = [], [], {}
    floor = start
    try:
        for t in p.history + p.opening:
            item = _observe(stream, p, t, floor)
            prefix.append(item)
            floor = item["at"]
        decision = predict(p, prefix, start)
        generated = stream.now()
        require(floor <= generated < p.entry, "Late prediction")
        journal.append("prediction", dict(prefix=prefix, at=generated, decision=decision))
        receipt = stream.now()
        require(generated <= receipt < p.entry, "Late receipt")
        journal.append("receipt", dict(at=receipt, salt=secrets.token_hex(32)))
        commitment = _commitment(journal.previous)
        admission(stream.health())
        require(receipt <= stream.now() < p.entry, "Missed witness window")
        token = witness.issue(commitment)
        journal.append("anchor", token)
        bounds = witness.verify(commitment, token)
        checks = stream.health()
        admission(checks)
        verified = stream.now()
        verify_time(p, receipt, bounds, verified)
        journal.append("accepted", dict(at=verified, bounds=bounds, checks=checks))
        accepted, floor = decision, verified
    except (TimeoutError, OSError, ValueError, subprocess.TimeoutExpired) as exc:
        # A partial attempt stays occupied. No retrospective decision, substitute or retry.
        issues.append("NotEvaluable:" + (str(exc) if isinstance(exc, (Unavailable, m.IntegrityError))
                                          else type(exc).__name__))
        journal.append("incident", dict(at=stream.now(), reason=issues[0], prefix=prefix))
    marks = []
    if accepted:
        halted = False
        for event, t in (("entry", p.entry), ("exit", p.last)):
            try:
                if halted:
                    raise Unavailable("Interrupted")
                item = _observe(stream, p, t, floor)
            except (ValueError, TimeoutError, OSError) as exc:
                halted = (isinstance(exc, m.IntegrityError)
                          or str(exc) in (*FLAGS, "disk", "ram", "headroom", "Interrupted"))
                issues.append(event + ":" + (str(exc) if isinstance(exc, Unavailable) else type(exc).__name__))
                item = dict(issue=issues[-1])
            journal.append(event, item)
            marks.append(None if "issue" in item else unpack(item, t, floor, t+2*M))
            if "at" in item:
                floor = item["at"]
    else:
        marks = [None, None]
    result = ledger.row(day, accepted, *marks, issues)
    journal.append("ledger", result)
    return journal.previous


def replay(roots, day, previous, terminal, pin, witness, *, interrupted=False):
    """No writes or network. Only release a ledger matching the two chains and prior pin."""
    p = verify_package(pin)[day]
    journal = Journal(roots, day, previous)
    contents = [{f.name for f in path.iterdir()} for path in journal.paths]
    require(contents[0] == contents[1], "Copy mismatch")
    names = contents[0]
    if interrupted:
        require("ledger.json" not in names, "Use normal replay")
    start = journal.read("start")
    require(start["package"] == pin and start["mode"] == "SyntheticOnly"
            and p.start-30*M <= start["at"] < p.start, "Scope")
    admission(start["initial"])
    issues, marks, accepted = [], [], {}
    if "incident.json" in names or (interrupted and "accepted.json" not in names):
        for event in ("prediction", "receipt", "anchor"):
            if event + ".json" in names:
                journal.read(event)
        issues.append(journal.read("incident")["reason"] if "incident.json" in names else "Interrupted")
        marks = [None, None]
    else:
        record = journal.read("prediction")
        accepted = predict(p, record["prefix"], start["at"])
        require(encode(accepted) == encode(record["decision"]), "Inference mismatch")
        receipt = journal.read("receipt")
        require(record["prefix"][-1]["at"] <= record["at"] <= receipt["at"], "Generation")
        commitment = _commitment(journal.previous)
        bounds = witness.verify(commitment, journal.read("anchor"))
        ack = journal.read("accepted")
        admission(ack["checks"])
        require(list(bounds) == ack["bounds"], "Changed time")
        verify_time(p, receipt["at"], bounds, ack["at"])
        floor = ack["at"]
        for event, t in (("entry", p.entry), ("exit", p.last)):
            if interrupted and event + ".json" not in names:
                issues.append(event + ":Interrupted")
                marks.append(None)
                continue
            item = journal.read(event)
            if "issue" in item:
                issues.append(item["issue"])
                marks.append(None)
            else:
                marks.append(unpack(item, t, floor, t+2*M))
                floor = item["at"]
    if interrupted:
        require(journal.previous == terminal, "Unverified prefix")
        return ledger.row(day, accepted, *marks, issues + ["IncompleteJournal"])
    result = ledger.row(day, accepted, *marks, issues)
    require(encode(journal.read("ledger")) == encode(result) and journal.previous == terminal,
            "Ledger mismatch")
    return result


def reconcile(roots, terminals, pin, witness, through):
    """Check the whole released prefix, including absences, before presenting any economics."""
    index = verify_package(pin)
    require(through in index and set(terminals) <= {d for d in index if d <= through},
            "Release scope")
    previous = GENESIS
    rows = []
    for day in index:
        if day > through:
            break
        if day not in terminals:
            require(not any((root / m.CANDIDATE / day).exists() for root in roots),
                    "Undeclared attempt")
            continue
        terminal, interrupted = terminals[day]
        rows.append(replay(roots, day, previous, terminal, pin, witness, interrupted=interrupted))
        previous = terminal
    return ledger.report(rows, index, through)
