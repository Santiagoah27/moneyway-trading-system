"""Read the sealed private archive once. Export only availability and causal boundaries."""
import csv
import io
import json
import sys
from pathlib import Path

BASE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(BASE / "tools/market-data/jforex"))
import custody as c
import monitor

DOC = BASE / "docs/research"
SOURCE = DOC / "nasdaq-historical-data-semantic-contract-v1"
PRIOR = DOC / "nasdaq-strategic-discovery-v2-results"
OUTPUT = DOC / "nasdaq-interruption-aware-eligibility-v1"
ARCHIVE = monitor.STATION / "quarantine"
INDEX = "0d32328020ffd2aa9c04fdcbbc6993f6ef70b392e354b47fff64082fb3fc928b"
CALENDAR = "56a5ebce37a7ee1fae84a601f242767d83d596784d7dc5120c71c17ae0ea8016"
CAL = DOC / "nasdaq-jforex-temporal-stage-a-results-v1/c2-c4-proposal.tsv"
# Local minutes in America/Bogota (UTC-5 for these dates). Only fully closed rows.
START, OPEN, END, MIDNIGHT = 120, 510, 660, 1440
SIGNAL_ROWS = END - 1 - START
WINDOW = OPEN - START


def checked_table(path, seal):
    raw = c.read(path).replace(b"\r\n", b"\n")
    c.check(c.digest(raw) == seal, "Table changed")
    return list(csv.DictReader(io.StringIO(raw.decode()), delimiter="\t"))


def table(records):
    stream = io.StringIO()
    writer = csv.DictWriter(stream, fieldnames=list(records[0]), delimiter="\t", lineterminator="\n")
    writer.writeheader()
    writer.writerows(records)
    return stream.getvalue().encode()


def clock(t):
    return "-" if t is None else "%02d:%02d" % divmod(t, 60)


class Activity:
    """Adapter for custody.inspect. Only activity metadata leaves a block."""

    def __init__(self):
        self.active = {s: bytearray() for s in c.SIDES}

    def accept(self, side, t, line, mask):
        seq = self.active[side]
        c.check(t == c.FIRST + len(seq)*c.MINUTE and mask in (1, 5, 7), "Chronology")
        seq.append(mask != 7)
        return 0


