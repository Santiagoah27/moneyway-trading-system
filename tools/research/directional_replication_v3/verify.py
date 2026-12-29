"""Reconcile the runs offline. Only explicit --park archives the exact expired, unused ticket."""
import sys
import json
from collections import Counter
from pipeline import OLD, ST, ROOT, BOX, V2, STOP, c, m, g, Chain, Masks, check, digest, read, classify, summarize

PIN = "d50154ab55efe1c1430d277a8fc1c6e940d37ae1d8b39b3a99c8f298eed8b420"


FIRST = "51c8469be09c588afc28579996ebf834"
EXPIRED = "af26c5bdf2fd52c9044d3833296691bc"
PARKED = ST/(EXPIRED+".expired.json")


def expired(ticket, ready):
    check(digest(read(ticket)) == "92a876a3d22e14e4e5f91ba5b3372f7bfc1b9812573a43ccf19476de531991c2"
          and digest(read(ready)) == "7a9fc37b5a35f4a07a68ce9ea23e3d672f5b3991f7fd21548057d8cd65683fb8"
          and digest(read(ST/(EXPIRED+".usage"))) ==
          "0341e7c0e2351bcf28e5becc685f6f4550c6f87820b335838cfb29fd45f25a11", "Second ticket drift")
    unused(EXPIRED, ticket, ready)


def first_expiry():
    ticket, ready = ST/(FIRST+".expired.json"), BOX/(EXPIRED+".prior")
    check(digest(read(ticket)) == "34ebbef0a456936e5a5e0442a83120a8ecd1674be54b8a26aafec72f7bd17340"
          and digest(read(ready)) == "ebdf59522924537537a0acec33487852d8bd533c37b6a4b7f5e6363c98ff5ff9"
          and digest(read(ST/(FIRST+".usage"))) ==
          "99b42e8c06272b87e0a4c690f3478f343b9d768e92b1a78c6e582341aede7ac0", "Ticket drift")
    unused(FIRST, ticket, ready)


