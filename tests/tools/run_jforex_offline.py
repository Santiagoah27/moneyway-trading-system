"""Full-size synthetic exercise. Run with Python -B and the path to the isolated ECJ output."""
import os
import csv
import hashlib
import time
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory

BASE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(BASE / "tools/market-data/jforex"))
import custody as c
import monitor

API = Path(os.environ["LOCALAPPDATA"]) / "Programs/JForex4"
BLOCKS = BASE / "docs/research/nasdaq-historical-data-semantic-contract-v1/proposed-blocks.tsv"


def synthetic_reference():
    """Independent expected digests on the 122 original partitions, including gaps between probes."""
    ref = c.Reference.__new__(c.Reference)
    masks = bytes(7 if t % 420000 == 0 else 1 for t in range(c.FIRST, c.END, c.MINUTE))
    ref.masks = dict.fromkeys(c.SIDES, masks)
    ref.ends = {side: {} for side in c.SIDES}
    original = BASE / "docs/research/nasdaq-strategic-discovery-v2/qualification.tsv"
    with original.open(encoding="ascii") as stream:
        for query in csv.DictReader(stream, delimiter="\t"):
            side = query["side"]
            first, last = int(query["firstOpenMsUTC"]), int(query["lastOpenMsUTCInclusive"])
            o, h = ("10.0", "11.0") if side == "BID" else ("10.25", "11.25")
            sha = hashlib.sha256()
            for t in range(first, last+c.MINUTE, c.MINUTE):
                flat = t % 420000 == 0
                sha.update(f"{t},{o},{o if flat else h},{o},{o},{0.0 if flat else 2.0}\n".encode())
            ref.ends[side].setdefault(first-c.MINUTE, None)
            ref.ends[side][last] = sha.hexdigest()
    return ref


def exercise(classes, mode, calls, ref):
    with TemporaryDirectory(dir=classes, prefix="offline-") as tmp:
        box = Path(tmp) / c.MAILBOX
        root = Path(tmp) / "private"
        box.mkdir()
        root.mkdir()
        if mode in ("live", "remote"):
            c.signal(box / "ready", f"{c.PLAN} {'a'*32} 1")
        proc = subprocess.Popen([
            str(API / "jre/bin/java.exe"), "-Xmx128m", "-XX:ActiveProcessorCount=1",
            "-cp", str(classes) + ";" + str(API / "libs/demo/4.9.16/jforex-api-4.9.8.jar"),
            "NQArchiveOffline", tmp, mode, str(calls)
        ], stdout=subprocess.PIPE, text=True)
        try:
            def sample():
                c.check(proc.poll() is None or (box / "122.ack").exists(), "Offline process exited")
                reading = monitor.resources()
                minima[:] = map(min, minima, reading[:3])
                return reading

            def before(first):
                monitor.guard(sample(), first)

            archive = c.Custody(box, root, c.schedule(BLOCKS), ref, sample, "synthetic")
            if mode == "full":
                start = time.monotonic()
                archive.supervise(before)
                c.check(len(list(root.glob("*.sealed"))) == 61, "Missing pairs")
                c.check((root / "complete.json").is_file(), "Missing seal")
                print("seconds", round(time.monotonic()-start, 2), "matched", ref.matched,
                      "minima", minima, flush=True)
            elif mode in ("duplicate", "cross"):
                try:
                    archive.supervise(before)
                except RuntimeError as exc:
                    c.check(len(list(box.glob("*.sent"))) == calls and not list(root.glob("*.sealed")),
                            "Unexpected synthetic failure")
                    if mode == "cross":
                        c.check(str(exc) == "Unpaired or crossed", "Expected cross")
                else:
                    raise AssertionError("Fault accepted")
            output, _ = proc.communicate(timeout=15)
            c.check(proc.returncode == 0 and f"synthetic={calls}" in output, "Unexpected query count")
            print(mode, output.strip(), flush=True)
        finally:
            if proc.poll() is None:
                proc.kill()  # Only the isolated test JVM created above.
                proc.wait()


if __name__ == "__main__":
    minima = monitor.resources()[:3]
    monitor.guard(minima, True)
    reference = synthetic_reference()
    for case, count in (("live", 0), ("remote", 0), ("unarmed", 0), ("duplicate", 1), ("cross", 2), ("full", 122)):
        exercise(Path(sys.argv[1]).resolve(), case, count, reference)
    print("PASS synthetic only", monitor.resources())
