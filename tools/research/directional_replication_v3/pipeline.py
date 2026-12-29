"""V3 admission and continuation. V2 code, grants, JFX and data remain sealed."""
import json
import os
from pathlib import Path
import sys

OLD = Path("C:/MoneyWay/session/nq-direction-v2-049caa0f")
ST = OLD.parent / "nq-direction-v3-77fc59cf"
ROOT = ST / "quarantine"
HOME = Path(os.environ["LOCALAPPDATA"]) / "Programs/JForex4"
V2 = "e2bf900ec4f4b221fc5ae678211599250dcbdbc20dde073131643c84e1ce1f78"
STOP = "3cb1644566652e4adf0a159835417d41f43e9a91243d0e7ea4e857fbb5a5ff54"
DOC = "330cd62899f281cc61bd9dd58aa68b9678b171a66017a5cb11555f1a948c445d"
sys.path.insert(0, str(OLD))
import control as g
import custody as c
import monitor as m
from custody import check, read, digest, report

BOX = HOME / "Strategies/files" / c.MAILBOX
FILES = ("pipeline.py", "amendment.md", "checks.py")
OPEN = [251, 252, 253, 252, 252]


def threshold(n):
    return (95*n+99)//100


def classify(days, active):
    previous = None
    for day, cycle, t, n in days:
        if not n:
            yield dict(day=day, cycle=cycle, status="ScheduledClosure")
            continue
        current = all(active[t:t+30])
        if cycle >= 0:
            check(previous is not None and t+n <= len(active), "Incomplete grid")
            close = bool(active[t+n-1])
            status = ("NotEvaluable" if not (current and previous[1]) else
                      "Eligible" if close else "Censored")
            yield dict(day=day, cycle=cycle, status=status, prior=previous[0],
                       opening=current, preceding=previous[1], close=close,
                       insideUnknown=active[t+30:t+n-1].count(0), early=n == 210)
        previous = day, current


def summarize(rows):
    opened = [r for r in rows if r["status"] != "ScheduledClosure"]
    k = sum(r["status"] == "Eligible" for r in opened)
    return dict(nominal=len(rows), opened=len(opened), closures=len(rows)-len(opened),
                early=sum(r["early"] for r in opened), valid=k,
                notEvaluable=sum(r["status"] == "NotEvaluable" for r in opened),
                censored=sum(r["status"] == "Censored" for r in opened),
                interiorOnly=sum(r["insideUnknown"] > 0 and r["status"] == "Eligible" for r in opened),
                unknown={key: sum(not r[key] for r in opened) for key in ("opening", "preceding", "close")},
                minimum=threshold(len(opened)), nominalMinimum=threshold(len(rows)),
                passed=k >= threshold(len(opened)), nominalPassed=k >= threshold(len(rows)))


def coverage(ref):
    ref.complete()
    rows = list(classify(ref.days, ref.active))
    cycles = [summarize([r for r in rows if r["cycle"] == i]) for i in range(5)]
    total = summarize(rows)
    old = g.coverage(ref.days, ref.active, len(ref.active))
    check([v["opened"] for v in cycles] == OPEN and all(v["closures"] == 9 for v in cycles)
          and [v["valid"] for v in cycles] == old["valid"] == old["upper"], "Coverage drift")
    return dict(total=total, cycles=cycles, nominalPassed=old["feasible"],
                eligible=all(v["passed"] for v in cycles+[total]),
                exceptions=[r for r in rows if r["status"] in ("Censored", "NotEvaluable")],
                calendar=digest(read(OLD/"calendar.tsv")), mask=digest(ref.active),
                archive=digest(read(ROOT/"complete.json")))


class Masks(g.Reference):
    def complete(self):
        check(set(self.cursor.values()) == {c.END} and set(self.index.values()) == {7}, "Missing side")


class Chain(c.Custody):
    def consume(self, q):
        binding = self.binding
        try:
            if q.seq <= 7:
                self.binding = V2
            value = super().consume(q)
            if q.seq == 7:
                check(self.previous == json.loads(read(OLD/"blocked-attempt.json"))["last"], "Prefix drift")
            return value
        finally:
            self.binding = binding


def verify(pin):
    c.directory(ST)
    c.directory(BOX.parent)
    c.directory(BOX)
    check(g.RELEASE_SHA256 == V2 and g.STATION == OLD and
          digest(read(OLD/"blocked-attempt.json")) == STOP, "V2 drift")
    g.release(HOME)
    files = {f: digest(read(ST/f)) for f in FILES}
    check(files["amendment.md"] == DOC and Path(__file__).resolve() == ST/"pipeline.py", "Wrong station")
    if pin is None:
        return report(ST/"release.json", dict(files=files, previous=V2, stop=STOP, plan=c.PLAN,
                      first=8, last=204, openSessions=OPEN, minimumPercent=95, frozenAtMs=c.now()))
    raw = read(ST/"release.json")
    check(digest(raw) == pin and json.loads(raw)["files"] == files, "V3 drift")