def private_activity():
    monitor.guard(monitor.resources(), True)
    raw_index = c.read(ARCHIVE.parent / "custody-index.json")
    c.check(c.digest(raw_index) == INDEX, "Custody index")
    index = json.loads(raw_index)["quarantine"]
    c.directory(ARCHIVE)
    found = {p.relative_to(ARCHIVE).as_posix() for p in ARCHIVE.rglob("*") if p.is_file()}
    c.check(found == set(index) and len(index) == 428, "Quarantine contents")
    for name in sorted(index):
        c.check(c.digest(c.read(ARCHIVE / name)) == index[name], "Quarantine digest")
    complete = json.loads(c.read(ARCHIVE / "complete.json"))
    c.check(complete["pairs"] == 61 and complete["state"] == "Quarantined"
            and complete["plan"] == c.PLAN, "Incomplete acquisition")
    snapshot = Activity()
    bids = None
    for q in c.schedule(SOURCE / "proposed-blocks.tsv"):
        monitor.resources()
        folder = f"{(q.seq+1)//2:02}.sealed/"
        receipt = json.loads(c.read(ARCHIVE / (folder + q.side + ".json")))
        file = folder + q.side + ".csv"
        c.check(receipt["rows"] == q.count and receipt["sha256"] == index[file]
                and receipt["side"] == q.side and receipt["sequence"] == q.seq
                and receipt["firstOpenUtcMs"] == q.first and receipt["lastOpenUtcMs"] == q.last,
                "Unbound block")
        values, stats = c.inspect(ARCHIVE / file, q, index[file], snapshot, bids)
        c.check(all(receipt[k] == stats[k] for k in ("flatZero", "flatPositive")), "Activity drift")
        bids = values if q.side == "BID" else None
        del values
    bid, ask = (snapshot.active[s] for s in c.SIDES)
    c.check(len(bid) == len(ask) == (c.END-c.FIRST)//c.MINUTE, "Side extent")
    monitor.resources()
    return bytes(a & b for a, b in zip(bid, ask, strict=True))


def first_loss(closed):
    """Only closed M1s supplied by the caller are observable. Never bridge a hole."""
    return next((START+i for i, active in enumerate(closed) if not active), None)


def disposition(*, interrupted=False, horizon=False, entered=False, settled=False, no_trade=False):
    """Classify an existing decision at a cut. Never infer a fill from the coverage mask."""
    c.check(not (entered and no_trade) and (not settled or entered), "Inconsistent state")
    if settled:
        return "Resolved"
    if no_trade:
        return "NoTrade"
    if interrupted or horizon:
        return "Censored" if entered else "NotEvaluable"
    return "Open" if entered else "Waiting"


def ranges(mask):
    start = None
    for i, valid in enumerate(mask):
        if not valid and start is None:
            start = i
        if valid and start is not None:
            yield START+start, START+i
            start = None
    if start is not None:
        yield START+start, START+len(mask)


def classify(day, cycle, closed):
    c.check(len(closed) == MIDNIGHT-START, "Truncated inventory")
    prefix = closed[:SIGNAL_ROWS]
    broken = list(ranges(prefix))
    gap = first_loss(prefix)
    stop = gap if gap is not None else END-1
    m5 = [all(prefix[i:i+5]) for i in range(0, SIGNAL_ROWS-4, 5)]
    c.check(len(m5) == 107, "Cutoff")
    if gap is None:
        reason = "CompletePrefix"
    elif not any(prefix):
        reason = "EmptyPrefix"
    elif gap < OPEN:
        reason = "FormationBroken"
    else:
        reason = "DecisionInterrupted"
    tail = next((START+i for i in range(SIGNAL_ROWS, len(closed)) if not closed[i]), None)
    # The one M1 opening at 10:59 is outside the fixed screen. It may still
    # be needed to observe the last deferred opening or for management.
    return dict(dayBogota=day, cycle=cycle, prefixStatus="Eligible" if gap is None else "NotEvaluable",
                reason=reason, positiveM1=sum(prefix), positiveM5=sum(m5),
                inactiveFormation=prefix[:WINDOW].count(0), inactiveDecision=prefix[WINDOW:].count(0),
                firstGapOpen=clock(gap), firstGapKnown=clock(gap+1 if gap is not None else None),
                intactThrough=clock(stop) if stop > START else "-",
                contiguousM5=(stop-START)//5, usableWindowM1=max(0, stop-OPEN),
                firstTailGap=clock(tail), gapCount=len(broken),
                prefixGaps=",".join(f"{clock(a)}-{clock(b)}" for a, b in broken) or "-",
                evidence="UnresolvedDataAvailability" if broken else "BilateralActivity",
                outcomeStatus="NotAssessed")


def screen(active):
    calendar = checked_table(CAL, CALENDAR)
    old = checked_table(PRIOR / "coverage.tsv", "9613f84a588ad1ec69ffc6535e5acd45d20ac107e64b7d780163042964dbe57b")
    c.check(len(calendar) == len(old) == 782, "Calendar")
    results = []
    for day, prior in zip(calendar, old, strict=True):
        d, cycle = day["dayBogota"], day["cycle"]
        c.check(d == prior["dayBogota"] and cycle == prior["cycle"], "Prior membership")
        start = (c.stamp(d+"T07:00Z") - c.FIRST)//c.MINUTE
        mask = active[start:start+MIDNIGHT-START]
        row = classify(d, cycle, mask)
        gaps = ",".join(f"{a+300}-{b+300}" for a, b in ranges(mask[:SIGNAL_ROWS])) or "-"
        c.check(gaps == prior["inactiveUTC"] and row["positiveM1"] == int(prior["volume539"])
                and row["positiveM5"] == int(prior["volume107"])
                and row["firstTailGap"] == clock(int(prior["firstGapUTCMinute"])-300),
                "Archive differs from qualification")
        results.append(row)
    return results


def summary(results):
    groups = []
    for name in ["All", "C2", "C3", "C4", "2020-03"]:
        rows = [r for r in results if name in ("All", r["cycle"], r["dayBogota"][:7])]
        minimum = (95*len(rows)+99)//100 if name != "2020-03" else None
        eligible = sum(r["prefixStatus"] == "Eligible" for r in rows)
        groups.append(dict(group=name, sessions=len(rows), eligible=eligible,
                           notEvaluable=len(rows)-eligible, minimum=minimum or "-",
                           coveragePct=f"{100*eligible/len(rows):.4f}",
                           passed="Descriptive" if minimum is None else eligible >= minimum,
                           empty=sum(r["reason"] == "EmptyPrefix" for r in rows),
                           formation=sum(r["reason"] == "FormationBroken" for r in rows),
                           interrupted=sum(r["reason"] == "DecisionInterrupted" for r in rows),
                           gaps=sum(r["gapCount"] for r in rows),
                           inactiveM1=sum(SIGNAL_ROWS-r["positiveM1"] for r in rows),
                           incompleteM5=sum(107-r["positiveM5"] for r in rows)))
    return groups



# No prices or directions are emitted. These are dependency checks for the three
# interrupted windows only, never a scanner over the evaluable population.
def structural_cut(minutes):
    """Return the earliest fourth-pivot dependency, evaluated at the right neighbor close."""
    pivots = []
    bars = []
    for end in range(5, min(len(minutes)+1, END-START), 5):
        group = minutes[end-5:end]
        bars.append((max(b[1] for b in group), min(b[2] for b in group)))
        if len(bars) < 3:
            continue
        left, center, right = bars[-3:]
        high = center[0] > max(left[0], right[0])
        low = center[1] < min(left[1], right[1])
        if high and low:
            pivots.clear()
        elif high or low:
            pivots.append((high, center[0 if high else 1], end-5))
            if len(pivots) < 4 or end < WINDOW:
                continue
            a, b, c0, d = pivots[-4:]
            if a[0] == c0[0] != b[0] == d[0]:
                sign = 1 if c0[0] else -1
                if sign*(c0[1]-a[1]) > 0 and sign*(d[1]-b[1]) > 0:
                    return end, (a, b, c0, d)
    return None


def dependencies(minutes, trace=None):
    """Stop before inspecting an entry price or any outcome. Input is cut at the first loss."""
    found = structural_cut(minutes)
    if found is None:
        return ("-", "StructurePending", "-")
    end, pivots = found
    third, fourth = pivots[-2:]
    if trace is not None:
        trace["extremeCloses"] = ",".join(clock(START+p[2]) for p in pivots)
    confirmed = clock(START+end)

    def touched(pivot, bar):
        return bar[1] >= pivot[1] if pivot[0] else bar[2] <= pivot[1]

    # The extreme bar itself is not a subsequent contact.
    for pivot in (third, fourth):
        if any(touched(pivot, b) for b in minutes[pivot[2]:end]):
            return (confirmed, "TerminalReferenceContact", confirmed)
    close = minutes[end-1][3]
    if not min(third[1], fourth[1]) < close < max(third[1], fourth[1]):
        return (confirmed, "TerminalGeometry", confirmed)

    sign = 1 if third[0] else -1
    extreme = None
    frozen = False
    for i in range(end, len(minutes)):
        bar = minutes[i]
        known = clock(START+i+1)
        if touched(third, bar) or touched(fourth, bar):
            return (confirmed, "TerminalReferenceContact", known)
        body = sign*(bar[3]-bar[0])
        if body < 0 and frozen:
            return (confirmed, "TerminalReclaimInterrupted", known)
        if body < 0 or (body == 0 and extreme is not None and not frozen):
            if trace is not None and extreme is None:
                trace["pullbackKnown"] = known
            value = sign*(bar[1] if sign == 1 else bar[2])
            extreme = value if extreme is None else max(extreme, value)
        if body > 0 and extreme is not None:
            if trace is not None and not frozen:
                trace["freezeKnown"] = known
            frozen = True
            if sign*bar[3] > extreme:
                # One complete waiting minute, then opening visible at that minute's close.
                if i+1 >= len(minutes):
                    return (confirmed, "DelayPending", known)
                if any(touched(p, minutes[i+1]) for p in (third, fourth)):
                    return (confirmed, "TerminalReferenceContact", clock(START+i+2))
                if i+2 >= len(minutes):
                    return (confirmed, "OpeningEvidencePending", clock(START+i+2))
                return (confirmed, "OpeningEvidenceAvailable", clock(START+i+3))
    return (confirmed, "ReclaimPending", "-")


def interrupted_cuts(rows):
    sealed = "f4db64cb449d62204fe1104d7bd1419e69e6c1a7f6a8317f3ee53f7fb37aa664"
    c.check(c.digest(table(rows)) == sealed, "Unexpected population or mask")
    raw = c.read(ARCHIVE.parent / "custody-index.json")
    c.check(c.digest(raw) == INDEX, "Source")
    inventory = json.loads(raw)["quarantine"]
    queries = c.schedule(SOURCE / "proposed-blocks.tsv")
    records = []
    for row in rows:
        if row["reason"] != "DecisionInterrupted":
            continue
        day = row["dayBogota"]
        first = c.stamp(day+"T07:00Z")
        stop = first + (WINDOW + row["usableWindowM1"])*c.MINUTE
        for side in c.SIDES:
            prefix = []
            for q in queries:
                if q.side != side or q.first >= stop or q.last < first:
                    continue
                name = f"{(q.seq+1)//2:02}.sealed/{side}.csv"
                data = c.read(ARCHIVE / name)
                c.check(c.digest(data) == inventory[name], "Changed input")
                begin = max(first-q.first, 0)//c.MINUTE
                limit = (stop-q.first)//c.MINUTE
                for line in data.splitlines()[begin:limit]:
                    t, o, h, l, close, volume = line.split(b",")
                    c.check(int(t) == first+len(prefix)*c.MINUTE and float(volume) > 0, "Broken prefix")
                    prefix.append(tuple(map(float, (o, h, l, close))))
            c.check(first+len(prefix)*c.MINUTE == stop, "Truncated cut")
            trace = dict(extremeCloses="-", pullbackKnown="-", freezeKnown="-")
            confirmation, state, known = dependencies(prefix, trace)
            for cut in range(WINDOW, len(prefix)+1):
                earlier = dependencies(prefix[:cut])
                if earlier[1].startswith("Terminal"):
                    c.check(earlier == (confirmation, state, known), "Revised terminal")
            records.append(dict(dayBogota=day, side=side, through=row["intactThrough"],
                                fourthKnown=confirmation, **trace, state=state, establishedAt=known))
    return records


def incidents(rows, cuts):
    """Keep the fixed cohort separate from decisions proved before an interruption."""
    details = []
    for row in rows:
        if row["prefixStatus"] == "Eligible":
            continue
        pair = [x for x in cuts if x["dayBogota"] == row["dayBogota"]]
        if row["reason"] == "DecisionInterrupted":
            c.check([x["side"] for x in pair] == list(c.SIDES), "Incomplete side audit")
        keys = {(x["state"], x["establishedAt"]) for x in pair}
        terminal = len(keys) == 1 and all(x["state"].startswith("Terminal") for x in pair)
        if terminal:
            c.check(pair[0]["establishedAt"] <= row["firstGapOpen"], "Late terminal")
        state = disposition(interrupted=True, no_trade=terminal)
        # No inference about positions. Never follow a post-gap branch.
        evidence = (pair[0]["state"] if len(keys) == 1 else "SideMismatch") if pair else "FormationUnavailable"
        fields = ("dayBogota", "cycle", "prefixStatus", "reason", "firstGapOpen", "firstGapKnown")
        detail = {k: row[k] for k in fields}
        details.append(dict(**detail, preGapEvidence=evidence, decisionAtGap=state,
                            terminalKnown=pair[0]["establishedAt"] if terminal else "-"))
    return details


def freeze(name, data):
    path = OUTPUT / name
    if not path.exists():
        c.write(path, data)
    c.check(c.read(path).replace(b"\r\n", b"\n") == data, "Conflicting frozen report")
    print(name, c.digest(data))


if __name__ == "__main__":
    rows = screen(private_activity())
    OUTPUT.mkdir(exist_ok=True)
    freeze("sessions.tsv", table(rows))
    freeze("incidents.tsv", table([r for r in rows if r["prefixStatus"] == "NotEvaluable"]))
    freeze("summary.tsv", table(summary(rows)))
    cuts = interrupted_cuts(rows)
    freeze("cuts.tsv", table(cuts))
    freeze("decisions.tsv", table(incidents(rows, cuts)))
