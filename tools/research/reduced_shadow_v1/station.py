"""Windows station. Manual invocation only. No platform launch or automatic daily grants."""
import ctypes
import json
import math
import os
from pathlib import Path
import subprocess
import sys
import threading
import time

from reduced_buy_v1.inference import MINUTE as M, digest, require, Unavailable
from . import campaign as c, custody_c1 as custody, inbox, flight, witness

RESTORE = "22111adb33e41c2ed4d19c98c92c0ff2686af70d17925b9c3af27598a3e656d1"


def utc():
    return time.time_ns() // 1_000_000


def plain(path):
    require(path.is_absolute() and path.resolve(strict=True) == path and
            all(not getattr(f.stat(), "st_file_attributes", 0) & 1024
                for f in [path, *path.parents]), "Indirect path")
    return path


def read(path):
    require(plain(path).is_file() and path.stat().st_nlink == 1, "Expected private file")
    return path.read_bytes()


def bound(path, pin):
    raw = read(path)
    require(digest(raw) == pin, "Pin mismatch")
    return json.loads(raw)


def reader(folder, plan):
    source, binary = folder/"ReducedShadow.java", folder/"ReducedShadow.jfx"
    require(read(source) == inbox.render(plan.day).encode("ascii"), "Wrong source")
    data = read(binary)
    size = int.from_bytes(data[60:64], "big")
    require(binary.stat().st_mtime_ns >= source.stat().st_mtime_ns
            and data[:4] == (3).to_bytes(4, "big") and data[64:64+size] == b"ReducedShadow"
            and int.from_bytes(data[64+size:68+size], "big") == len(data)-72-size > 0
            and data[-4:] == bytes(4), "JFX envelope")
    return digest(data)


def release(plan, grant, now):
    require(plan.start-570*M <= grant["at"] <= now < plan.start-30*M, "Dated preflight")
    require(grant["day"] == plan.day and grant["owner"] == flight.APPROVAL
            and grant["campaign"] == flight.ID and grant["package"] == flight.PACKAGE
            and grant["instrument"] == c.m.SYMBOL and grant["user"] == os.getlogin()
            and grant["candidate"] == c.m.MODEL_SHA256 and grant["census"] == c.CENSUS
            and grant["fullAccess"] is False and grant["orders"] is False
            and grant["feeUSD"] == 0 and grant["startCount"] == 1, "Consent mismatch")
    require(all(grant[k] is True for k in (*c.FLAGS, "restoreVerified", "privateRetention",
                "externalIndex", "separateVerifier", "noInterruption",
                "noObfuscation", "providerTerms", "currentRevocation")), "Unsigned guard")
    require(grant["amendment"] == custody.PIN and grant["independentBackup"] is False
            and grant["functionalCustody"] is True, "C1 required")
    require(math.isfinite(grant["clockBoundMs"]) and 0 < grant["clockBoundMs"] < M
            and now+grant["clockBoundMs"] < plan.start-30*M
            and grant["at"] <= grant["clockThrough"] and
            grant["clockThrough"] >= plan.last+2*M, "Clock evidence")


