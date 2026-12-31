"""Dated supervised shadow. No broker API, retries, scheduling or publication from capture."""
import secrets
import subprocess

from . import campaign as c, ledger
from reduced_buy_v1.inference import MINUTE as M, require, Unavailable, IntegrityError
from reduced_buy_v1.proof import encode

PACKAGE = "f5c0b808afa392503b8c24a9aa483c24db185249da993b976c4c15f93ebc2bbd"
APPROVAL = "7706d03d83aa8aaa79f5f247f93aaead47a563ef6d6d09090b8f314cf610d78c"
ID = "MW-REDUCED-SHADOW-202701-V1"
MODE = "SupervisedShadow"
FAILURES = (ValueError, OSError, subprocess.TimeoutExpired)


def deadline(stream, lower, upper):
    c.admission(stream.health())
    at = stream.now()
    require(lower <= at and at+getattr(stream, "uncertainty", 0) < upper, "Clock")
    return at


def cause(exc):
    # No exception payloads from the network or parser in publicly readable logs.
    return str(exc) if isinstance(exc, (IntegrityError, Unavailable)) else type(exc).__name__


def collect(journal, plan, stream, witness, grant):
    """Called only inside an exclusive reservation. Return the chain tip, never the decision."""
    p = plan
    start = floor = deadline(stream, p.start-30*M, p.start)
    uncertainty = getattr(stream, "uncertainty", 0)
    journal.append("start", dict(package=PACKAGE, grant=grant, mode=MODE, uncertainty=uncertainty,
                                 at=start, checks=stream.health()))
    issues, prefix, accepted = [], [], {}
    marks = [None, None]
    try:
        stream.arm()
        for t in p.history + p.opening:
            item = c._observe(stream, p, t, floor)
            prefix.append(item)
            floor = item["at"]
        decision = c.predict(p, prefix, start)
        generated = deadline(stream, max(floor, p.entry-M), p.entry)
        journal.append("prediction", dict(prefix=prefix, at=generated, decision=decision))
        receipt = deadline(stream, generated, p.entry)
        journal.append("receipt", dict(at=receipt, salt=secrets.token_hex(32)))
        commitment = c._commitment(journal.previous)
        deadline(stream, receipt, p.entry)
        token = witness.issue(commitment)
        journal.append("anchor", token)
        bounds = witness.verify(commitment, token)
        checks = stream.health()
        c.admission(checks)
        verified = stream.now()
        c.verify_time(p, receipt, bounds, verified)
        require(verified+uncertainty < p.entry, "Uncertain verification time")
        journal.append("accepted", dict(at=verified, bounds=bounds, checks=checks))
        accepted, floor = decision, verified
    except FAILURES as exc:
        issues.append("NotEvaluable:" + cause(exc))
        journal.append("incident", dict(at=stream.now(), reason=issues[0], prefix=prefix))
    if accepted:
        for i, (event, t) in enumerate((("entry", p.entry), ("exit", p.last))):
            try:
                item = c._observe(stream, p, t, floor)
                marks[i] = c.unpack(item, t, floor, t+2*M)
                floor = item["at"]
            except FAILURES as exc:
                issues.append(event + ":" + cause(exc))
                item = dict(issue=issues[-1])
            journal.append(event, item)
    journal.append("ledger", ledger.row(p.day, accepted, *marks, issues))
    return journal.previous


def _replay(roots, p, previous, seal, witness):
    """No transport. Accept only identical, externally pinned journals or interrupted prefixes."""
    j = c.Journal(roots, p.day, previous)
    names = {f.name for f in j.paths[0].iterdir()}
    require(names == {f.name for f in j.paths[1].iterdir()}, "Split journal")

    def read(event):
        require(event+".json" in names, "Missing record")
        names.remove(event+".json")
        return j.read(event)

    start = read("start")
    require(start["mode"] == MODE and start["package"] == PACKAGE
            and start["grant"] == seal["grant"]
            and p.start-30*M <= start["at"] < p.start, "Release identity")
    c.admission(start["checks"])
    interrupted = "ledger.json" not in names
    require(interrupted is seal["interrupted"], "Restart state")
    issues, decision, marks = [], {}, [None, None]
    if "accepted.json" in names:
        pred = read("prediction")
        decision = c.predict(p, pred["prefix"], start["at"])
        require(encode(pred["decision"]) == encode(decision), "Prediction drift")
        receipt = read("receipt")
        require(len(bytes.fromhex(receipt["salt"])) == 32 and
                p.entry-M <= pred["prefix"][-1]["at"] <= pred["at"] <= receipt["at"], "Receipt")
        commitment = c._commitment(j.previous)
        bounds = witness.verify(commitment, read("anchor"))
        ack = read("accepted")
        c.admission(ack["checks"])
        require(ack["bounds"] == list(bounds), "Timestamp drift")
        floor = ack["at"]
        c.verify_time(p, receipt["at"], bounds, floor)
        require(0 <= start["uncertainty"] < p.entry-floor, "Verification margin")
        for i, (event, t) in enumerate((("entry", p.entry), ("exit", p.last))):
            if interrupted and event+".json" not in names:
                require("exit.json" not in names, "Skipped entry")
                issues.append(event+":Interrupted")
                continue
            item = read(event)
            if "issue" in item:
                issues.append(item["issue"])
            else:
                marks[i] = c.unpack(item, t, floor, t+2*M)
                floor = item["at"]
    else:
        for event in ("prediction", "receipt", "anchor"):
            if event+".json" not in names:
                break
            read(event)
        issues.append(read("incident")["reason"] if "incident.json" in names else "Interrupted")
    if interrupted:
        issues.append("IncompleteJournal")
    row = ledger.row(p.day, decision, *marks, issues)
    if not interrupted:
        require(encode(read("ledger")) == encode(row), "Ledger drift")
    require(not names and j.previous == seal["terminal"], "Unverified evidence")
    return row


def reconcile(roots, through, index, witness, now):
    plans = c.verify_package(PACKAGE)
    require(through in plans and now >= plans[through].last+M, "Before close")
    dates = [day for day in plans if day <= through]
    require(set(index) == set(dates), "External census")
    rows, previous = [], c.GENESIS
    for day in dates:
        seal = index[day]
        if seal is None:
            require(not any((root/c.m.CANDIDATE/day).exists() for root in roots), "Hidden attempt")
        else:
            rows.append(_replay(roots, plans[day], previous, seal, witness))
            previous = seal["terminal"]
    return ledger.report(rows, plans, through)