def unused(run, ticket, ready):
    halt = BOX/(run+".halt")
    check(read(halt) == b"" and halt.stat().st_mtime_ns//1000000 >=
          json.loads(read(ticket))["atMs"]+1200000 and
          {p.name for p in BOX.glob(run+".*")} == {run+".halt", run+".prior"}
          and c.now()-ready.stat().st_mtime_ns//1000000 >= 2500, "Attempt or active monitor")


def audit(park=False):
    m.guard(m.resources(), True)
    release = read(ST/"release.json")
    check(digest(release) == PIN and digest(read(OLD/"blocked-attempt.json")) == STOP, "Release")
    for name, h in json.loads(release)["files"].items():
        check(digest(read(ST/name)) == h, "Frozen file")
    old = json.loads(read(OLD/"quarantine/1.grant"))["run"]
    prior = json.loads(read(OLD/"blocked-attempt.json"))
    first_expiry()
    for name, h in prior["markers"].items():
        check(digest(read(BOX/(FIRST+".prior" if name == "ready" else name))) == h, "Old marker")
    for name, h in prior["records"].items():
        check(digest(read(OLD/name)) == h, "Old record")
    if park or not (ST/"armed.json").exists():
        import msvcrt
        with (ST/"monitor.lock").open("r+b") as lock:
            msvcrt.locking(lock.fileno(), msvcrt.LK_NBLCK, 1)
            ticket = ST/"armed.json" if park else PARKED
            expired(ticket, BOX/"ready")
            chain = Chain(BOX, ROOT, c.schedule(OLD/"proposed-blocks.tsv"), Masks(), m.resources, PIN)
            check(chain.recover() == 8 and chain.previous == prior["last"]
                  and not list(ST.glob("pass-*")) and not (ST/"coverage.json").exists(), "Not idle")
            if park:
                c.publish(ticket, PARKED)
            print("Expired before start. Prefix intact. Next sequence 8.", m.resources())
            return
    armed = json.loads(read(ST/"armed.json"))
    check(armed["pin"] == PIN and armed["atMs"] >= json.loads(release)["frozenAtMs"], "Arming")
    new = armed["run"]
    expired(PARKED, BOX/(new+".prior"))
    check(old != new and c.marker(BOX/(new+".start")) == c.PLAN+" 8"
          and c.marker(BOX/(new+".complete")) == c.PLAN, "Continuation")
    for suffix in ("ok", "sent", "result", "ack"):
        check({f.stem for f in BOX.glob("*."+suffix)} == {str(n) for n in range(1, 205)}, "Scope")
    check(not list(ROOT.glob("*.pending")) and len(list(ROOT.glob("*.sealed"))) == 102, "Pairs")
    previous = c.PLAN
    count = Counter()
    flags = {s: bytearray() for s in c.SIDES}
    for q in c.schedule(OLD/"proposed-blocks.tsv"):
        m.resources()
        i, side = q.seq, q.side
        run, pin = (old, V2) if i <= 7 else (new, PIN)
        base = ROOT/f"{(i+1)//2:02}.sealed"
        data = read(base/(side+".csv"))
        raw = read(base/(side+".json"))
        r = json.loads(raw)
        grant = json.loads(read(ROOT/f"{i}.grant"))
        req = q.request(run)
        sent = req+" "+str(r["sentMs"])
        check(grant == r["grant"] and grant["binding"] == pin and grant["previous"] == previous
              and grant["run"] == run and grant["request"] == req == c.marker(BOX/f"{run}.{i}.request")
              and c.marker(BOX/f"{i}.ok") == req and c.marker(BOX/f"{i}.sent") == sent
              and c.marker(BOX/f"{i}.result") == f"{sent} {r['receivedMs']} {q.count} {r['sha256']}"
              and c.marker(BOX/f"{i}.ack") == run+" "+r["sha256"] and digest(data) == r["sha256"]
              and r["side"] == side and r["sequence"] == i and r["rows"] == q.count, "Chain")
        if i == 8:
            check(previous == prior["last"] and grant["atMs"] >= armed["atMs"], "Bridge")
        previous = digest(raw)
        lines = data.splitlines()
        check(len(lines) == q.count, "Count")
        for line in lines:
            check(int(line.partition(b",")[0]) == c.FIRST+len(flags[side])*c.MINUTE, "Timestamp")
            flags[side].append(float(line.rpartition(b",")[2]) > 0)
        check(flags[side][-q.count:].count(0) == r["flatZero"], "Mask")
        count["bytes"] += len(data)
        count["flatPositive"+side] += r["flatPositive"]
        if side == "ASK":
            pair = read(base/"pair.json")
            check(json.loads(pair) == dict(block=i//2, binding=pin, bid=digest(read(base/"BID.json")),
                                           ask=previous), "Pair seal")
            previous = digest(pair)
    check(json.loads(read(ROOT/"complete.json")) == dict(lastPairSha256=previous, binding=PIN,
          pairs=102, state="Quarantined", plan=c.PLAN), "End")
    for s in c.SIDES:
        check(len(flags[s]) == 2631270, "Total")
        count["flatZero"+s] = flags[s].count(0)
    active = bytearray(a & b for a, b in zip(*flags.values(), strict=True))
    days = list(g.calendar())
    check(read(OLD/"calendar.tsv") == g.expanded(), "Calendar")
    rows = list(classify(days, active))
    cycles = [summarize([r for r in rows if r["cycle"] == i]) for i in range(5)]
    print("CHAIN", previous, dict(count), "BILATERAL", sum(active))
    print("VALID", [v["valid"] for v in cycles], "TOTAL", summarize(rows))
    print("MASK", digest(active))
    if (ST/"coverage.json").exists():
        data = json.loads(read(ST/"coverage.json"))
        check(data["cycles"] == cycles and data["total"] == summarize(rows)
              and data["mask"] == digest(active) and data["archive"] == digest(read(ROOT/"complete.json"))
              and data["binding"] == PIN, "Admission mismatch")
        if data["eligible"]:
            proof = json.loads(read(ST/"verified.json"))
            check(proof["admission"] == digest(read(ST/"coverage.json"))
                  and proof["hashes"] == [digest(read(ST/f"pass-{i}.json")) for i in (1, 2)]
                  and len(set(proof["hashes"])) == 1, "Reproduction")
        else:
            check(not list(ST.glob("pass-*")) and not (ST/"verified.json").exists(), "Unexpected exposure")
        print("RECONCILED", data["eligible"])


if __name__ == "__main__":
    check(sys.argv[1:] in ([], ["--park"]), "Arguments")
    audit(sys.argv[1:] == ["--park"])
