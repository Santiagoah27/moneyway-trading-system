"""Verify a completed metadata run offline. Emit availability counts only."""
from datetime import datetime, timezone
import json
from pathlib import Path
import sys

sys.path.insert(0, "C:/MoneyWay/session/nq-history-check-v1-79fcdc1a")
import audit as a
import custody as c

ST, ROOT, BOX = a.ST, a.ROOT, a.BOX
PIN = "39d213accb2fd0b88fb870ccc5c6ada5af824b175ba01111cda2af936ba8ce34"


def checked():
    a.verify(PIN)
    release = c.read(ST / "release.json")
    r = json.loads(release)
    binding = c.digest(release)
    c.check(r["manifest"] == PIN and r["binary"] == c.digest(c.read(ST/"NQHistoryCheck.jfx"))
            and r["before"] == c.digest(c.read(ST/"before.json")), "Release changed")
    complete = json.loads(c.read(ROOT/"complete.json"))
    run = complete["run"]
    c.check(complete["release"] == binding and complete["calls"] == 65 and
            c.marker(BOX/(run+".start")) == c.PLAN+" 1" and
            c.marker(BOX/(run+".complete")) == c.PLAN, "Missing completion")
    for suffix in ("ok", "sent", "result", "ack"):
        c.check({p.name for p in BOX.glob("*."+suffix)} == {f"{j}.{suffix}" for j in range(1, 66)},
                "Unexpected marker")
    previous = c.PLAN
    records = []
    for q in a.requests():
        n = q.seq
        grant = json.loads(c.read(ROOT / f"{n}.grant"))
        record = c.read(ROOT / f"{n}.json")
        row = json.loads(record)
        req = q.request(run)
        c.check(grant == row["grant"] and grant["previous"] == previous and grant["binding"] == binding
                and grant["run"] == run and row["sequence"] == n and
                grant["request"] == req == c.marker(BOX / f"{run}.{n}.request") == c.marker(BOX/f"{n}.ok"),
                "Grant mismatch")
        previous = c.digest(record)
        sent = c.marker(BOX / f"{n}.sent")
        answer = c.marker(BOX / f"{n}.result")
        meta = row["metadata"]
        c.check(sent == req + " " + str(row["sent"]) and -500 <= row["sent"]-grant["atMs"] < 2500
                and row["sent"] <= row["end"] and row["digest"] == c.digest(c.read(BOX / f"{n}.result"))
                and answer == f"{sent} {row['end']} {row['count']} {meta}"
                and c.marker(BOX / f"{n}.ack") == f"{run} {n}", "Receipt drift")
        a.validate(q, row["count"], meta)
        a.m.guard(grant["reserve"], n == 1, r["initial"][3])
        records.append(row)
    c.check(previous == complete["last"] and records[-1]["sent"]-records[0]["sent"] < 600000, "Final chain")
    return records


def main():
    rows = checked()
    first = int(rows[0]["metadata"])
    print("FIRST", datetime.fromtimestamp(first/1000, timezone.utc).isoformat() if first < 2**63-1 else "N/D",
          file=sys.stderr)
    print("cycle\tpriorET\tdayET\tpurpose\tbid\task\tbidZero\taskZero\tpaired\tactive\tprior\topening\tend"
          "\tcrossed\tinvalid\tusable")
    table = c.read(ST/"schedule.tsv").decode().splitlines()[1:]
    for line, bid, ask in zip(table, rows[1::2], rows[2::2], strict=True):
        x, y = bid["metadata"], ask["metadata"]
        data = a.pair(x, y)
        c.check(data == ask["check"], "Availability drift")
        for row in (bid, ask):
            c.check(row["metadata"] not in ("BAD_TIME", "BAD_ORDER"), "Invalid grid")
        print(*line.split("\t")[:4], bid["count"], ask["count"], x.count("1"), y.count("1"),
              *(data[k] for k in ("paired", "active", "prior", "opening", "end", "crossed", "invalid")),
              int(data["usable"]), sep="\t")


if __name__ == "__main__":
    main()
