"""Offline synthetic checks. JForex libraries only, no SDK connection."""
import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path

import recover as r
from recover import c, p, m, HERE, HOME, OLD

LIB = HOME/"libs/demo/4.9.16"
API = LIB/"jforex-api-4.9.8.jar"
ECJ = LIB/"ecj-3.20.0.1d.jar"
JAVA = [str(HOME/"jre/bin/java.exe"), "-Xmx128m", "-XX:ActiveProcessorCount=1"]
Q = c.schedule(OLD/"proposed-blocks.tsv")[67]


class Checks(unittest.TestCase):
    def test_dependencies(self):
        days = [("context", -1, 0, 210), ("a", 0, 300, 390), ("closed", 0, 700, 0),
                ("b", 1, 800, 210)]
        self.assertEqual(r.dependencies({329}, days), ["a", "b"])
        self.assertEqual(r.dependencies({689}, days), ["a"])
        self.assertEqual(r.dependencies({330, 699, 700, 799}, days), [])
        self.assertEqual(r.dependencies({1009}, days), ["b"])

    def test_zero_is_unknown_and_other_guards_remain(self):
        ref = p.Masks()
        with tempfile.TemporaryDirectory(dir=HERE) as folder:
            path = Path(folder)/"stub"
            q = c.Query(1, c.FIRST, 1)
            def inspect(fields, stamp=c.FIRST, item=q, bids=None):
                raw = f"{stamp},{fields}\n".encode()
                path.write_bytes(raw)
                return c.inspect(path, item, c.digest(raw), ref, bids)
            bids, info = inspect("10,12,9,11,0")
            self.assertEqual(info["zeroMovingUtcMs"], [c.FIRST])
            self.assertEqual(ref.active[0], 0)
            self.assertEqual(bids[0], (10, 12, 9, 11, 0))
            with self.assertRaises(RuntimeError):
                inspect("9,10,8,10,0", item=c.Query(2, c.FIRST, 1), bids=bids)
            with self.assertRaises(RuntimeError):
                inspect("10,12,9,11,0", c.FIRST+1)
            for fields in ("10,9,9,11,0", "10,12,9,11,-1", "10,inf,9,11,0"):
                with self.assertRaises(RuntimeError):
                    inspect(fields)
            with self.assertRaises(RuntimeError):
                c.inspect(path, q, "0"*64, p.Masks())

    def test_jfx_source_offline(self):
        with tempfile.TemporaryDirectory(dir=HERE) as folder:
            root = Path(folder)
            m.guard(m.resources(), True)
            subprocess.run(JAVA+["-cp", str(ECJ), "org.eclipse.jdt.internal.compiler.batch.Main",
                "-proc:none", "-1.8", "-cp", str(API), "-d", str(root),
                str(HERE/"NQDirectionV3R.java"), str(HERE/"NQArchiveOffline.java")], check=True, timeout=45)
            for mode, first, expected in [("live", 68, 0), ("remote", 68, 0), ("wrong", 67, 0),
                                          ("duplicate", 68, 1), ("ok", 68, 1)]:
                m.resources()
                box = root/mode/c.MAILBOX
                box.mkdir(parents=True)
                run = "a"*32
                c.signal(box/"ready", f"{c.PLAN} {run} {first}")
                with subprocess.Popen(JAVA+["-cp", str(root)+";"+str(API), "NQArchiveOffline",
                    str(box.parent), mode, str(expected)], stdout=subprocess.PIPE, text=True) as proc:
                    deadline = time.monotonic()+18
                    while proc.poll() is None:
                        if time.monotonic() > deadline:
                            self.fail("Offline deadline")
                        if (box/(run+".68.request")).exists() and not (box/"68.ok").exists():
                            self.assertEqual(c.marker(box/(run+".68.request")), Q.request(run))
                            c.signal(box/"68.ok", Q.request(run))
                        if (box/"68.result").exists() and not (box/"68.ack").exists():
                            sha = c.marker(box/"68.result").split()[-1]
                            self.assertEqual(sha, c.digest(c.read(box/"68.part")))
                            c.signal(box/"68.ack", run+" "+sha)
                        if (box/(run+".69.request")).exists():
                            (box/(run+".halt")).touch()
                        time.sleep(.03)
                    stdout = proc.stdout.read()
                    self.assertEqual(proc.returncode, 0, stdout)
                    self.assertIn("synthetic="+str(expected), stdout)
                self.assertEqual((box/"68.result").exists(), mode == "ok")
                self.assertFalse((box/"69.sent").exists())
                if mode == "ok":
                    self.assertTrue((box/(run+".69.request")).is_file())
                    rows = c.read(box/"68.part").splitlines()
                    self.assertEqual(len(rows), Q.count)
                    self.assertTrue(any(float(v[5]) == 0 and v[2] != v[3] for v in
                                        (line.split(b",") for line in rows)))


if __name__ == "__main__":
    pin = sys.argv[1]
    r.frozen(pin)
    m.guard(m.resources(), True)
    result = unittest.TextTestRunner(verbosity=2).run(unittest.defaultTestLoader.loadTestsFromTestCase(Checks))
    if not result.wasSuccessful():
        sys.exit(1)
    m.resources()
    c.report(HERE/"synthetic.json", dict(freeze=pin, tests="passed"))
