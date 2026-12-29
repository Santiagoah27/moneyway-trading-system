"""Single technical exception for the quarantined sequence 67. No provider API in Python."""
import json
import msvcrt
import os
from pathlib import Path
import sys
import threading
import time

from prepare import HERE, INCIDENT, PIN, SOURCES, V3
import core67 as c
from core67 import check, digest, read, report

sys.path.insert(0, str(V3))
import pipeline as p
import verify as previous
from pipeline import BOX, ROOT, OLD, HOME, m

CASE = V3/"incident-067"
OUT = HERE/"recovery.json"
ARM = HERE/"arm.json"
JFX = HERE/"NQDirectionV3R.jfx"
RUN = "21cd9ec12cd8b88fc78dc644ec12ad7e"


def frozen(pin):
    p.verify(PIN)
    c.directory(HERE)
    raw = read(HERE/"freeze.json")
    check(digest(raw) == pin and Path(__file__).resolve() == HERE/"recover.py", "Wrong recovery freeze")
    check(json.loads(raw) == dict(previous=PIN, incident=INCIDENT, first=68, last=204,
          files={f: digest(read(HERE/f)) for f in SOURCES}), "Recovery drift")
    check(digest(read(V3/"verify.py")) == "d5846b713c684d34245ffc1c9637a88cc57fd664880ea57113f752f9bfe03f47",
          "Verification tool drift")
    check(digest(read(CASE/"incident.json")) == INCIDENT, "Incident drift")


def evidence():
    previous.first_expiry()
    previous.expired(previous.PARKED, BOX/(RUN+".prior"))
    incident = json.loads(read(CASE/"incident.json"))
    check(incident["run"] == RUN and incident["release"] == PIN and incident["plan"] == c.PLAN
          and c.marker(BOX/(RUN+".start")) == c.PLAN+" 8", "Incident scope")
    for name, h in incident["files"].items():
        directory = ROOT if name.endswith(".grant") else V3 if name.endswith((".usage", ".json")) else BOX
        check(digest(read(directory/name)) == h, "Changed incident marker")
    check(not any(os.path.lexists(BOX/f"67.{s}") for s in ("result", "ack"))
          and read(BOX/"67.part") == read(CASE/"67.part"), "Ambiguous local recovery")
    return incident


def dependencies(times, days):
    affected = set()
    prior = None
    for day, i, t, n in days:
        if not n:
            continue
        opening = any(t <= x < t+30 for x in times)
        if i >= 0 and (opening or prior or t+n-1 in times):
            affected.add(day)
        prior = opening
    return sorted(affected)


def copy_once(path, data):
    if not path.exists():
        c.write(path, data)
    check(read(path) == data, "Custody mismatch")


