"""Read-only verification of the V2 stop. Uses timestamps and volume flags only."""
import datetime as dt
import json
from pathlib import Path
import sys

ST = Path("C:/MoneyWay/session/nq-direction-v2-049caa0f")
sys.path.insert(0, str(ST))
import custody as c
import control as g
import monitor
from analysis import HOME

ROOT = ST/"quarantine"
BOX = HOME/"Strategies/files"/c.MAILBOX


def verify():
    g.release(HOME)
    c.check(c.digest(c.read(ST/"release.json")) ==
            "e2bf900ec4f4b221fc5ae678211599250dcbdbc20dde073131643c84e1ce1f78", "Release")
    initial = monitor.resources()
    monitor.guard(initial, True)
    run = json.loads(c.read(ROOT/"1.grant"))["run"]
    usage = json.loads(c.read(ST/(run+".usage")))
    monitor.guard(usage["initial"], True)
    monitor.guard(usage["minimum"])
    c.check(usage["growth"] <= 512*2**20, "Growth")
    q = c.schedule(ST/"proposed-blocks.tsv")
    for suffix in ("ok", "sent", "result", "ack"):
        c.check({p.stem for p in BOX.glob("*."+suffix)} == {str(i) for i in range(1, 8)}, "Markers")
    c.check(c.marker(BOX/(run+".8.request")) == q[7].request(run) and
            c.marker(BOX/(run+".error")) == "NQDirectionV2 STOP 8 PERMIT IOException"
            and (BOX/(run+".halt")).is_file() and not (ROOT/"8.grant").exists()
            and not (ROOT/"complete.json").exists(), "Unexpected continuation")
    c.check(not any((ST/f).exists() for f in ("pass-1.start", "pass-2.start", "verified.json",
                                              "admission.json")), "Bypass")
    flags = {side: {} for side in c.SIDES}
    total = 0
    chain = c.PLAN
    for item in q[:7]:
        monitor.resources()
        i, side = item.seq, item.side
        p = ROOT / (f"{(i+1)//2:02}." + ("sealed" if i < 7 else "pending"))
        receipt = c.read(p/(side+".json"))
        r = json.loads(receipt)
        grant = json.loads(c.read(ROOT/f"{i}.grant"))
        sent = c.marker(BOX/f"{i}.sent")
        c.check(grant == r["grant"] and grant["binding"] == g.RELEASE_SHA256 and
                grant["previous"] == chain and grant["run"] == run and
                grant["request"] == item.request(run) == c.marker(BOX/f"{i}.ok")
                == c.marker(BOX/f"{run}.{i}.request") and sent == grant["request"]+" "+str(r["sentMs"])
                and -500 <= r["sentMs"]-grant["atMs"] < 2500 and
                c.marker(BOX/f"{i}.result") == f"{sent} {r['receivedMs']} {item.count} {r['sha256']}"
                and c.marker(BOX/f"{i}.ack") == run+" "+r["sha256"], "Receipt drift")
        payload = c.read(p/(side+".csv"))
        rows = payload.splitlines()
        c.check(r["sha256"] == c.digest(payload) and r["side"] == side and r["sequence"] == i
                and len(rows) == r["rows"] == item.count, "Block drift")
        total += len(payload)
        chain = c.digest(receipt)
        if side == "ASK":
            pair = c.read(p/"pair.json")
            c.check(json.loads(pair) == dict(block=i//2, binding=g.RELEASE_SHA256,
                    bid=c.digest(c.read(p/"BID.json")), ask=chain), "Pair drift")
            chain = c.digest(pair)
        for j, line in enumerate(rows):
            t = int(line.partition(b",")[0])
            activity = float(line.rpartition(b",")[2])
            c.check(t not in flags[side] and t == item.first+j*60000 and activity >= 0, "Grid")
            flags[side][t] = activity > 0
        c.check(sum(not flags[side][item.first+j*60000] for j in range(item.count)) == r["flatZero"],
                "Activity drift")
    return flags, total, chain


def audit(flags):
    # Separate winter calendar over the exact received prefix, including the prior early close.
    days = []
    for j in range(73):
        day = dt.date(2013, 11, 29)+dt.timedelta(days=j)
        if day.weekday() >= 5 or str(day) in ("2013-12-25", "2014-01-01", "2014-01-20"):
            continue
        first = int(dt.datetime.combine(day, dt.time(14, 30), tzinfo=dt.timezone.utc).timestamp())*1000
        final = first+(209 if str(day) in ("2013-11-29", "2013-12-24") else 389)*60000
        days.append((str(day), [first+j*60000 for j in range(30)], final))
    valid, missing, pending = [], [], []
    for prev, today in zip(days, days[1:]):
        required = prev[1]+today[1]+[today[2]]
        known = [v.get(t) for v in flags.values() for t in required]
        if False in known:
            missing.append(today[0])
        elif None in known:
            pending.append(today[0])
        else:
            valid.append(today[0])
    blocked = json.loads(c.read(ST/"blocked.json"))
    upper = 251-len(missing)
    c.check(len(days)-1 == blocked["elapsed"][0] and
            upper == blocked["upper"][0] < 247 and not blocked["feasible"], "Stop inconsistent")
    return dict(confirmed=len(valid), pendingAsk=pending, unavailable=missing, maximum=upper)


if __name__ == "__main__":
    sides, size, last = verify()
    print(json.dumps(dict(audit=audit(sides), csvBytes=size, last=last,
                          rows={k: len(v) for k, v in sides.items()}), sort_keys=True))
