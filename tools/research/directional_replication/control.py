"""Blind calendar, coverage, overlap reconciliation and release gate."""
import base64
import hashlib
import json
from datetime import date, datetime, timedelta, timezone
from pathlib import Path
from custody import FIRST, END, PLAN, MINUTE, SIDES, read, digest, check, directory, report

STATION = Path("C:/MoneyWay/session/nq-opening-direction-replica-v1-fdd9df94")
try:
    from release_pin import RELEASE_SHA256
except ModuleNotFoundError:
    RELEASE_SHA256 = None

MINIMUM = (249, 247, 247, 248, 249, 248, 248)
HALT = "2013-08-22"


def release(home):
    directory(STATION)
    check(Path(__file__).resolve().parent == STATION and RELEASE_SHA256, "No station release")
    data = read(STATION / "release.json")
    check(digest(data) == RELEASE_SHA256, "Release drift")
    r = json.loads(data)
    manifest = read(STATION / "manifest.json")
    check(r["manifest"] == digest(manifest) and r["plan"] == PLAN and r["localDemoOnly"] is True
          and r["functionalCustody"] is True and r["humanCustodian"] is False
          and r["limitsVerified"] is True and r["calls"] == 286, "Scope")
    m = json.loads(manifest)
    check(m["calls"] == 286 and m["rows"] == 7364940 and r["approval"] == m["approval"]
          and m["station"]["proposed-blocks.tsv"] == PLAN, "Invalid freeze")
    for name, h in m["station"].items():
        check(digest(read(STATION / name)) == h, "File drift: " + name)
    for name, h in m["librarySha256"].items():
        check(digest(read(home / "libs/demo/4.9.16" / name)) == h, "Library drift")
    check(digest(read(STATION / "NQDirectionV1.jfx")) == r["jfx"], "JFX drift")


def calendar():
    spec = json.loads(read(STATION / "plan.json"))["calendar"]
    d = date.fromisoformat(spec["openingOnlyContext"])
    while d <= date(2018, 11, 30):
        if d.weekday() < 5:
            day = str(d)
            cycle = d.year - 2011 - (d.month < 12)
            # US DST in this period. Cash dates are never transition Sundays.
            march, nov = date(d.year, 3, 8), date(d.year, 11, 1)
            summer = march + timedelta(days=6-march.weekday()) <= d < nov + timedelta(days=6-nov.weekday())
            start = datetime(d.year, d.month, d.day, 13 if summer else 14, 30, tzinfo=timezone.utc)
            first = (int(start.timestamp())*1000-FIRST)//MINUTE
            n = 0 if day in spec["closedET"] else 210 if day in spec["earlyET"] else 390
            yield day, cycle, first, n
        d += timedelta(days=1)


def expanded():
    return ("dateET\tcycle\tstartUtcMs\tcashMinutes\n" + "".join(
        f"{d}\t{i}\t{FIRST+t*MINUTE}\t{n}\n" for d, i, t, n in calendar())).encode()


def coverage(days, mask, through):
    valid, possible, elapsed = [0]*7, [0]*7, [0]*7
    previous = False
    for day, i, t, n in days:
        if not n:
            continue
        # An incomplete block boundary never implies a missing quote.
        opening = all(mask[t:min(through, t+30)])
        if i >= 0:
            paired = previous and opening and (through < t+n or mask[t+n-1])
            possible[i] += int(paired)
            if through >= t+n:
                elapsed[i] += 1
                valid[i] += int(paired)
        previous = opening
    return dict(valid=valid, elapsed=elapsed, upper=possible,
                feasible=all(x >= y for x, y in zip(possible, MINIMUM, strict=True))
                and sum(possible) >= 1736)


class Reference:
    """Reconcile only the fourteen earlier comparable NO_FILTER receipts."""
    def __init__(self):
        self.days = list(calendar())
        check(read(STATION / "calendar.tsv") == expanded(), "Calendar drift")
        self.ranges = {k: [] for k in SIDES}
        for start, side, count, h, bits in sorted(json.loads(read(STATION / "technical.json"))):
            a, b, c, crossed = (int.from_bytes(base64.b64decode(x, validate=True), "little") for x in bits)
            check(a == (1 << count)-1 and not crossed and FIRST <= start < END, "Prior grid")
            expected = bytes(1 | ((b >> i & 1) << 1) | ((c >> i & 1) << 2) for i in range(count))
            self.ranges[side].append((start, start+count*MINUTE, h, expected))
        self.reset()

    def reset(self):
        self.cursor = dict.fromkeys(SIDES, FIRST)
        self.index = dict.fromkeys(SIDES, 0)
        self.hashes = {s: hashlib.sha256() for s in SIDES}
        self.active = bytearray((END-FIRST)//MINUTE)

    def accept(self, side, t, line, mask):
        check(t == self.cursor[side], "Order")
        self.cursor[side] += MINUTE
        i = (t-FIRST)//MINUTE
        if side == "BID":
            self.active[i] = int(mask in (1, 5))
        else:
            self.active[i] &= int(mask in (1, 5))
        j = self.index[side]
        if j < len(self.ranges[side]):
            start, stop, h, expected = self.ranges[side][j]
            if t >= start:
                check(t < stop and mask == expected[(t-start)//MINUTE], "Prior mask drift")
                self.hashes[side].update(line)
                if t+MINUTE == stop:
                    check(self.hashes[side].hexdigest() == h, "Prior digest drift")
                    self.index[side] += 1
                    self.hashes[side] = hashlib.sha256()
        return 0

    def admit(self):
        through = (max(self.cursor.values())-FIRST)//MINUTE
        result = coverage(self.days, self.active, through)
        if not result["feasible"]:
            report(STATION / "blocked.json", dict(through=through, **result))
            raise RuntimeError("Nominal coverage impossible")

    def complete(self):
        check(set(self.cursor.values()) == {END} and set(self.index.values()) == {7}, "Missing side")
        self.admit()
