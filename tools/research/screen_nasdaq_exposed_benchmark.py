"""Rebuild the exposed benchmark scope from pinned acquisition metadata only."""

from collections import Counter
from datetime import date, datetime, timedelta
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOC = ROOT / "docs/research"
NAME = "nasdaq-integrated-v5-exposed-benchmark-v1"
STAGING = Path("C:/MoneyWay/session/nasdaq-controlled-retrospective-stage1-r3-b4f3ef35ad7d/sealed")
HISTORY = "99099ddc7e387a2c204fd350bd99a2adfdd1ecdaa9700f982798beff79cac217"
PROPOSAL = "22ad83d8e263caa409eadca23046edefd0903d92042c2c7cc89d1a1637863bdc"
PROTOCOL = "245775a4a39dfcfdabcac47fcfba943180528fbae4c9ede827cbd71b481012c2"
WIDTH = {"H4": 240, "H1": 60, "M5": 5, "M1": 1}
EPOCH = datetime(1970, 1, 1)


def require(ok, detail):
    if not ok:
        raise ValueError(detail)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def read_pin(path, expected, git=False):
    require(path.resolve(strict=True) == path and path.is_file(), "Unexpected metadata path")
    data = path.read_bytes()
    if git:
        data = data.replace(b"\r\n", b"\n")
    require(sha(data) == expected, path.name)
    return data


def minute(text):
    # A Z or +00 suffix in the legacy manifest represents an unshifted coordinate.
    instant = datetime.fromisoformat(text).replace(tzinfo=None)
    value, remainder = divmod(instant - EPOCH, timedelta(minutes=1))
    require(not remainder, "Off-grid metadata")
    return value


