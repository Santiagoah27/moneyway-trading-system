"""Only disposable roots, generated quotes and a fake HTTPS connection."""
from pathlib import Path
from datetime import datetime, timezone
import tempfile
import unittest
from unittest.mock import patch

from test_reduced_shadow import DAY, INDEX, Stream, Witness, M, m, c
from reduced_shadow_v1 import flight as f, station as s, witness
from reduced_shadow_v1 import archive, custody_c1 as c1

P = INDEX[DAY]
GRANT = "a"*64


class FlightTest(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name).resolve()
        self.roots = self.root/"a", self.root/"b"
        self.j = c.Journal(self.roots, DAY, c.GENESIS)
        self.j.reserve()
        self.stream = Stream()
        self.stream.arm = lambda: None
        self.signer = Witness(self.stream)

    def collect(self):
        end = f.collect(self.j, P, self.stream, self.signer, GRANT)
        self.seal = dict(terminal=end, interrupted=False, grant=GRANT)

    def verify(self, now=P.last+M):
        return f.reconcile(self.roots, DAY, {DAY:self.seal}, self.signer, now)["daily"][0]

    def test_buy_and_restore(self):
        self.collect()
        self.assertRaises(m.IntegrityError, self.verify, P.last+M-1)
        self.assertAlmostEqual(self.verify()["policyBp"], 298)
        self.assertEqual(len(self.stream.calls), 42)
        self.assertRaises(m.IntegrityError, self.j.reserve)
        first, second = self.j.paths
        first.rename(first.with_name("isolated"))
        self.assertRaises(OSError, self.verify)
        first.mkdir()
        for file in second.iterdir():
            (first/file.name).write_bytes(file.read_bytes())
        self.assertAlmostEqual(self.verify()["policyBp"], 298)
        (first/"start.json").write_bytes(b"{}")
        self.assertRaises(m.IntegrityError, self.verify)

    def test_abstention(self):
        self.stream.buy = False
        self.collect()
        result = self.verify()
        self.assertEqual(result["decision"], "ABSTAIN")
        self.assertIsNotNone(result["controlBp"])
        self.assertEqual(result["policyBp"], 0)

    def test_invalid_time_is_unknown(self):
        self.signer.offset = 59900
        self.collect()
        self.assertIsNone(self.verify()["policyBp"])
        self.assertEqual(len(self.stream.calls), 40)

    def test_uncertain_final_verification(self):
        self.stream.uncertainty = 50
        issue = self.signer.issue
        def delayed(commitment):
            token = issue(commitment)
            self.stream.t = P.entry-40
            return token
        self.signer.issue = delayed
        self.collect()
        self.assertIsNone(self.verify()["decision"])

    def test_disconnect_after_entry(self):
        self.stream.missing.add(P.last)
        self.collect()
        self.assertEqual(self.verify()["status"], "Censored")
        self.assertIsNone(self.verify()["controlBp"])

    def test_interrupted_prefix(self):
        append = self.j.append
        def crash(key, data):
            if key == "entry":
                raise InterruptedError()
            append(key, data)
        self.j.append = crash
        self.assertRaises(InterruptedError, self.collect)
        self.seal = dict(terminal=self.j.previous, interrupted=True, grant=GRANT)
        self.assertEqual(self.verify()["status"], "EntryUnknown")
        self.seal["terminal"] = c.GENESIS
        self.assertRaises(m.IntegrityError, self.verify)
        self.assertRaises(m.IntegrityError, self.j.reserve)

    def test_interrupted_before_accept(self):
        self.signer.issue = lambda _: (_ for _ in ()).throw(TimeoutError())
        self.collect()
        self.assertEqual(self.verify()["status"], "ND")
        self.assertIsNone(self.verify()["decision"])
        self.assertRaises(m.IntegrityError, s.previous_tip, INDEX, "2027-01-05", {})

    def test_unapproved_roots_and_reused_grant_fail(self):
        self.assertRaises(m.IntegrityError, s.custody_check, INDEX, self.roots, {})
        g = dict.fromkeys(c.FLAGS, True)
        g.update(day=DAY, at=P.start-45*M, user="tester", clockBoundMs=50, clockThrough=P.last+2*M,
                 owner=f.APPROVAL, campaign=f.ID, package=f.PACKAGE, fullAccess=False, orders=False,
                 instrument=m.SYMBOL, candidate=m.MODEL_SHA256, census=c.CENSUS, feeUSD=0, startCount=1,
                 restoreVerified=True, privateRetention=True, independentBackup=False, externalIndex=True,
                 functionalCustody=True, amendment=s.custody.PIN,
                 separateVerifier=True, noInterruption=True, noObfuscation=True, providerTerms=True,
                 currentRevocation=True)
        with patch.object(s.os, "getlogin", return_value="tester"):
            s.release(P, g, g["at"])
            self.assertRaises(m.IntegrityError, s.release, P, g, P.start-30*M)
            for key in ("functionalCustody", "ntp", "restoreVerified", "externalIndex", "subscription"):
                self.assertRaises(m.IntegrityError, s.release, P, dict(g, **{key:False}), g["at"])
            for invalid in (dict(independentBackup=True), dict(amendment="0"*64)):
                self.assertRaises(m.IntegrityError, s.release, P, dict(g, **invalid), g["at"])

    def test_reader_envelope(self):
        source = self.root/"ReducedShadow.java"
        source.write_bytes(s.inbox.render(DAY).encode("ascii"))
        name = b"ReducedShadow"
        parts = ((3).to_bytes(4, "big"), bytes(56), len(name).to_bytes(4, "big"), name,
                 (1).to_bytes(4, "big"), b"x", bytes(4))
        raw = b"".join(parts)
        target = source.with_suffix(".jfx")
        target.write_bytes(raw)
        self.assertEqual(s.reader(self.root, P), m.digest(raw))
        self.assertRaises(m.IntegrityError, s.reader, self.root, INDEX["2027-01-05"])
        target.write_bytes(raw[:-1])
        self.assertRaises(m.IntegrityError, s.reader, self.root, P)

    def test_no_retry_even_on_redirect(self):
        self.stream.t = P.entry-M+1000
        self.stream.path, self.stream.plan = self.root, P
        transport = witness.Exchange(self.stream)
        with patch.object(witness.http.client, "HTTPSConnection") as client:
            resp = client.return_value.getresponse.return_value
            resp.status = 302
            resp.read.return_value = b"untrusted"
            for _ in range(2):
                self.assertRaises(m.IntegrityError, transport, b"test")
            client.return_value.request.assert_called_once()
            self.assertEqual((self.root/"received.tsr").read_bytes(), b"untrusted")

    def test_heartbeat_and_mailbox(self):
        stream = s.Receiver(P, self.root, self.stream.health, 100)
        stream.path.mkdir()
        beat = stream.path/"heartbeat"
        beat.touch()
        s.os.utime(beat, ns=(P.start*1000000, P.start*1000000))
        stream.now = lambda: P.start
        stream.previous = P.start
        stream.tick()
        (stream.path/"halt").touch()
        self.assertRaises(m.IntegrityError, stream.tick)
        self.assertRaises(m.Unavailable, stream.receive, P.history[0], P.start)
        self.assertTrue(stream.failed.is_set())
        self.assertRaises(m.Unavailable, stream.health)

    def test_preflight_not_during_market(self):
        for at in (P.start-570*M-1, P.start-30*M, P.start):
            with patch.object(s, "utc", return_value=at), patch.object(s, "bound") as read:
                self.assertRaisesRegex(m.IntegrityError, "Outside dated preflight",
                                       s.run, DAY, self.root/"unused", GRANT)
                read.assert_not_called()
        stream = s.Receiver(P, self.root, self.stream.health, 100)
        stream.now = lambda: P.start
        self.assertRaises(m.IntegrityError, stream.arm)
        self.assertFalse(stream.path.exists())

    def test_bilateral_inbox_to_release(self):
        fake = self.stream
        wire = s.Receiver(P, self.root, fake.health, 10)
        wire.now = fake.now
        wire.path.mkdir()
        wire.arm = lambda: (wire.path/"start").write_bytes(b"USATECH.IDX/USD\n")
        wire.pulse = lambda: None
        receive = wire.receive
        def populate(t, deadline):
            pair = fake.receive(t, deadline)
            if t in P.history:
                for side in ("BID", "ASK"):
                    (wire.path/f"{t}.{side}.request").write_text(str(fake.now()))
            cells = (t, fake.now(), fake.now(), *pair[0].ohlcv, *pair[1].ohlcv)
            (wire.path/f"{t}.pair").write_text(",".join(map(str, cells))+"\n")
            return receive(t, deadline)
        wire.receive = populate
        self.stream = wire
        self.collect()
        self.assertEqual(len(wire.requested), 42)
        self.assertEqual(len(list(wire.path.glob("*.request"))), 20)
        self.assertAlmostEqual(self.verify()["policyBp"], 298)

    def test_archive_is_separate_and_after_close_only(self):
        self.collect()
        vault, indices = self.root/"vault", self.root/"index"
        vault.mkdir()
        indices.mkdir()
        original = c1.dump({})
        c1.write(indices/"000.json", original)
        with (patch.multiple(c1, ROOT=self.root, PRIMARY=self.roots[0], MIRROR=self.roots[1],
                             VAULT=vault, INDEX=indices),
              patch.object(c1, "role") as role, patch.object(c1, "owner", return_value="owner"),
              patch.object(c1, "sid", return_value="owner"),
              patch.object(archive, "datetime") as clock):
            args = DAY, c1.sha(original), GRANT, self.seal["terminal"]
            clock.now.return_value = datetime.fromtimestamp(P.last/1000, timezone.utc)
            self.assertRaises(m.IntegrityError, archive.archive, *args)
            clock.now.return_value = datetime.fromtimestamp((P.last+M)/1000, timezone.utc)
            self.assertRaises(m.IntegrityError, archive.archive, DAY, GRANT, GRANT, GRANT)
            self.assertRaises(ValueError, archive.archive, DAY, args[1], GRANT, GRANT)
            digest = archive.archive(*args)
            role.assert_called_with("MoneyWayOwner")
            self.assertEqual(s.bound(indices/"001.json", digest), {DAY:self.seal})
            self.assertEqual(c1.read(indices/"000.json"), original)
            self.assertEqual(c1.read(vault/DAY/"ledger.json"), c1.read(self.j.paths[0]/"ledger.json"))
            self.assertRaises(FileExistsError, archive.archive, *args)

    def test_mismatched_or_hidden_custody_files(self):
        self.collect()
        args = self.roots, DAY, c1.ZERO, self.seal["terminal"]
        self.assertRaises(ValueError, c1.inspect_pair, *args, synthetic=True)
        for path in self.j.paths:
            (path/"unexpected").write_bytes(b"x")
        self.assertRaises(ValueError, c1.inspect_pair, *args)
        self.assertRaises(m.IntegrityError, self.verify)

    def test_monitor_cannot_enable_itself(self):
        if s.os.name != "nt":
            self.skipTest("Windows discretionary access")
        writable = self.root/"fake-index"
        writable.write_bytes(b"{}")
        for mask in (2, 4, 0x10000, 0x40000):
            self.assertRaises(ValueError, c1.denied, writable, (mask,))
