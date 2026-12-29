"""Read-only verification of the completed custody chain. No re-estimation or prices printed."""
import json
import sys

sys.path.insert(0, "C:/MoneyWay/session/nq-direction-v3-77fc59cf/recovery-067")
from recover import (ARM, BOX, HERE, OLD, OUT, PIN, ROOT, RUN, V3, c, check, digest,
                     evidence, frozen, jfx, m, p, read)

FREEZE = "550836b1499bc5172b7d2a6b431b5c4e8456ef037d9408f6106436f32b7cc7f7"
LOCAL = "12daa668da38671d1ac9e61849ee8debd59708f5bf4dcc9dd339682fa2991a5e"


def audit():
    m.guard(m.resources(), True)
    frozen(FREEZE)
    arm = json.loads(read(ARM))
    binding = digest(read(ARM))
    check(arm["freeze"] == FREEZE and arm["recovery"] == digest(read(OUT)) == LOCAL
          and arm["jfx"] == jfx() and arm["proof"] == digest(read(HERE/"synthetic.json")), "Release")
    incident = evidence()
    old = json.loads(read(OLD/"quarantine/1.grant"))["run"]
    run = arm["run"]
    check(c.marker(BOX/(run+".start")) == c.PLAN+" 68"
          and c.marker(BOX/(run+".complete")) == c.PLAN and
          not any((BOX/(run+s)).exists() for s in (".error", ".halt")), "Incomplete run")
    for suffix in ("sent", "ok", "result", "ack"):
        expected = {str(i) for i in range(1, 205) if i != 67 or suffix in ("sent", "ok")}
        check({f.stem for f in BOX.glob("*."+suffix)} == expected, "Marker inventory")
    prev = c.PLAN
    flags = {s: bytearray() for s in c.SIDES}
    anomalies = {}
    size = 0
    for q in c.schedule(OLD/"proposed-blocks.tsv"):
        m.resources()
        i, side = q.seq, q.side
        who, pin = (old, p.V2) if i < 8 else (RUN, PIN) if i <= 67 else (run, binding)
        base = ROOT/f"{(i+1)//2:02}.sealed"
        raw = read(base/(side+".json"))
        rec = json.loads(raw)
        data = read(base/(side+".csv"))
        grant = json.loads(read(ROOT/f"{i}.grant"))
        req = q.request(who)
        sent = req+" "+str(rec["sentMs"])
        check(grant == rec["grant"] and grant["previous"] == prev and grant["binding"] == pin
              and grant["run"] == who and grant["request"] == req == c.marker(BOX/f"{who}.{i}.request")
              and req == c.marker(BOX/f"{i}.ok") and sent == c.marker(BOX/f"{i}.sent")
              and rec["side"] == side and rec["sequence"] == i and rec["rows"] == q.count
              and digest(data) == rec["sha256"], "Chain")
        if i == 67:
            check(digest(raw) == LOCAL and prev == incident["previous"] and
                  rec["sha256"] == incident["files"]["67.part"], "Recovery")
        else:
            check(c.marker(BOX/f"{i}.ack") == who+" "+rec["sha256"] and
                  c.marker(BOX/f"{i}.result") == f"{sent} {rec['receivedMs']} {q.count} {rec['sha256']}",
                  "Result mismatch")
        if i < 67:
            check(digest(raw) == incident["receipts"][str(i)], "Prefix drift")
        lines = data.splitlines()
        check(len(lines) == q.count, "Truncation")
        unknown = []
        for line in lines:
            ts, _, high, low, _, volume = line.split(b",")
            check(int(ts) == c.FIRST+len(flags[side])*c.MINUTE, "Gap or duplicate")
            flags[side].append(float(volume) > 0)
            if not flags[side][-1] and float(high) != float(low):
                unknown.append(int(ts))
        check(unknown == rec.get("zeroMovingUtcMs", []) and
              flags[side][-q.count:].count(0) == rec["flatZero"]+len(unknown), "Activity mismatch")
        if unknown:
            anomalies[str(i)] = unknown
        size += len(data)
        prev = digest(raw)
        if side == "ASK":
            pair = read(base/"pair.json")
            check(json.loads(pair) == dict(block=i//2, binding=pin,
                  bid=digest(read(base/"BID.json")), ask=prev), "Broken pair")
            prev = digest(pair)
    check(json.loads(read(ROOT/"complete.json")) == dict(lastPairSha256=prev, binding=binding,
          pairs=102, state="Quarantined", plan=c.PLAN), "Archive")
    active = bytearray(a & b for a, b in zip(*flags.values(), strict=True))
    check(len(active) == 2631270, "Grid")
    raw = read(V3/"coverage.json")
    data = json.loads(raw)
    rows = list(p.classify(p.g.calendar(), active))
    cycles = [p.summarize([r for r in rows if r["cycle"] == i]) for i in range(5)]
    check(data["archive"] == digest(read(ROOT/"complete.json")) and data["mask"] == digest(active)
          and data["binding"] == binding and data["recovery"] == LOCAL and data["unknownMoving"] == anomalies
          and data["cycles"] == cycles and data["total"] == p.summarize(rows)
          and data["eligible"] == all(x["passed"] for x in cycles+[data["total"]]), "Coverage")
    if data["eligible"]:
        one = read(V3/"pass-1.json")
        check(json.loads(read(V3/"verified.json")) == dict(admission=digest(raw), hashes=[digest(one)]*2)
              and one == read(V3/"pass-2.json") and json.loads(one)["admission"] == digest(raw), "Reproduction")
    else:
        check(not list(V3.glob("pass-*")) and not (V3/"verified.json").exists(), "Unexpected measurement")
    print("Verified", size, "bytes", digest(raw), "eligible", data["eligible"],
          "unknown moving", sum(map(len, anomalies.values())), "last", prev)


if __name__ == "__main__":
    audit()
