"""Only generated events, test certificates and API proxies. No real session."""
from datetime import datetime, timezone
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/research"))
from reduced_buy_v1 import inference as m
from reduced_buy_v1.inference import MINUTE as M, digest
from reduced_shadow_v1 import campaign as c, inbox, ledger, timestamp as tsa

PIN = (c.DOC / "approval.sha256").read_text().split()[0]
DAY = "2027-01-04"
INDEX = c.plans()


class Stream:
    synthetic = True

    def __init__(self, day=DAY, buy=True, end=103.):
        self.p = INDEX[day]
        self.t = self.p.start - M
        self.buy, self.end = buy, end
        self.missing = set()
        self.halts = set()
        self.flags = dict.fromkeys(c.FLAGS, True)
        self.flags.update(disk=10 << 30, ram=3 << 30, headroom=6 << 30)
        self.calls = []
        self.late = False

    def now(self):
        return self.t

    def health(self):
        return dict(self.flags)

    def suspended(self, t):
        return t in self.halts

    def receive(self, t, deadline):
        self.calls.append(t)
        if t in self.missing:
            self.t = deadline
            raise TimeoutError()
        if t >= self.p.start:
            self.t = t+M+300
        if self.late:
            self.t = deadline
        price = self.end if t == self.p.last else 101. if self.buy and t == self.p.opening[-1] else 100.
        values = [price-0.01]*4 + [1] + [price+0.01]*4 + [1]
        return c.decode(",".join(map(str, (t, self.t, self.t, *values))).encode(), t)


class Witness:
    def __init__(self, stream):
        self.stream = stream
        self.offset = 2000

    def issue(self, data):
        self.stream.t += 3000
        return dict(imprint=digest(data), issued=self.stream.p.entry-M+self.offset)

    def verify(self, data, token):
        m.require(token["imprint"] == digest(data), "Witness mismatch")
        return token["issued"]-500, token["issued"]+501