class Archive(c.Custody):
    def local(self, q, grant, incident):
        check(q.seq == 67 and q.side == "BID" and self.previous == incident["previous"]
              and grant["previous"] == self.previous and grant["binding"] == PIN and grant["run"] == RUN
              and grant["request"] == q.request(RUN) == c.marker(BOX/"67.ok")
              == c.marker(BOX/(RUN+".67.request")), "67 link")
        req, stamp = c.marker(BOX/"67.sent").rsplit(" ", 1)
        check(req == grant["request"] and -500 <= int(stamp)-grant["atMs"] < 2500
              and -500 <= int(stamp)-(BOX/"67.ok").stat().st_mtime_ns//1000000 < 2500, "67 permit")
        sha = incident["files"]["67.part"]
        self.bids, stats = c.inspect(CASE/"67.part", q, sha, self.reference)
        times = stats["zeroMovingUtcMs"]
        check(times == [c.stamp(t) for t in incident["anomalies"]] and len(times) == 17
              and not dependencies({(x-c.FIRST)//c.MINUTE for x in times}, self.reference.days),
              "Unknown or dependent anomaly")
        sealed, pending = ROOT/"34.sealed", ROOT/"34.pending"
        check(not (sealed.exists() and pending.exists()), "Duplicate 34")
        target = sealed if sealed.exists() else pending
        if not target.exists():
            check(not (ROOT/"68.grant").exists(), "Missing recovered Bid")
            target.mkdir()
        c.directory(target)
        recovery = dict(kind="LocalRecoveryV3", incident=INCIDENT, freeze=self.freeze,
                        sequence=67, side=q.side, grant=grant, sentMs=int(stamp), sha256=sha,
                        originalResult=False, originalAck=False, source="preserved 67.part",
                        providerReceiptHash=None, receivedMs=None, affectedDependencies=[],
                        firstOpenUtcMs=q.first, lastOpenUtcMs=q.last, rows=q.count, **stats)
        if sealed.exists() or (ROOT/"68.grant").exists():
            check(all(f.is_file() for f in (OUT, target/"BID.json", target/"BID.csv")), "Recovery lost")
        self.previous = report(OUT, recovery)
        copy_once(target/"BID.csv", read(CASE/"67.part"))
        copy_once(target/"BID.json", read(OUT))
        return sha

    def consume(self, q):
        n = q.seq
        grant = json.loads(read(ROOT/f"{n}.grant"))
        m.guard(grant["reserve"], n in (1, 8, 68))
        if n == 67:
            return self.local(q, grant, evidence())
        if 8 <= n <= 66:
            check(grant["run"] == RUN, "V3 run")
        if n > 67:
            check(grant["run"] == self.run, "Recovery run")
        binding = self.binding
        try:
            if n <= 66:
                self.binding = p.V2 if n <= 7 else PIN
                check((ROOT/f"{(n+1)//2:02}.sealed/pair.json").is_file()
                      and not (BOX/f"{n}.part").exists(), "Original pair changed")
            value = super().consume(q)
        finally:
            self.binding = binding
        if n <= 66 or self.replay:
            check(c.marker(BOX/f"{n}.ack") == grant["run"]+" "+value, "Missing acknowledgement")
        return value


def archive(sample, binding, pin, replay=False):
    reader = Archive(BOX, ROOT, c.schedule(OLD/"proposed-blocks.tsv"), p.Masks(), sample, binding)
    reader.freeze, reader.replay = pin, replay
    return reader


def preflight(pin):
    m.guard(m.resources(), True)
    frozen(pin)
    check(not ARM.exists() and not (ROOT/"68.grant").exists(), "Do not retry")
    reader = archive(m.resources, PIN, pin)
    check(reader.recover() == 68 and reader.previous == digest(read(OUT)), "Resume mismatch")
    print("RECOVERED 67", reader.previous, "NEXT 68", m.resources())


def jfx():
    data = read(JFX)
    size = int.from_bytes(data[60:64], "big")
    check(JFX.stat().st_mtime_ns >= (HERE/"NQDirectionV3R.java").stat().st_mtime_ns
          and data[:4] == bytes([0, 0, 0, 3]) and data[64:64+size] == b"NQDirectionV3R"
          and int.from_bytes(data[64+size:68+size], "big") == len(data)-72-size
          and data[-4:] == bytes(4), "JFX envelope")
    return digest(data)


def announce(run, done):
    while not done.wait(.15):
        try:
            if (BOX/(run+".start")).exists():
                print("Inicio recibido. No repitas Start.")
                return
            if (BOX/"ready").is_file() and c.marker(BOX/"ready") == f"{c.PLAN} {run} 68" and (
                    -500 <= c.now()-(BOX/"ready").stat().st_mtime_ns//1000000 < 2500):
                print("MONITOR LISTO. NQDirectionV3R en JForex4 Demo. Local Run > Start UNA vez ahora.")
                print("Sin Full Access. No cierres la consola. Vigencia 20 minutos.")
                return
        except FileNotFoundError:
            continue


def acquire(pin, sample):
    frozen(pin)
    check(not ARM.exists() and not (ROOT/"68.grant").exists(), "Attempt exists")
    binary = jfx()
    recovery = digest(read(OUT))
    proof = digest(read(HERE/"synthetic.json"))
    check(json.loads(read(HERE/"synthetic.json")) == dict(freeze=pin, tests="passed"), "Missing tests")
    reader = archive(sample, None, pin)
    ready = threading.Event()
    thread = threading.Thread(target=announce, args=(reader.run, ready), daemon=True)

    def guard(first):
        frozen(pin)
        c.directory(ROOT)
        check(jfx() == binary and digest(read(OUT)) == recovery, "Release drift")
        reserve = sample()
        m.guard(reserve, first)
        if not ARM.exists():
            check(first and reader.previous == recovery, "Unverified 67")
            reader.binding = report(ARM, dict(run=reader.run, atMs=c.now(), freeze=pin, jfx=binary,
                                    recovery=recovery, proof=proof, first=68, last=204, reserve=reserve))
            thread.start()
        check(reader.binding == digest(read(ARM)), "Binding drift")

    try:
        reader.supervise(guard)
    finally:
        ready.set()
        if thread.ident is not None:
            thread.join()
    print("Acquisition complete. Reconciling custody.")


def qualify(pin, sample):
    frozen(pin)
    m.guard(sample(), True)
    arm = json.loads(read(ARM))
    run = arm["run"]
    check(arm["freeze"] == pin and jfx() == arm["jfx"] and arm["recovery"] == digest(read(OUT))
          and arm["proof"] == digest(read(HERE/"synthetic.json"))
          and c.marker(BOX/(run+".start")) == c.PLAN+" 68" and c.marker(BOX/(run+".complete")) == c.PLAN
          and not any((BOX/(run+s)).exists() for s in (".halt", ".error"))
          and (ROOT/"complete.json").is_file(), "Unconfirmed completion")
    check({f.stem for f in BOX.glob("*.sent")} == {str(i) for i in range(1, 205)}
          and [x.name for x in BOX.glob("*.part")] == ["67.part"]
          and not list(ROOT.glob("*.pending")), "Unexpected markers")
    reader = archive(sample, digest(read(ARM)), pin, True)
    reader.run = run
    check(reader.recover() is None, "Incomplete replay")
    counts = p.coverage(reader.reference)
    stats = {}
    for q in reader.queries:
        rec = json.loads(read(ROOT/f"{(q.seq+1)//2:02}.sealed"/(q.side+".json")))
        if rec.get("zeroMovingUtcMs"):
            stats[q.seq] = rec["zeroMovingUtcMs"]
    data = dict(counts, binding=reader.binding, recovery=arm["recovery"], unknownMoving=stats)
    admission = report(V3/"coverage.json", data)
    print("Coverage", admission, data["total"], [v["valid"] for v in data["cycles"]])
    if data["eligible"]:
        m.guard(sample(), True)
        p.evaluate(reader, PIN, admission, data)
        check(read(V3/"pass-1.json") == read(V3/"pass-2.json"), "Reproduction drift")
    else:
        check(not list(V3.glob("pass-*")), "Unexpected exposure")
        print("Coverage blocked. No economics.")
    print("FIN VERIFICADO. Conserva la consola y avisa a Codex.")


def main(mode, pin):
    with (V3/"monitor.lock").open("r+b") as lock:
        msvcrt.locking(lock.fileno(), msvcrt.LK_NBLCK, 1)
        if mode == "recover":
            preflight(pin)
            return
        proc = m.identity(HOME)
        try:
            initial = m.resources(proc)
            m.guard(initial, True)
            minimum = initial[:3]
            peak = initial[3]

            def sample():
                nonlocal peak
                values = m.resources(proc, initial[3])
                minimum[:] = map(min, minimum, values[:3])
                peak = max(peak, values[3])
                return values

            try:
                if mode == "start":
                    acquire(pin, sample)
                qualify(pin, sample)
            finally:
                report(HERE/f"{mode}-{time.time_ns()}.usage", dict(initial=initial, minimum=minimum,
                       growth=peak-initial[3]))
        finally:
            m.ctypes.windll.kernel32.CloseHandle(proc)


if __name__ == "__main__":
    check(len(sys.argv) == 3 and sys.argv[1] in ("recover", "start", "qualify"), "Invocation")
    main(*sys.argv[1:])