def prepare():
    check(not ROOT.exists() and not (ST/"release.json").exists(), "Station used")
    m.guard(m.resources(), True)
    pin = verify(None)
    evidence = json.loads(read(OLD/"blocked-attempt.json"))
    for name, h in evidence["markers"].items():
        check(digest(read(BOX/name)) == h, "Old marker drift")
    ROOT.mkdir()
    for name, h in evidence["records"].items():
        data = read(OLD/name)
        check(digest(data) == h, name)
        if name.startswith("quarantine/"):
            dest = ST/name
            dest.parent.mkdir(exist_ok=True)
            c.write(dest, data)
    reader = Chain(BOX, ROOT, c.schedule(OLD/"proposed-blocks.tsv"), Masks(), m.resources, pin)
    check(reader.recover() == 8, "Wrong resume point")
    print("FROZEN", pin, "next=8", m.resources())


def reconcile(reader):
    runs = set()
    for q in reader.queries:
        grant = json.loads(read(ROOT/f"{q.seq}.grant"))
        run = grant["run"]
        m.guard(grant["reserve"], q.seq in (1, 8))
        if q.seq > 7:
            runs.add(run)
        rec = json.loads(read(ROOT/f"{(q.seq+1)//2:02}.sealed"/(q.side+".json")))
        check(c.marker(BOX/f"{q.seq}.ack") == run+" "+rec["sha256"], "ACK drift")
    check(len(runs) == 1, "Unexpected run")
    run = runs.pop()
    check(c.marker(BOX/(run+".start")) == c.PLAN+" 8" and
          c.marker(BOX/(run+".complete")) == c.PLAN and
          not any((BOX/(run+s)).exists() for s in (".error", ".halt")), "Run not verified")
    usage = json.loads(read(ST/(run+".usage")))
    m.guard(usage["initial"], True)
    m.guard(usage["minimum"])
    check(usage["growth"] <= 512*2**20, "Growth")
    return usage


def evaluate(reader, pin, admission, data):
    import analysis
    analysis.ROOT = ROOT
    hashes = []
    for i in (1, 2):
        verify(pin)
        reader.sample()
        check(data["eligible"] and digest(read(ROOT/"complete.json")) == data["archive"]
              and digest(read(ST/"coverage.json")) == admission, "Admission drift")
        c.write(ST/f"pass-{i}.start", admission.encode())
        rows = analysis.extract(reader.queries, reader.reference, reader.sample)
        check(len(rows) == 1305 and
              [sum(r["cycle"] == k and r["y"] is not None for r in rows) for k in range(5)] ==
              [v["valid"] for v in data["cycles"]], "Pair drift")
        results = analysis.evaluate(rows, reader.sample)
        hashes.append(report(ST/f"pass-{i}.json", dict(admission=admission, results=results)))
        reader.sample()
    check(hashes[0] == hashes[1], "Reproduction mismatch")
    verify(pin)
    report(ST/"verified.json", dict(hashes=hashes, admission=admission))
    print("Reproduced", hashes[0])


def run(mode, pin):
    import msvcrt
    verify(pin)
    proc = m.identity(HOME)
    try:
        initial = m.resources(proc)
        m.guard(initial, True)
        low, peak = initial[:3], initial[3]

        def sample():
            nonlocal peak
            v = m.resources(proc, initial[3])
            low[:] = map(min, low, v[:3])
            peak = max(peak, v[3])
            return v

        def guard(first):
            c.directory(ROOT)
            verify(pin)
            m.guard(sample(), first)

        with (ST/"monitor.lock").open("a+b") as lock:
            msvcrt.locking(lock.fileno(), msvcrt.LK_NBLCK, 1)
            reader = Chain(BOX, ROOT, c.schedule(OLD/"proposed-blocks.tsv"), Masks(), sample, pin)
            try:
                if mode == "acquire":
                    check(reader.recover() == 8 and not (ST/"armed.json").exists(), "Do not repeat")
                    report(ST/"armed.json", dict(run=reader.run, pin=pin, atMs=c.now()))
                    print("RESUME", reader.run, initial)
                    reader.supervise(guard)
                    print("Quarantined", sample())
                else:
                    check((ROOT/"complete.json").is_file() and reader.recover() is None, "Incomplete")
                    usage = reconcile(reader)
                    data = dict(coverage(reader.reference), binding=pin, usage=usage)
                    admission = report(ST/"coverage.json", data)
                    print("Coverage", admission, data["total"], [v["valid"] for v in data["cycles"]])
                    if data["eligible"]:
                        evaluate(reader, pin, admission, data)
                    else:
                        print("Blocked by coverage. No economic evaluation.")
            finally:
                report(ST/(reader.run+".usage"), dict(initial=initial, minimum=low, growth=peak-initial[3]))
    finally:
        m.ctypes.windll.kernel32.CloseHandle(proc)


if __name__ == "__main__":
    if sys.argv[1:] == ["prepare"]:
        prepare()
    else:
        check(len(sys.argv) == 3 and sys.argv[1] in ("acquire", "qualify"), "Invocation")
        run(*sys.argv[1:])
