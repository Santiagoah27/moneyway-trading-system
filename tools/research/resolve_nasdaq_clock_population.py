"""Qualify clock-equivalent exposed dates from pinned metadata, without price access."""
import argparse
from bisect import bisect_right
from datetime import date, datetime, timedelta
import json
import sys

if __package__:
    from . import audit_nasdaq_provider_clock as clock, check_nasdaq_clock_archive as archive
else:
    import audit_nasdaq_provider_clock as clock
    import check_nasdaq_clock_archive as archive

source = clock.source
require = clock.require
DIR = source.DOC / "nasdaq-historical-clock-resolution-v1"
PROTOCOL = "3c7ade5c61b2bb563e12b85383787f17929a730b2623c569199cc0799d9d6bfc"
EXPECTED = "ExpectedProviderClosure"
MISSING = "MissingRequiredMarketData"
TRUNCATED = "AcquisitionBoundaryTruncation"
UNKNOWN = "TemporalMappingUnresolved"


def project_minute(raw, model):
    return int(clock.interpret(raw * 60, model).timestamp()) // 60


def classify(inside, aligned, pause, m1, m5, h1, h4, next_hour):
    """Assign a conditional explanation to the hour, never an exemption."""
    if not inside:
        return TRUNCATED
    if not aligned:
        return UNKNOWN
    if not pause:
        return MISSING if not (m1 and m5 and h1) else "Present"
    if m1 or m5 or h1 or not h4 or not next_hour:
        return UNKNOWN
    return EXPECTED


def midnight(grid, day):
    base = source.minute(day)
    lo, hi, frames = grid
    inside = lo <= base and base + 240 <= hi
    first = project_minute(base, "US")
    last = project_minute(base + 59, "US")
    local = datetime.fromtimestamp(first * 60, clock.UTC).astimezone(clock.BOGOTA)
    # Chicago changes an hour after New York. Check local dates including Monday reopen.
    chi = datetime.fromtimestamp(first * 60, clock.UTC)
    chi -= timedelta(hours=8 - clock.offset_at(chi - timedelta(hours=1), "US"))
    previous = date.fromisoformat(day) - timedelta(days=1)
    aligned = (local.date(), local.hour, local.minute, last - first) == (previous, 17, 0, 59)
    pause = (chi.date(), chi.hour, chi.minute) == (previous, 16, 0)

    def n(k, begin, end):
        return clock.count(grid, k, base + begin, base + end)

    m1, m5, h1 = (n(k, 0, 60) for k in ("M1", "M5", "H1"))
    h4, next_hour = n("H4", 0, 240), n("H1", 60, 120)
    status = classify(inside, aligned, pause, m1, m5, h1, h4, next_hour)
    index = frames["M1"].find(1, max(0, base + 60 - lo), max(0, base + 540 - lo))
    first_after = index + lo - base if index != -1 else None
    return dict(day=day, native00=status, authority="ConditionalOnly",
                chicagoStart=chi.strftime("%Y-%m-%dT%H:%M"), weekendReopen=int(previous.weekday() == 6),
                withinScope=int(inside), midnightM1=m1, midnightM5=m5, midnightH1=h1, midnightH4=h4,
                nextH1=next_hour, firstM1AfterPause=clock.format_minute(first_after) if first_after else "-",
                delayed=int(first_after is None or first_after > 61),
                remainingAsiaH1=n("H1", 60, 540), remainingAsiaM5=n("M5", 60, 540),
                remainingAsiaM1=n("M1", 60, 540), londonH1=n("H1", 540, 900),
                londonM5=n("M5", 540, 900), londonM1=n("M1", 540, 900))


def h4_index(grid, model):
    lo, _, frames = grid
    raw = [lo + i for i in range((-lo) % 240, len(frames["H4"]), 240) if frames["H4"][i]]
    close = [project_minute(t, model) + 240 for t in raw]
    require(all(b - a >= 240 for a, b in zip(close, close[1:])), "H4 overlap")
    return close, raw


def effective(index, prep, end):
    """Mirror the 10-slot window and the consecutive suffix in NasdaqH4PersistentPrefix."""
    close, raw = index
    stop = bisect_right(close, prep)
    # No later H4 can enter a +3 decision prefix before either exclusive cutoff.
    require(stop == bisect_right(close, end - 1), "New H4 inside decision window")
    start = bisect_right(close, prep - 2400, hi=stop)
    if stop - start == 10 and close[start:stop] == list(range(prep - 2160, prep + 1, 240)):
        while start > 0 and close[start - 1] + 240 == close[start]:
            start -= 1
    return list(zip(raw[start:stop], close[start:stop])), start, stop