def custody_check(plans, roots, g):
    """C1 is bound to this campaign, these paths and an owner-controlled restore receipt."""
    require(tuple(plans) == custody.DATES and flight.ID == custody.CAMPAIGN
            and c.m.CANDIDATE == custody.MODEL, "C1 perimeter")
    c.m.pinned(c.DOC/"custody-C1-proposal.md", custody.PIN)
    require(roots == (custody.PRIMARY, custody.MIRROR)
            and all(plain(r).is_dir() for r in roots), "Custody roots")
    receipt = custody.INDEX/"restore.json"
    custody.monitor_rights(receipt)
    require(g["restorationPin"] == RESTORE, "C1 receipt changed")
    proof = bound(receipt, RESTORE)
    vault_names = {entry.name for entry in custody.VAULT.iterdir()}
    for name in (custody.DRILL, "restore-primary", "restore-mirror", "setup-access.json"):
        require(name in vault_names, "Custody proof missing")
        custody.denied(custody.VAULT/name, (2, 4, 16, 256, 0x10000, 0x40000, 0x80000))
    require(proof["campaign"] == flight.ID and proof["amendment"] == custody.PIN
            and proof["role"] == "MoneyWayOwner" and proof["action"] == "SyntheticRestore"
            and proof["physicalIndependence"] is False and proof["activation"] is False
            and proof["sources"] == ["primary", "mirror"]
            and proof["index"] == digest(custody.dump({})), "Restore proof")
    sample = custody.inspect_pair(tuple(root/custody.DRILL for root in roots), custody.DATES[0],
                                  c.GENESIS, proof["terminal"], synthetic=True)
    require("ledger.json" in sample and proof["files"] == {k:digest(v) for k,v in sample.items()},
            "Restore drift")
    index = {}
    for i in range(custody.DATES.index(g["day"])+1):
        file = custody.INDEX/f"{i:03}.json"
        custody.monitor_rights(file)
        raw = read(file)
        current = json.loads(raw)
        require(set(current) == set(custody.DATES[:i]) and
                all(current[k] == value for k, value in index.items()), "Index drift")
        index = current
    require(file == Path(g["index"]) and digest(raw) == g["indexPin"], "Index binding")
    require(all(day in vault_names for day, record in index.items() if record is not None),
            "Archive missing")
    return index


