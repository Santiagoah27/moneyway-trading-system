"""Single-use local monitor. No external service client or price files."""
import csv
from dataclasses import dataclass
from datetime import datetime, timedelta, timezone
import json
import os
from pathlib import Path
import sys
import time

import custody as c
import resources as m

ST = Path("C:/MoneyWay/session/nq-history-check-v1-79fcdc1a")
HOME = Path(os.environ["LOCALAPPDATA"]) / "Programs/JForex4"
BOX = HOME / "Strategies/files" / c.MAILBOX
ROOT = ST / "receipts"


@dataclass(frozen=True)
class Request:
    seq: int
    first: int
    last: int
    side: str

    def request(self, run):
        return f"{run} {c.PLAN} {self.seq} {self.first} {self.last} {self.side}"


def requests():
    raw = c.read(ST / "schedule.tsv")
    c.check(c.digest(raw) == c.PLAN, "Scope")
    q = [Request(1, 0, 0, "FIRST_M1")]
    for row in csv.DictReader(raw.decode().splitlines(), delimiter="\t"):
        x, y = int(row["first"]), int(row["last"])
        c.check(1322663400000 <= x <= y < 1543611600000 and x > q[-1].last
                and x % 60000 == 0 and y-x == 1829*60000, "Interval")
        for side in ("BID", "ASK"):
            q.append(Request(len(q)+1, x, y, side))
    c.check(len(q) == 65, "Budget")
    return q


def cache():
    files = {}
    for q in requests()[1:]:
        d = datetime.fromtimestamp(q.first/1000, timezone.utc).date()
        for day in (d, d+timedelta(days=1)):
            p = HOME / ".cache/USATECHIDXUSD" / str(day.year) / f"{day.month-1:02}" / f"{day.day:02}"
            f = p / (q.side + "_candles_min_1.bi5")
            stat = f.stat() if f.is_file() else None
            files[str(day)+"-"+q.side] = [stat.st_size, stat.st_mtime_ns] if stat else None
    return files


def validate(q, count, mask):
    if q.seq == 1:
        c.check(count == 0 and 0 <= int(mask) <= 2**63-1, "Data service")
    elif mask in ("EMPTY", "NULL", "BAD_TIME", "BAD_ORDER"):
        c.check((count == 0 and mask == "EMPTY") or (count == -1 and mask == "NULL")
                or (count > 0 and mask.startswith("BAD_")), "Response status")
    else:
        c.check(len(mask) == 1830 and not set(mask)-set("012345") and
                count == len(mask)-mask.count("0"), "Grid or mask")


def pair(bid, ask):
    def expand(mask):
        return mask if len(mask) == 1830 else "0"*1830
    left, right = expand(bid), expand(ask)
    valid = [b in "23" and a in "23" for b, a in zip(left, right, strict=True)]
    return dict(prior=sum(valid[:30]), opening=sum(valid[1440:1470]), end=int(valid[-1]),
                paired=sum(b != "0" and a != "0" for b, a in zip(left, right)),
                active=sum(valid), crossed=right.count("4"),
                invalid=left.count("5")+right.count("5"),
                usable=all(valid[:30]) and all(valid[1440:1470]) and valid[-1])


class Probe(c.Custody):
    def recover(self):
        c.check(not any(self.root.iterdir()) and not any(self.box.iterdir()), "No second attempt")
        return 1

    def consume(self, q):
        n = q.seq
        grant = json.loads(c.read(self.root / f"{n}.grant"))
        req = q.request(self.run)
        ok = self.box / f"{n}.ok"
        sent = c.marker(self.box / f"{n}.sent")
        result = c.marker(self.box / f"{n}.result")
        c.check(grant["binding"] == self.binding and grant["previous"] == self.previous
                and grant["run"] == self.run and grant["request"] == req == c.marker(ok)
                == c.marker(self.box / f"{self.run}.{n}.request")
                and result.startswith(sent+" ") and sent.startswith(req+" "), "Marker drift")
        ms = int(sent[len(req)+1:])
        end, count, mask = result[len(sent)+1:].split(" ")
        c.check(-500 <= ms-grant["atMs"] < 2500 and -500 <= ms-ok.stat().st_mtime_ns//1000000 < 2500
                and int(end) >= ms, "Timing")
        validate(q, int(count), mask)
        record = dict(sequence=n, grant=grant, sent=ms, end=int(end), count=int(count), metadata=mask,
                      digest=c.digest(c.read(self.box / f"{n}.result")))
        if q.side == "BID":
            self.bids = mask
        if q.side == "ASK":
            record["check"] = pair(self.bids, mask)
            self.bids = None
        self.previous = c.report(self.root / f"{n}.json", record)
        return str(n)

    def finish(self):
        c.report(self.root / "complete.json", dict(last=self.previous, release=self.binding,
                                                  calls=len(self.queries), run=self.run))


