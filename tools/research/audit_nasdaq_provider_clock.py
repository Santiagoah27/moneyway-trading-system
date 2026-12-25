"""Metadata-only sensitivity audit for the five exposed US100 cohorts. No price reader."""
import argparse
import csv
import io
import json
import sys
from collections import Counter
from datetime import date, datetime, timedelta, timezone
from pathlib import Path

if __package__:
    from . import screen_nasdaq_exposed_benchmark as source
else:
    import screen_nasdaq_exposed_benchmark as source

DIR = source.DOC / "nasdaq-historical-provider-clock-v1"
PROTOCOL = "e831a460f67ca8c426176795f9d9703844c9bf522f65c64171ae5ea622c24964"
SCOPE = "1ff3014981942cb43ab5e81b3debef1e7a78550856a1b15b21e0653584e5ec03"
SCREEN = "c6b95bffb4e77a5a5c333422324eb8b9a392c47dc6a87e8481bbd84f4f56ce0f"
LOG = "f11f238eb8f5ed0716c8fc22c53ede2e5e1a396f4a1a5b504f59ebf8b11fe5c6"
IDS = ("2022", "2023", "2024", "jan-sep-2025", "oct-dec-2025")
FIXED = {"A": 3, "B": 2, "D": 0}
CUTS = {180: "1100", 210: "1130"}
REQUESTS = (
    "a43593ecf182d5c8d1ceeba734bde0f2676947c52f1df431096ed0005704a6f3",
    "5d9618cedcb6a1822c3f99644e0a633cad22c0b525a1bbbf0d1b5d2af0e7891c",
)
UTC = timezone.utc
BOGOTA = timezone(timedelta(hours=-5))
require = source.require


def bounds(year, reference):
    def sunday(month, day, hour, step):
        first = datetime(year, month, day, hour, tzinfo=UTC)
        return first + timedelta(days=step * ((6 - first.weekday()) * step % 7))

    if reference == "US":
        return sunday(3, 8, 7, 1), sunday(11, 1, 6, 1)
    require(reference == "EU", "Unknown civil calendar")
    return sunday(3, 31, 1, -1), sunday(10, 31, 1, -1)


def offset_at(utc, scenario):
    require(utc.tzinfo == UTC, "UTC instant required")
    if scenario in FIXED:
        return FIXED[scenario]
    start, end = bounds(utc.year, scenario)
    return 3 if start <= utc < end else 2


def interpret(raw_seconds, scenario):
    """One projection only. Reject gaps and folds instead of resolving by order."""
    require(type(raw_seconds) is int, "Expected original integer, never a mapped instant")
    label = datetime.fromtimestamp(raw_seconds, UTC)
    candidates = [label - timedelta(hours=h) for h in (0, 2, 3)]
    valid = [u for u in candidates if u + timedelta(hours=offset_at(u, scenario)) == label]
    require(len(valid) == 1, "Ambiguous or nonexistent server label")
    return valid[0]


def preparation(day):
    return datetime(day.year, day.month, day.day, 8, tzinfo=BOGOTA).astimezone(UTC)


def count(grid, frame, start, through):
    """Include complete bars only, without modifying native slot identities."""
    lo, hi, values = grid
    width = source.WIDTH[frame]
    require(start % width == 0 and start <= through, "Grid")
    end = start + (through - start) // width * width
    a, b = max(start, lo), min(end, hi)
    return values[frame].count(1, a - lo, b - lo) if b > a else 0


def visible_h4(grid, prep):
    boundary = prep - prep % 240
    lo, _, values = grid
    previous = values["H4"].rfind(1, 0, max(0, boundary - 240 - lo + 1))
    age = None if previous == -1 else prep - (lo + previous + 240)
    return age, count(grid, "H4", boundary - 2400, boundary)


def coverage(grid, prep, cutoff):
    """R2 metadata order. A later gap only bounds following management."""
    lo, hi, values = grid
    start, end = prep - 360, prep + cutoff
    asia = count(grid, "H1", prep - 900, start)
    london = count(grid, "H1", start, prep)
    five = count(grid, "M5", start, end - 1)
    one = count(grid, "M1", start, end - 1)
    code = ("H4Scope" if prep - 2400 < lo else
            "MissingH1" if (asia, london) != (9, 6) else
            "MissingM5" if five != (end - start - 1) // 5 else
            "MissingM1" if one != end - start - 1 else "Covered")
    horizon = 0
    if code == "Covered":
        limit = min(hi, prep + 960)
        index = values["M1"].find(0, start - lo, limit - lo)
        horizon = (limit if index < 0 else lo + index) - prep
    return asia, london, five, one, code, horizon