class Receiver(inbox.Inbox):
    """Real guarded inbox. No synthetic impersonation. Keep heartbeat off the transport thread."""
    synthetic = False

    def __init__(self, plan, parent, checks, uncertainty):
        self.plan, self.supervisor = plan, self
        self.path = parent / f"MWReduced-{plan.start}"
        self.checks, self.uncertainty = checks, uncertainty
        self.requested = set()
        self.stopped = threading.Event()
        self.failed = threading.Event()
        self.worker = None
        self.epoch, self.base = utc(), time.monotonic_ns()
        self.previous = self.epoch
        self.allowed = {"heartbeat", "start", "sent.tsq", "received.tsr"}
        self.allowed.update(f"{t}.pair" for t in plan.history+plan.opening+(plan.entry, plan.last))
        self.allowed.update(f"{t}.{side}.request" for t in plan.history for side in ("BID","ASK"))

    def now(self):
        current = utc()
        if abs(current-self.epoch-(time.monotonic_ns()-self.base)//1000000) > self.uncertainty:
            self.failed.set()
            raise Unavailable("ClockDiscontinuity")
        return current

    def health(self):
        if self.failed.is_set() or self.stopped.is_set():
            raise Unavailable("Interrupted")
        try:
            return self.checks()
        except (RuntimeError, OSError) as exc:
            self.failed.set()
            raise Unavailable("OperationalGuard") from exc

    def suspended(self, t):
        return self.failed.is_set() or (self.path/"halt").exists()

    def wait(self):
        self.failed.wait(.25)

    def pulse(self):
        beat = self.path/"heartbeat"
        require(beat.is_file() and not beat.is_symlink() and
                0 <= self.now()-beat.stat().st_mtime_ns//1000000 < 2500, "Pulse expired")

    def tick(self):
        c.admission(self.health())
        now = self.now()
        require(self.previous <= now < self.plan.last+2*M, "Clock expired")
        self.previous = now
        for f in self.path.iterdir():
            require(f.name in self.allowed and f.is_file() and not f.is_symlink()
                    and not getattr(f.stat(), "st_file_attributes", 0) & 1024 and f.stat().st_nlink == 1, "Mailbox interrupted")
        self.pulse()
        os.utime(self.path/"heartbeat", None)

    def beat(self):
        try:
            while not self.stopped.wait(.4):
                self.tick()
        except Exception:
            self.failed.set()
            self.halt()

    def halt(self):
        self.stopped.set()
        try:
            (self.path/"halt").touch(exist_ok=False)
        except FileExistsError:
            pass

    def arm(self):
        c.admission(self.health())
        require(self.plan.start-30*M <= self.now() < self.plan.start-self.uncertainty, "Outside context")
        self.path.mkdir(exist_ok=False)
        (self.path/"heartbeat").touch(exist_ok=False)
        self.worker = threading.Thread(target=self.beat, daemon=True)
        self.worker.start()
        print("Monitor listo. ReducedShadow de hoy, Local Run, un Start sin Full Access.", flush=True)

    def receive(self, t, deadline):
        try:
            result = super().receive(t, deadline)
            self.pulse()
            require(self.now()+self.uncertainty < deadline, "Uncertain receipt")
            return result
        except Exception:
            self.failed.set()
            raise

    def stop(self):
        if self.worker:
            self.halt()
            self.worker.join(timeout=3)
            require(not self.worker.is_alive(), "Shutdown")


def components():
    sys.path.insert(0, str(c.m.ROOT/"tools/market-data/jforex"))
    try:
        import monitor
        return monitor
    finally:
        sys.path.pop(0)


def previous_tip(plans, day, index):
    before = [key for key in plans if key < day]
    require(set(index) == set(before), "Missing custody index")
    tip = c.GENESIS
    for key in before:
        if index[key] is not None:
            tip = index[key]["terminal"]
            require(len(bytes.fromhex(tip)) == 32, "Prior terminal")
    return tip


def run(day, grant_path, grant_pin):
    plans = c.verify_package(flight.PACKAGE)
    require(day in plans, "Census")
    p = plans[day]
    require(p.start-570*M <= utc() < p.start-30*M, "Outside dated preflight")
    g = bound(grant_path, grant_pin)
    release(p, g, utc())
    base = Path(os.environ["LOCALAPPDATA"])
    home = base/"MoneyWay-Shadow-202701"
    prep = home/"preparation"
    require(g["consent"] == "eb2a9d0433a506d2eb8c204e44b30055b4a157e15afc3532da33bf50fcbb7a8e"
            and bound(prep/"conditional-consent.json", g["consent"])["ownerDecisionSHA256"]
            == flight.APPROVAL, "Consent evidence")
    evidence = read(grant_path.with_suffix(".evidence"))
    require(evidence and digest(evidence) == g["evidence"],
            "Missing external evidence")
    roots = home/"custody", Path(g["backup"])
    index = custody_check(plans, roots, g)
    folder = prep if day == next(iter(plans)) else home/day
    require(reader(folder, p) == g["jfx"], "Binary drift")
    if day == next(iter(plans)):
        require(g["jfx"] == "bfc5d8b285fe80a2945840d09048103a63549b844231871ef362048d4230e4f1",
                "First reader drift")
    trust = witness.trust(prep)
    require(not index or index.get(next(iter(plans))) is not None, "Missed first preflight")
    previous = previous_tip(plans, day, index)
    if index:
        flight.reconcile(roots, max(index), index, c.RFC3161(trust, None), utc())
    monitor = components()
    app = base/"Programs/JForex4"
    parent = plain(app/"Strategies/files")
    handle = monitor.identity(app)
    try:
        def checks():
            if (folder/"halt").exists() or not all(r.is_dir() for r in roots):
                raise Unavailable("Clearance withdrawn")
            disk, ram, margin, _ = monitor.resources(handle)
            flags = {k: g[k] for k in c.FLAGS}
            flags.update(disk=disk, ram=ram, headroom=margin)
            return flags

        zone = subprocess.check_output([str(Path(os.environ["SystemRoot"])/"System32/tzutil.exe"),
                                        "/g"], timeout=5, text=True)
        require(zone.strip() == "SA Pacific Standard Time", "Timezone")
        stream = Receiver(p, parent, checks, g["clockBoundMs"])
        release(p, g, stream.now())
        journal = c.Journal(roots, day, previous)
        c.admission(checks())
        journal.reserve()
        try:
            while stream.now() < p.start-30*M + g["clockBoundMs"]:
                c.admission(checks())
                require(not stream.path.exists() and not (folder/"halt").exists(), "Interrupted")
                time.sleep(.4)
            require(reader(folder, p) == g["jfx"] and bound(grant_path, grant_pin) == g
                    and custody_check(plans, roots, g) == index, "Preflight drift")
            return flight.collect(journal, p, stream, c.RFC3161(trust, witness.Exchange(stream)), grant_pin)
        finally:
            stream.stop()
    finally:
        ctypes.windll.kernel32.CloseHandle(handle)


if __name__ == "__main__":
    require(len(sys.argv) == 4, "Expected date, private grant file and external SHA-256")
    print(run(sys.argv[1], Path(sys.argv[2]), sys.argv[3]))