class Pilot(unittest.TestCase):
    def setUp(self):
        d = tempfile.TemporaryDirectory()
        self.addCleanup(d.cleanup)
        self.base = Path(d.name)

    def roots(self, name="proof"):
        return self.base/name/"first", self.base/name/"backup"

    def simulate(self, stream, name="proof", witness=None, prev=c.GENESIS):
        w = witness or Witness(stream)
        roots = self.roots(name)
        terminal = c.rehearse(roots, stream.p.day, prev, PIN, stream, w)
        args = (roots, stream.p.day, prev, terminal, PIN, w)
        return c.replay(*args), args

    def test_scope_and_clocks(self):
        self.assertEqual(len(c.verify_package(PIN)), 19)
        self.assertRaises(m.IntegrityError, c.verify_package, "0"*64)
        self.assertNotIn("2027-01-18", INDEX)
        self.assertEqual(INDEX[DAY].history[0], m.cash_open("2026-12-24"))
        self.assertEqual(INDEX[DAY].entry, INDEX[DAY].start+31*M)
        self.assertEqual(INDEX[DAY].last, INDEX[DAY].start+389*M)
        for day, hour in (("2024-03-08",14), ("2024-03-11",13),
                          ("2024-11-01",13), ("2024-11-04",14)):
            self.assertEqual(datetime.fromtimestamp(m.cash_open(day)/1000, timezone.utc).hour, hour)
        self.assertRaises(KeyError, inbox.render, "2027-01-18")

    def test_controls_and_money(self):
        stream = Stream()
        r, args = self.simulate(stream)
        self.assertEqual(r["decision"], "BUY")
        self.assertEqual(r["status"], "Resolved")
        self.assertEqual(len(set(stream.calls)), 42)
        self.assertAlmostEqual(r["policyBp"], 298.)
        self.assertAlmostEqual(r["illustrativeUSD"], 298.)
        self.assertAlmostEqual(r["crossingBp"], 2.)
        self.assertEqual(r["pairedBp"], 0.)
        self.assertEqual(c.replay(*args), r)
        self.assertRaises(m.IntegrityError, self.simulate, Stream())

    def test_abstain_measures_endpoints_and_unknown_control(self):
        for price in (95., 105., None):
            s = Stream(buy=False, end=price)
            if price is None:
                s.missing.add(s.p.last)
            r, _ = self.simulate(s, str(price))
            self.assertEqual(r["status"], "ABSTAIN")
            self.assertEqual(s.calls[-2:], [s.p.entry, s.p.last])
            self.assertEqual(r["policyBp"], 0.)
            self.assertIsNone(r["virtualEntry"])
            if price is None:
                self.assertIsNone(r["pairedBp"])
            else:
                self.assertAlmostEqual(r["pairedBp"], 100*(100.02-price))

    def test_missing_and_censored(self):
        for pos, status in (("history","ND"), ("opening","ND"), ("entry","EntryUnknown"),
                            ("last","Censored")):
            s = Stream()
            value = getattr(s.p, pos)
            s.missing.add(value[0] if isinstance(value, tuple) else value)
            r, _ = self.simulate(s, pos)
            self.assertEqual(r["status"], status)
            self.assertIsNone(r["policyBp"])
            self.assertIsNone(r["controlBp"])
            self.assertEqual(r["decision"], None if status == "ND" else "BUY")

    def test_preflight_stops_before_reads(self):
        for flag in (*c.FLAGS, "disk", "ram", "headroom"):
            s = Stream()
            s.flags[flag] = False
            self.assertRaises(m.Unavailable, self.simulate, s)
            self.assertFalse(s.calls)
        s = Stream()
        s.synthetic = False
        self.assertRaises(m.IntegrityError, self.simulate, s)
        s.synthetic = True
        s.t = s.p.start
        self.assertRaises(m.IntegrityError, self.simulate, s)
        self.assertFalse(s.calls)

    def test_halt_late_and_disconnect(self):
        for mode in ("halt", "late", "disconnect"):
            s = Stream()
            if mode == "halt":
                s.halts.add(s.p.opening[2])
            elif mode == "late":
                s.late = True
            else:
                receive = s.receive
                def cancel(t, deadline):
                    s.flags["connected"] = False
                    return receive(t, deadline)
                s.receive = cancel
            r, _ = self.simulate(s, mode)
            self.assertEqual(r["status"], "ND")
            self.assertTrue(r["incidents"])
            self.assertNotIn(s.p.entry, s.calls)

    def test_external_window_and_clock(self):
        p = INDEX[DAY]
        for i, offset in enumerate((0, 59500)):
            s = Stream()
            w = Witness(s)
            w.offset = offset
            r, _ = self.simulate(s, str(i), w)
            self.assertEqual(r["status"], "ND")
        self.assertRaises(m.IntegrityError, c.verify_time, p, p.entry-M,
                          (p.entry-2000, p.entry-1), p.entry)

    def test_post_decision_interruption_preserves_decision(self):
        s = Stream()
        original = s.receive
        def disconnect(t, deadline):
            if t == s.p.entry:
                s.flags["connected"] = False
            return original(t, deadline)
        s.receive = disconnect
        row, _ = self.simulate(s)
        self.assertEqual((row["decision"], row["status"]), ("BUY", "EntryUnknown"))
        self.assertIsNone(row["policyBp"])
        self.assertNotIn(s.p.last, s.calls)

    def test_missing_day_is_unknown(self):
        day = ledger.report([], INDEX, DAY)
        self.assertEqual(day["cumulative"]["policy"]["unknown"], 1)
        self.assertIsNone(day["cumulative"]["policy"]["sumBp"])
        self.assertIsNone(day["cumulative"]["pairedSumBp"])

    def test_replay_alterations(self):
        r, args = self.simulate(Stream())
        self.assertRaises(m.IntegrityError, c.replay, *args[:3], "0"*64, *args[4:])
        a = args[0][0]/m.CANDIDATE/DAY/"prediction.json"
        a.write_bytes(a.read_bytes()+b" ")
        self.assertRaises(m.IntegrityError, c.replay, *args)

    def test_restart_never_reissues(self):
        class PowerLoss(BaseException):
            pass
        original = c.Journal.append
        for stage, expected in (("receipt","ND"), ("accepted","EntryUnknown"), ("entry","Censored")):
            pins = []
            def crash(j, event, body):
                original(j, event, body)
                if event == stage:
                    pins.append(j.previous)
                    raise PowerLoss()
            s = Stream()
            with patch.object(c.Journal, "append", crash):
                self.assertRaises(PowerLoss, self.simulate, s, stage)
            args = (self.roots(stage), DAY, c.GENESIS, pins[0], PIN, Witness(s))
            self.assertEqual(c.replay(*args, interrupted=True)["status"], expected)
            self.assertRaises(m.IntegrityError, self.simulate, Stream(), stage)

    def test_daily_chain_and_month(self):
        previous, rows = c.GENESIS, []
        for i, day in enumerate(list(INDEX)[:4]):
            row, args = self.simulate(Stream(day, i<2, (103.,99.,98.,101.)[i]), prev=previous)
            if i:
                self.assertRaises(m.IntegrityError, c.replay, *args[:2], c.GENESIS, *args[3:])
            previous = args[3]
            rows.append(row)
        report = ledger.report(rows, INDEX, "2027-01-08")
        a = report["months"]["2027-01"]
        self.assertEqual(a, report["cumulative"])
        self.assertEqual((a["planned"], a["elapsed"], a["observed"], a["remaining"]), (19,5,4,14))
        self.assertEqual(a["abstentions"], 2)
        self.assertAlmostEqual(a["avoidedLossBp"], 202.)
        self.assertAlmostEqual(a["forgoneGainBp"], 98.)
        self.assertAlmostEqual(a["pairedSumBp"], 104.)
        self.assertAlmostEqual(a["savedCrossingBp"], 4.)
        x = a["policy"]
        self.assertAlmostEqual(x["drawdownBp"], 102.)
        self.assertAlmostEqual(x["profitFactor"], 298/102)
        self.assertAlmostEqual(x["perSessionBp"], 49.)
        self.assertAlmostEqual(x["perTradeBp"], 98.)
        self.assertAlmostEqual(x["stressBp"]["2"], 192.)
        self.assertEqual(x["coverage"], .8)
        self.assertTrue(x["partial"])
        self.assertRaises(m.IntegrityError, ledger.report, rows+rows, INDEX, "2027-01-08")

    def test_no_ambient_order_or_network_interface(self):
        for p in Path(c.__file__).parent.iterdir():
            if p.is_file() and p.name.endswith((".py", ".java.in")):
                for item in ("submitOrder", "getOrders(", "import socket", "import requests",
                             "import urllib", "MetaTrader", "RidgeDec31", "setSubscribedInstruments"):
                    self.assertNotIn(item, p.read_text(encoding="utf8"))

    def test_whole_month_release(self):
        terminals, prior, seen = {}, c.GENESIS, set()
        for i, day in enumerate(INDEX):
            s = Stream(day, i % 2 == 0)
            w = Witness(s)
            prior = c.rehearse(self.roots(), day, prior, PIN, s, w)
            terminals[day] = (prior, False)
            seen.update(s.calls)
            self.assertEqual(len(s.calls), 42)
        self.assertEqual(len(seen), 711)
        report = c.reconcile(self.roots(), terminals, PIN, w, day)
        self.assertEqual(report["cumulative"]["policy"]["resolved"], 10)
        self.assertEqual(report["cumulative"]["alwaysBuy"]["resolved"], 19)
        self.assertEqual(report["cumulative"]["paired"], 19)
        del terminals[DAY]
        self.assertRaisesRegex(m.IntegrityError, "Undeclared", c.reconcile,
                               self.roots(), terminals, PIN, w, day)

    @unittest.skipUnless(os.getenv("MW_SHADOW_OFFLINE")=="1", "local offline SDK")
    def test_java_boundary_to_ledger(self):
        base = Path(os.environ["LOCALAPPDATA"]) / "Programs/JForex4"
        java = base / "jre/bin/java.exe"
        jars = base / "libs/demo/4.9.16"
        api = jars / "jforex-api-4.9.8.jar"
        flags = [str(java), "-Xmx128m", "-XX:ActiveProcessorCount=1"]
        source = self.base/"ReducedShadow.java"
        source.write_text(inbox.render(DAY), encoding="ascii")
        subprocess.run([*flags,"-jar",str(jars/"ecj-3.20.0.1d.jar"),"-1.8","-proc:none","-nowarn",
                        "-encoding","UTF-8","-classpath",str(api),"-d",str(self.base),str(source),
                        str(ROOT/"tests/tools/ReducedShadowOffline.java")],check=True,timeout=35)
        subprocess.run([*flags,"-classpath",str(self.base)+os.pathsep+str(api),
                        "ReducedShadowOffline",str(self.base),str(INDEX[DAY].start)],
                       check=True,timeout=20)
        s = Stream()
        s.pulse = lambda: None
        io = inbox.Inbox(DAY, self.base, s)
        original = io.receive
        def advance(t, deadline):
            if t >= s.p.start:
                s.t = t+M+300
            return original(t, deadline)
        io.receive = advance
        w = Witness(s)
        pin = c.rehearse(self.roots(), DAY, c.GENESIS, PIN, io, w)
        row = c.replay(self.roots(), DAY, c.GENESIS, pin, PIN, w)
        self.assertEqual(len(io.requested), 42)
        self.assertEqual(row["decision"], "ABSTAIN")
        self.assertAlmostEqual(row["controlBp"], -2.)
        self.assertRaises(m.IntegrityError, io.receive, s.p.entry, s.p.entry+2*M)

    @unittest.skipUnless(os.getenv("MW_SHADOW_OFFLINE")=="1", "local OpenSSL")
    def test_offline_signed_timestamp(self):
        local_tsa(self)