def equivalent(row, suffix, indices):
    if row["A_" + suffix] != "Covered" or row["US_" + suffix] != "Covered":
        return "OutsideIntersection", "-", "-"
    if row["USOffset"] != "3":
        return "DifferentCoordinates", "-", "-"
    dt = date.fromisoformat(row["day"])
    prep = int(clock.preparation(dt).timestamp()) // 60
    end = prep + (180 if suffix == "1100" else 210)
    horizon = prep + int(row["A_" + suffix + "_Until"])
    # The two models project the same native sequence from Asia to the last usable M1.
    # Compare the boundaries and rule out any intervening transition, including after cutoff.
    for t in (prep - 900, prep - 360, prep, end - 1, horizon):
        if project_minute(t + 180, "US") != t:
            return "DifferentHours", "-", "-"
    if any(prep - 900 <= change.timestamp() / 60 <= horizon for change in clock.bounds(dt.year, "US")):
        return "ClockChange", "-", "-"
    a, start, stop = effective(indices["A"], prep, end)
    b, other, limit = effective(indices["US"], prep, end)
    if a != b or start != other or stop != limit:
        return "DifferentH4", "-", "-"
    remote = indices["A"][0][:start] != indices["US"][0][:other]
    return "Equivalent", len(a), int(remote)


def populations():
    source.read_pin(DIR / "protocol.md", PROTOCOL, True)
    _, rows = archive.sealed_inventory()
    plan = json.loads(source.read_pin(source.DOC / "nasdaq-controlled-retrospective-cohorts-v1.json",
                                      source.PROPOSAL, True))
    previous = json.loads(source.read_pin(source.STAGING / "execution-manifest.json", source.HISTORY))
    channels = {}
    plans = [next(c for c in plan["cohorts"] if c["id"] == key) for key in clock.IDS]
    log = clock.access_log(plans[0])
    for cohort in plans:
        key = cohort["id"]
        group, = (c for c in previous["cohorts"] if c["id"] == key)
        grid = clock.metadata(group, cohort, log)
        channels[key] = grid, {k: h4_index(grid, k) for k in ("A", "US")}
    require(not log, "Acquisition log")
    dates, hours = [], []
    for row in rows:
        day = row["day"]
        prefix = row["cohort"] == "PrefixOnly"
        if not prefix:
            grid, indices = channels[row["cohort"]]
        hour = None
        if not prefix and row["USOffset"] == "2":
            hour = midnight(grid, day)
            hours.append(hour)
        for cut, suffix in clock.CUTS.items():
            original, seasonal = row["A_" + suffix], row["US_" + suffix]
            p0, p2 = original == "Covered", seasonal == "Covered"
            status, seen, remote = equivalent(row, suffix, {} if prefix else indices)
            p1 = status == "Equivalent"
            p3_candidate = p0 and not p2 and hour is not None and hour["native00"] == EXPECTED
            if p3_candidate:
                require(hour["midnightH1"] == 0 and row["B_AsiaH1"] == "8", "Unexpected midnight")
            # Prospective data adequacy remains a separate question from why the hour was empty.
            remaining = "-"
            if hour:
                remaining = ("H4Scope" if seasonal == "H4Scope" else
                             MISSING if (hour["remainingAsiaH1"], hour["londonH1"],
                                         int(row["B_" + suffix + "_M5"]), int(row["B_" + suffix + "_M1"]))
                             != (8, 6, (360 + cut - 1) // 5, 360 + cut - 1) else "OtherSlotsPresent")
            dates.append(dict(day=day, cohort=row["cohort"], windowEnd=suffix, usOffset=row["USOffset"],
                              P0=int(p0), P1=int(p1), P2=int(p2), P3Candidate=int(p3_candidate), P3=0, P4=0,
                              original=original, seasonal=seasonal, matching=status, effectiveH4=seen,
                              priorH4Differs=remote, transition40h=row["USWarmupChange"],
                              midnight=hour["native00"] if hour else "-", otherRequirements=remaining,
                              outcomeAccess="ArchiveIdentity" if p1 else "ControlOnly" if p0 else "ND"))
    require(len(dates) == 2086 and sum(r["P0"] for r in dates) == 1799, "Calendar")
    require(all(not r["P1"] or (r["P0"] and r["P2"]) for r in dates), "Intersection")
    return {"membership.tsv": dates, "midnight.tsv": hours}


def verify(files):
    for name, rows in files.items():
        raw = clock.serialize(rows)
        source.read_pin(DIR / name, source.sha(raw), True)
        print(name, len(rows), source.sha(raw))


def output(files):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--emit", choices=files)
    args = parser.parse_args()
    if args.emit:
        sys.stdout.buffer.write(clock.serialize(files[args.emit]))
    else:
        verify(files)


if __name__ == "__main__":
    output(populations())