def verify(h):
    data = c.read(ST / "manifest.json")
    c.check(c.digest(data) == h, "Manifest drift")
    manifest = json.loads(data)
    c.check(manifest["plan"] == c.PLAN and manifest["barsCalls"] == 64 and
            manifest["metadata"] == 1 and not manifest["economics"], "Bad manifest")
    for name, pin in manifest["files"].items():
        c.check(c.digest(c.read(ST / name)) == pin, "File drift " + name)
    for name, pin in manifest["libraries"].items():
        c.check(c.digest(c.read(HOME / "libs/demo/4.9.16" / name)) == pin, "Library drift")


def armed(h, proc):
    verify(h)
    initial = m.resources(proc)
    m.guard(initial, True)
    minimum = initial[:3]
    peak = initial[3]

    def sample():
        nonlocal peak
        v = m.resources(proc, initial[3])
        peak = max(peak, v[3])
        minimum[:] = map(min, minimum, v[:3])
        return v

    c.check(not BOX.exists() and not ROOT.exists() and not (ST/"release.json").exists(), "Already used")
    c.directory(BOX.parent)
    binary = ST / "NQHistoryCheck.jfx"
    c.check(not binary.exists(), "Compile only after monitor preflight")
    before = c.report(ST / "before.json", cache())
    print("WAIT_COMPILE", initial, flush=True)
    deadline = time.monotonic()+1200
    while not binary.is_file():
        c.check(time.monotonic() < deadline, "Compilation timeout")
        sample()
        time.sleep(.25)
    time.sleep(.5)
    j = c.read(binary)
    size = int.from_bytes(j[60:64], "big")
    c.check(j[:4] == bytes([0, 0, 0, 3]) and j[64:64+size] == b"NQHistoryCheck"
            and int.from_bytes(j[64+size:68+size], "big") == len(j)-72-size
            and j[-4:] == bytes(4) and binary.stat().st_mtime_ns >= (ST/"NQHistoryCheck.java").stat().st_mtime_ns,
            "Unexpected JFX")
    pin = c.digest(j)
    binding = c.report(ST / "release.json", dict(manifest=h, binary=pin, before=before, initial=initial,
                                               maxBarsCalls=64, meta=1, atMs=c.now(), demoLocal=True))
    BOX.mkdir()
    ROOT.mkdir()

    def preflight(first):
        verify(h)
        c.check(c.digest(c.read(binary)) == pin and c.digest(c.read(ST/"release.json")) == binding,
                "Binding drift")
        m.guard(sample(), first)

    runner = Probe(BOX, ROOT, requests(), None, sample, binding)
    try:
        runner.supervise(preflight)
        print("DONE", runner.previous, flush=True)
    finally:
        c.report(ST / "after.json", cache())
        c.report(ST / "resources.json", dict(initial=initial, minimum=minimum, growth=peak-initial[3],
                                             endMs=c.now(), final=m.resources(proc)))


if __name__ == "__main__":
    import msvcrt
    c.check(Path(__file__).resolve().parent == ST and len(sys.argv) == 2, "Wrong station")
    c.directory(ST)
    with (ST / "lock").open("a+b") as lock:
        msvcrt.locking(lock.fileno(), msvcrt.LK_NBLCK, 1)
        handle = m.identity(HOME)
        try:
            armed(sys.argv[1], handle)
        finally:
            m.ctypes.windll.kernel32.CloseHandle(handle)
