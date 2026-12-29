"""Independent offline checks of the grant and pair chains. No economic output before reproduction."""
import json
import sys
from pathlib import Path

import custody as c
import analysis as a
import monitor
import control as g

ST = g.STATION
ROOT = ST / "quarantine"


def verify():
    g.release(a.HOME)
    complete = json.loads(c.read(ROOT/"complete.json"))
    c.check(complete["pairs"] == 102 and complete["state"] == "Quarantined", "Incomplete")
    previous = c.PLAN
    box = a.HOME/"Strategies/files"/c.MAILBOX
    proc = monitor.identity(a.HOME)
    try:
        initial = monitor.resources(proc)
        monitor.guard(initial, True)
        total = count = 0
        runs = set()
        for q in c.schedule(ST/"proposed-blocks.tsv"):
            monitor.resources(proc, initial[3])
            n = q.seq
            base = ROOT / f"{(n+1)//2:02}.sealed"
            raw = base / (q.side + ".csv")
            record = c.read(base/(q.side+".json"))
            r = json.loads(record)
            grant = json.loads(c.read(ROOT/f"{n}.grant"))
            run = grant["run"]
            runs.add(run)
            req = q.request(run)
            sent = c.marker(box/f"{n}.sent")
            c.check(r["grant"] == grant and grant["previous"] == previous and
                    grant["binding"] == g.RELEASE_SHA256 and grant["request"] == req and
                    c.marker(box/f"{run}.{n}.request") == c.marker(box/f"{n}.ok") == req and
                    sent == req+" "+str(r["sentMs"]) and -500 <= r["sentMs"]-grant["atMs"] < 2500
                    and r["sequence"] == n and r["side"] == q.side and r["rows"] == q.count
                    and r["firstOpenUtcMs"] == q.first and r["lastOpenUtcMs"] == q.last
                    and r["sha256"] == c.digest(c.read(raw))
                    and c.marker(box/f"{n}.ack") == run+" "+r["sha256"]
                    and c.marker(box/f"{n}.result") == f"{sent} {r['receivedMs']} {q.count} {r['sha256']}",
                    "Mismatch at "+str(n))
            total += raw.stat().st_size
            count += r["rows"]
            previous = c.digest(record)
            if q.side == "ASK":
                pair = c.read(base/"pair.json")
                c.check(json.loads(pair) == dict(block=n//2, binding=g.RELEASE_SHA256,
                        bid=c.digest(c.read(base/"BID.json")), ask=previous), "Pair")
                previous = c.digest(pair)
        c.check(len(runs) == 1 and c.marker(box/(run+".complete")) == c.PLAN and
                len(list(box.glob("*.sent"))) == 204 and count == 5262540 and
                previous == complete["lastPairSha256"] and complete["binding"] == g.RELEASE_SHA256,
                "Incomplete run")
        usage = json.loads(c.read(ST/(run+".usage")))
        monitor.guard(usage["initial"], True)
        monitor.guard(usage["minimum"])
        c.check(usage["growth"] <= 512*2**20, "Peak")
        print("Archive", previous, count, total, usage, flush=True)
    finally:
        monitor.ctypes.windll.kernel32.CloseHandle(proc)


if __name__ == "__main__":
    c.check(Path(__file__).resolve().parent == ST and sys.argv[1:] == ["estimate"], "Scope")
    verify()
    a.run()