def load_grid(group, previous):
    lower, upper = minute(group["shards"][0]["rawStart"]), minute(group["shards"][-1]["rawEnd"])
    grid = {k: bytearray(upper - lower) for k in WIDTH}
    for expected, actual in zip(previous["shards"], group["shards"], strict=True):
        lo, hi = minute(actual["rawStart"]), minute(actual["rawEnd"])
        require((lo, hi) == (minute(expected["rawStart"]), minute(expected["rawEndExclusive"])), "Bounds")
        metadata = json.loads(read_pin(STAGING / (expected["id"] + "-acquisition.json"),
                                       expected["acquisitionManifestSha256"]))
        for k, step in WIDTH.items():
            frame = metadata["frames"][k]
            pin, = (p for p in actual["frames"] if p["timeframe"] == k)
            require(pin["original"]["sha256"] == frame["originalSha256"] == expected["frameOriginalSha256"][k]
                    and pin["metadata"]["sha256"] == expected["acquisitionManifestSha256"], "Provenance")
            require(frame["outOfOrder"] == frame.get("duplicates", frame.get("duplicateOpens"))
                    == frame.get("outOfRange", frame.get("outOfBounds")) == 0, "Irregular source")
            start, last = minute(frame["firstNative"]), minute(frame["lastNative"])
            require(start % step == last % step == 0, "Frame alignment")
            gaps = frame.get("internalUnclassifiedGaps", frame.get("unclassifiedGaps"))
            count = (last - start) // step + 1
            visible = bytearray([1]) * count
            for aa, bb, n in gaps:
                a, b = minute(aa), minute(bb)
                require(start <= a < b <= last and b - a == n * step and a % step == 0, "Gap metadata")
                visible[(a-start)//step:(b-start)//step] = bytes(n)
            require(sum(visible) == frame["returned"], "Missing or inconsistent gap records")
            for i, present in enumerate(visible):
                t = start + i * step
                if present and lo <= t and t + step <= hi:
                    require(not grid[k][t-lower], "Duplicate open")
                    grid[k][t-lower] = 1
    return lower, upper, grid


def screen(days, source, offset, cutoff):
    lower, upper, grid = source
    reasons = Counter()
    records = []
    exact = contiguous = limited = 0
    for day in days:
        prep = minute(day) + 60 * (13 + offset)
        start, end = prep - 360, prep + cutoff
        def full(k, a, b):
            step = WIDTH[k]
            return lower <= a <= b <= upper and all(grid[k][t-lower] for t in range(a, b-step+1, step))
        h4 = prep - prep % 240
        exact += int(h4 == prep and full("H4", h4-240, h4))
        contiguous += int(full("H4", h4-2400, h4))
        reason = ("H4Scope" if prep-2400 < lower else
                  "MissingH1" if not full("H1", prep-900, prep) else
                  "MissingM5" if not full("M5", start, end-1) else
                  "MissingM1" if not full("M1", start, end-1) else "Covered")
        reasons[reason] += 1
        horizon = 0
        if reason == "Covered":
            limit = min(prep + 960, upper)
            gap = grid["M1"].find(b"\x00", start-lower, limit-lower)
            horizon = (limit if gap == -1 else lower + gap) - prep
            limited += int(horizon < 960)
        records.append(f"{day}|{reason}|{horizon}\n")
    return dict(offset=offset, cutoffMinutes=cutoff, counts=dict(sorted(reasons.items())),
                h4ExactClose=exact, h4Continuous40h=contiguous, coveredBeforeMidnightLimit=limited,
                calendarSha256=sha("".join(records).encode("ascii")))


def build():
    plan = json.loads(read_pin(DOC / "nasdaq-controlled-retrospective-cohorts-v1.json", PROPOSAL, True))
    read_pin(DOC / (NAME + "-protocol.md"), PROTOCOL, True)
    old = json.loads(read_pin(STAGING / "execution-manifest.json", HISTORY))
    require(old["exposure"] == "ControlledRetrospectiveResearch", "Source class")
    groups = []
    registered = set()
    for cohort_id in ("2022", "2023", "2024", "jan-sep-2025", "oct-dec-2025"):
        group, = (c for c in old["cohorts"] if c["id"] == cohort_id)
        prior, = (c for c in plan["cohorts"] if c["id"] == cohort_id)
        days = group["sessions"]
        require(len(days) == prior["nominalSessions"] and not registered.intersection(days), "Calendar")
        registered.update(days)
        grid = load_grid(group, prior)
        groups.append(dict(id=cohort_id, dates=len(days), first=days[0], last=days[-1],
                           screens=[screen(days, grid, o, cut) for o in (0, 2, 3) for cut in (180, 210)]))
    def weekdays(first, end):
        return [d.isoformat() for i in range((end-first).days)
                if (d := first + timedelta(days=i)).weekday() < 5]
    future = weekdays(date(2017, 1, 1), date(2021, 1, 1))
    return dict(classification="ExposedHistoricalRetrospectiveBenchmark", protocolSha256=PROTOCOL,
                priorManifestSha256=HISTORY, priorProposalSha256=PROPOSAL,
                freezeSha256="6cc2744dad2a32a007ed7b37d15d2ba893b939dd9c47e6eab0da71dac6faad77",
                independentProtocolSha256="50ae82962e65d557ffdd35abb8ea7a2cf85d8fed626d06a6973fa5e08856c85d",
                exclusionSha256="c23176b4a62bc82d98c596cb05025e78fa2186bafb36fb2c0b3db9c893286210",
                developmentControlSha256="bbf4c9aec3bc5bb8751929f926cc6b807302b3ac659abc80fc4a321a388f9a98",
                cohorts=groups, prefixOnly=sorted(set(weekdays(date(2022, 1, 1), date(2026, 1, 1))) - registered),
                futureProposal=dict(nominal=len(future), first=future[0], last=future[-1],
                                    calendarSha256=sha(("\n".join(future)+"\n").encode("ascii")),
                                    qualified=False, authorized=False),
                executionPasses=2, nominalOffset=3, independent=False, brokerExecution=False)


if __name__ == "__main__":
    print(json.dumps(build(), indent=2))
