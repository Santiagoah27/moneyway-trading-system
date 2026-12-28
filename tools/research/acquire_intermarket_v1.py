"""Bound JForex4 Desktop to the frozen intermarket prefixes. No retries."""
import json
import os
import sys
from pathlib import Path

from intermarket_v1 import (BASE, LIB, SESSION, STATION, SYMBOLS, c, check, digest, inputs,
                            java, projection, read, schedule)
import monitor

PIN = "3ffd7ba27624563606055fa9a710b82e48c879c23d325f6891ce2d26b21138f1"
VAULT = STATION / "private"


def frozen():
    raw = read(STATION / "freeze.json")
    check(digest(raw) == PIN, "Freeze digest")
    meta = json.loads(raw)
    files = inputs()
    plan = schedule(projection())
    files["MWIntermarketV1.java"] = java(plan, meta["seal"])
    for name, data in files.items():
        check(data == read(STATION / name) and digest(data) == meta["files"][name], name)
    check(BASE == meta["base"] and len(plan)*2 == meta["calls"] == 202 and
          sum(p[-1]*2 for p in plan) == meta["rows"] == 16058, "Call budget")
    return meta, plan


class Prefix(c.Query):
    side = "BID"

    @property
    def symbol(self):
        return SYMBOLS[(self.seq-1) % 2]

    def request(self, run):
        return f"{run} {c.PLAN} {self.seq} {self.first} {self.last} {self.symbol} BID"


class Grid:
    # No previous quote reference. inspect validates every timestamp against the plan.
    def accept(self, side, t, line, mask):
        return 0


class PrivateArchive(c.Custody):
    def recover(self):
        check(not any(self.root.iterdir()) and not any(self.box.iterdir()), "Prior attempt")
        return 1

    def consume(self, q):
        n = q.seq
        grant = json.loads(read(self.root / f"{n}.grant"))
        req = q.request(self.run)
        check(grant["run"] == self.run and grant["request"] == req and
              grant["binding"] == self.binding and grant["previous"] == self.previous, "Grant")
        permit = self.box / f"{n}.ok"
        check(c.marker(permit) == req == c.marker(self.box / f"{self.run}.{n}.request"), "Permit")
        sent = c.marker(self.box / f"{n}.sent")
        result = c.marker(self.box / f"{n}.result")
        check(sent.startswith(req + " ") and result.startswith(sent + " "), "Send mismatch")
        start = int(sent[len(req)+1:])
        end, count, sha = result[len(sent)+1:].split()
        check(start <= int(end) and int(count) == q.count and
              all(-500 <= start-t < 2500 for t in (grant["atMs"], permit.stat().st_mtime_ns//1000000)),
              "Timing or size")
        part = self.box / f"{n}.part"
        _, stats = c.inspect(part, q, sha, self.reference)
        c.publish(part, self.root / f"{n}.csv")
        self.previous = c.report(self.root / f"{n}.json", dict(grant=grant, sha256=sha,
            sent=start, end=int(end), symbol=q.symbol, count=q.count, zero=stats["flatZero"]))
        if n <= 4:
            check(not stats["flatZero"], "Qualification missing activity")
        if n == 4 or n % 20 == 0:
            print("Verified", n, flush=True)
        return sha

    def finish(self):
        c.report(self.root / "complete.json", dict(last=self.previous, freeze=PIN,
                 binding=self.binding, queries=len(self.queries), run=self.run))


def queries(plan):
    return [Prefix(2*i+j+1, start, length) for i, (_, _, start, length) in enumerate(plan)
            for j in range(2)]


def acquire(binary):
    import ctypes
    import msvcrt
    meta, plan = frozen()
    home = Path(os.environ["LOCALAPPDATA"]) / "Programs/JForex4"
    libs = json.loads(read(monitor.STATION / "manifest.json"))["librarySha256"]
    check(len(libs) == 3 and all(Path(name).name == name and
          digest(read(home / "libs/demo/4.9.16" / name)) == sha for name, sha in libs.items()), "Libraries")
    box = home / "Strategies/files" / ("MWIM_" + meta["seal"][:12])
    c.directory(box.parent)
    proc = monitor.identity(home)
    original = c.PLAN
    try:
        initial = monitor.resources(proc)
        monitor.guard(initial, True)
        with (STATION / "reader.lock").open("a+b") as lock:
            msvcrt.locking(lock.fileno(), msvcrt.LK_NBLCK, 1)
            for path in (VAULT, box):
                path.mkdir(exist_ok=True)
                c.directory(path)
                check(not any(path.iterdir()), "Prior attempt. No retries.")

            def sample():
                return monitor.resources(proc, initial[3])

            def preflight(first):
                for path in (VAULT, box):
                    c.directory(path)
                check(digest(read(STATION / "freeze.json")) == PIN and
                      digest(read(STATION / "MWIntermarketV1.jfx")) == binary and
                      digest(read(STATION / "MWIntermarketV1.java")) == meta["files"]["MWIntermarketV1.java"],
                      "Release drift")
                monitor.guard(sample(), first)

            preflight(True)
            binding = c.report(STATION / "release.json", dict(freeze=PIN, compiled=binary,
                libraries=libs, source={path.name: digest(read(path)) for path in
                (Path(__file__).resolve(), LIB / "custody.py", LIB / "monitor.py",
                 Path(__file__).resolve().with_name("intermarket_v1.py"))}))
            # Dedicated process. Bind the inherited ticket protocol only for this monitor.
            c.PLAN = meta["seal"]
            reader = PrivateArchive(box, VAULT, queries(plan), Grid(), sample, binding)
            print("Preflight", initial, "run", reader.run, flush=True)
            reader.supervise(preflight)
            print("Complete", sample(), digest(read(VAULT / "complete.json")), flush=True)
    finally:
        c.PLAN = original
        ctypes.windll.kernel32.CloseHandle(proc)


if __name__ == "__main__":
    check(len(sys.argv) == 3 and sys.argv[1] == "monitor", "Expected monitor and compiled SHA-256")
    acquire(sys.argv[2])