def access_log(plan):
    path = Path(plan["shards"][0]["sourceDirectory"]).parent / "access-log.ndjson"
    events = [json.loads(line) for line in source.read_pin(path, LOG).splitlines()]
    require(Counter(e["kind"] for e in events) ==
            {"Acquisition": 60, "ConfirmationProbe": 45, "RetentionProbe": 15}, "Access log")
    return {(e["batch"], e["frame"]): e for e in events if e["kind"] == "Acquisition"}


def metadata(group, plan, events):
    require(group["id"] == plan["id"] in IDS and len(group["sessions"]) == plan["nominalSessions"], "Scope")
    previous = None
    for shard in plan["shards"]:
        if previous is not None:
            require(previous == shard["rawStart"], "Nonadjacent shards")
        previous = shard["rawEndExclusive"]
        require(shard["id"].replace("-", "").isalnum(), "Shard name")
        path = source.STAGING / (shard["id"] + "-acquisition.json")
        info = json.loads(source.read_pin(path, shard["acquisitionManifestSha256"]))
        identity = info.get("identity", info.get("source"))
        require((identity["company"], identity["server"], identity["symbol"], identity["demo"],
                 identity.get("build", identity.get("terminalBuild")), info["adapterVersion"]) ==
                ("OANDA Global Markets Limited", "OANDA_Global-Demo-1", "US100", True, 6246, "5.0.6231"), "Origin")
        request = info.get("requestSha256", info.get("planSha256"))
        require(request == REQUESTS[int(group["id"] == IDS[-1])], "Request")
        for key, frame in info["frames"].items():
            if group["id"] != IDS[-1]:
                event = events.pop((shard["id"], key))
                require(all(frame[k] == v for k, v in event.items()), "Access mismatch")
            require(frame["originalFile"] == key + ".npy" and frame["adapterErrorCode"] == 1, "Acquisition")
        original = Path(shard["sourceDirectory"])
        source.read_pin(original.parent / "frozen-acquisition-request.json", request)
        source.read_pin(original / "acquisition-manifest.json", shard["acquisitionManifestSha256"])
    return source.load_grid(group, plan)


def format_minute(t):
    return f"{t // 60:02d}:{t % 60:02d}"


def native_day(day, grid):
    """First/last openings and sparse-frame support, never inferred market hours."""
    base = source.minute(day.isoformat())
    lo, hi, values = grid
    first, end = max(0, lo - base), min(1440, hi - base)
    require(first < end, "Native date outside inventory")
    row = dict(nativeDate=day, weekend=int(day.weekday() >= 5), startMinute=first, endExclusive=end)
    for ref in ("US", "EU"):
        start, finish = bounds(day.year, ref)
        row[ref + "Transition"] = "forward" if day == start.date() else "back" if day == finish.date() else "-"
    for key, width in source.WIDTH.items():
        frame = values[key][base + first - lo:base + end - lo]
        n = frame.count(1)
        row[key + "First"] = format_minute(first + frame.find(1)) if n else "-"
        row[key + "Last"] = format_minute(first + frame.rfind(1)) if n else "-"
        row[key + "Count"] = n
        row[key + "InternalMissing"] = (frame.rfind(1) - frame.find(1)) // width + 1 - n if n else 0
        if key != "M1":
            # Ignore truncated interval edges. One minute suffices to test presence, not OHLC.
            mismatches = 0
            for t in range(first + (-first % width), end - width + 1, width):
                i = base + t - lo
                mismatches += bool(values[key][i]) != (1 in values["M1"][i:i + width])
            row[key + "PresenceMismatch"] = mismatches
    row["M1At00Hour"] = count(grid, "M1", base, base + 60) if first == 0 else "-"
    row["H1At00"] = count(grid, "H1", base, base + 60) if first == 0 else "-"
    return row


def scenario_day(day, grid, cohort, calendars):
    day_text = day.isoformat()
    prep = preparation(day)
    row = dict(day=day_text, cohort=cohort, authentication="Unverified")
    by_offset = {}
    for code, offset in FIXED.items():
        native = int(prep.timestamp()) // 60 + offset * 60
        require(interpret(native * 60, code) == prep, "Offset round trip")
        age, prefix = visible_h4(grid, native)
        row[code + "_H4Age"] = age if age is not None else "-"
        row[code + "_H4Of10"] = prefix
        for cut, suffix in CUTS.items():
            a, l, m5, m1, reason, horizon = coverage(grid, native, cut)
            calendars[offset, cut].append(f"{day_text}|{reason}|{horizon}\n")
            tag = code + "_" + suffix
            row[code + "_AsiaH1"], row[code + "_LondonH1"] = a, l
            row[tag + "_M5"], row[tag + "_M1"] = m5, m1
            row[tag] = by_offset[offset, cut] = reason
            row[tag + "_Until"] = horizon if reason == "Covered" else "-"
    for ref in ("US", "EU"):
        offset = offset_at(prep, ref)
        # H1/M5/M1 start and daylight transitions must not overlap. H4 has its own history.
        start = prep - timedelta(hours=15)
        finish = prep + timedelta(hours=16)
        require(not any(start <= t < finish for t in bounds(day.year, ref)), "Clock change inside session")
        row[ref + "Offset"] = offset
        row[ref + "WarmupChange"] = int(offset_at(prep - timedelta(hours=40), ref) != offset)
        for cut, suffix in CUTS.items():
            row[ref + "_" + suffix] = by_offset[offset, cut]
    return row