def local_tsa(test):
    """An ephemeral local CA and signer. No system trust store, network or saved keys."""
    openssl=Path('C:/Program Files/Git/usr/bin/openssl.exe')
    with tempfile.TemporaryDirectory() as tmp:
        d=Path(tmp)
        def run(*args):
            out=subprocess.run([str(openssl),*args],cwd=d,capture_output=True)
            if out.returncode: raise ValueError(out.stderr.decode())
        (d/'config').write_text("""[req]
distinguished_name=dn
[dn]
[sign]
basicConstraints=critical,CA:false
keyUsage=critical,digitalSignature
extendedKeyUsage=critical,timeStamping
[tsa]
default_tsa=lab
[lab]
serial=serial
signer_cert=signer.crt
signer_key=signer.key
signer_digest=sha256
certs=root.crt
default_policy=1.2.3.4.1
digests=sha512
accuracy=millisecs:500
clock_precision_digits=3
ordering=no
tsa_name=yes
ess_cert_id_chain=no
ess_cert_id_alg=sha256
""")
        (d/'serial').write_text("01\n")
        flags=("req","-config","config","-new","-newkey","rsa:2048","-nodes")
        run(*flags,"-x509","-days","1","-addext","basicConstraints=critical,CA:TRUE",
            "-subj","/CN=TestRoot","-keyout","root.key","-out","root.crt")
        run(*flags,"-subj","/CN=Lab","-keyout","signer.key","-out","signer.csr")
        run("x509","-req","-in","signer.csr","-CA","root.crt","-CAkey","root.key",
            "-CAcreateserial","-days","1","-extfile","config","-extensions","sign",
            "-out","signer.crt")
        ca=(d/'root.crt').read_bytes()
        signer=(d/'signer.crt').read_bytes()
        trust=tsa.Trust(openssl,digest(openssl.read_bytes()),ca,digest(ca),signer,digest(signer))
        payload=os.urandom(64)
        query=tsa.request(trust,payload)
        (d/'query').write_bytes(query)
        run("ts","-reply","-config","config","-queryfile","query","-out","reply")
        response=(d/'reply').read_bytes()
        lo, hi = tsa.verify(trust,payload,query,response)
        test.assertLess(lo, hi)
        test.assertRaises(m.IntegrityError, tsa.verify, trust, b"other", query, response)
        test.assertRaises(m.IntegrityError, tsa.verify, trust, payload,
                          tsa.request(trust,payload), response)
        test.assertRaises(m.IntegrityError, tsa.verify, trust, payload, query, response[:-10])
        test.assertRaises(m.IntegrityError, tsa.bounds, b"Accuracy: unspecified")


if __name__ == "__main__":
    unittest.main()