def inventory():
    source.read_pin(DIR / "protocol.md", PROTOCOL, True)
    source.read_pin(Path(source.__file__).resolve(), SCREEN, True)
    plan = json.loads(source.read_pin(source.DOC / "nasdaq-controlled-retrospective-cohorts-v1.json",
                                      source.PROPOSAL, True))
    previous = json.loads(source.read_pin(source.STAGING / "execution-manifest.json", source.HISTORY))
    scope = json.loads(source.read_pin(source.DOC / (source.NAME + "-scope.json"), SCOPE, True))
    events = access_log(next(c for c in plan["cohorts"] if c["id"] == IDS[0]))
    native, sessions = [], []
    for expected, name in zip(scope["cohorts"], IDS, strict=True):
        require(expected["id"] == name, "Exposure order")
        group, = (c for c in previous["cohorts"] if c["id"] == name)
        prior, = (c for c in plan["cohorts"] if c["id"] == name)
        grid = metadata(group, prior, events)
        lo, hi, _ = grid
        # The Sep 24 split has two disjoint native fragments. Never merge them for warm-up.
        for index in range(lo // 1440, (hi - 1) // 1440 + 1):
            day = (source.EPOCH + timedelta(days=index)).date()
            native.append(dict(cohort=name, **native_day(day, grid)))
        calendars = {(o, c): [] for o in FIXED.values() for c in CUTS}
        cohort_rows = [scenario_day(date.fromisoformat(label), grid, name, calendars)
                       for label in group["sessions"]]
        sessions.extend(cohort_rows)
        for check in expected["screens"]:
            rows = calendars[check["offset"], check["cutoffMinutes"]]
            require(source.sha("".join(rows).encode("ascii")) == check["calendarSha256"], name)
            code, = (k for k, v in FIXED.items() if v == check["offset"])
            require(sum(r[code + "_H4Age"] == 0 for r in cohort_rows) == check["h4ExactClose"]
                    and sum(r[code + "_H4Of10"] == 10 for r in cohort_rows) == check["h4Continuous40h"], "H4")
    require(not events, "Unused acquisitions")
    for day in scope["prefixOnly"]:
        row = dict.fromkeys(sessions[0], "-")
        row.update(day=day, cohort="PrefixOnly", authentication="Unverified")
        for ref in ("US", "EU"):
            row[ref + "Offset"] = offset_at(preparation(date.fromisoformat(day)), ref)
        for scenario in (*FIXED, "US", "EU"):
            for suffix in CUTS.values():
                row[scenario + "_" + suffix] = "PrefixOnly"
        sessions.append(row)
    sessions.sort(key=lambda row: row["day"])
    dates = sorted({r["nativeDate"] for r in native})
    require(len(dates) == 1461 and dates[0] == date(2022, 1, 1) and dates[-1] == date(2025, 12, 31), "Dates")
    require([r["day"] for r in sessions] == [d.isoformat() for d in dates if d.weekday() < 5], "Weekdays")
    return {"native.tsv": native, "sessions.tsv": sessions}


def serialize(rows):
    output = io.StringIO()
    writer = csv.DictWriter(output, list(rows[0]), delimiter="\t", lineterminator="\n")
    writer.writeheader()
    writer.writerows(rows)
    return output.getvalue().encode("ascii")


def verify(files):
    for name, rows in files.items():
        digest = source.sha(serialize(rows))
        source.read_pin(DIR / name, digest, True)
        print(name, len(rows), digest)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--emit", choices=("native.tsv", "sessions.tsv"))
    args = parser.parse_args()
    files = inventory()
    if args.emit:
        sys.stdout.buffer.write(serialize(files[args.emit]))
    else:
        verify(files)
        for suffix in CUTS.values():
            for code in (*FIXED, "US", "EU"):
                print(suffix, code, Counter(row[code + "_" + suffix] for row in files["sessions.tsv"]))
