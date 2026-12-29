"""Offline checks against the same generated classes. No JForex connection."""
import json
import os
from pathlib import Path
import subprocess
import tempfile
import unittest

import audit as a


class Technical(unittest.TestCase):
    def test_limits(self):
        q = a.requests()
        self.assertEqual(len(q), 65)
        for i in range(1, 65, 2):
            self.assertEqual((q[i].side, q[i+1].side), ("BID", "ASK"))
            self.assertEqual(q[i].first, q[i+1].first)
            self.assertEqual(q[i].last, q[i+1].last)
        self.assertEqual(q[-1].last, 1543611540000)
        with self.assertRaises(RuntimeError):
            a.m.guard([15*2**30]*4, True)

    def test_masks(self):
        good = "2"*1830
        self.assertTrue(a.pair(good, good)["usable"])
        for v in ["NULL", "EMPTY", "BAD_ORDER", "BAD_TIME", "1"*1830]:
            self.assertFalse(a.pair(v, good)["usable"])
        for k in [0, 29, 1440, 1469, 1829]:
            for flag in "0145":
                self.assertFalse(a.pair(good, good[:k]+flag+good[k+1:])["usable"])
        self.assertTrue(a.pair(good, good[:1470]+"0"+good[1471:])["usable"])
        with self.assertRaises(RuntimeError):
            a.validate(a.requests()[1], 1830, "EMPTY")

    def test_protocol(self):
        example = a.ST / "verify"
        jar = a.HOME / "libs/demo/4.9.16/jforex-api-4.9.8.jar"
        cmd = [str(a.HOME/"jre/bin/java.exe"), "-Xmx128m", "-cp", str(example)+os.pathsep+str(jar),
               "NQArchiveOffline"]
        with tempfile.TemporaryDirectory(dir=example) as tmp:
            box, receipts = Path(tmp)/a.c.MAILBOX, Path(tmp)/"synthetic"
            box.mkdir()
            receipts.mkdir()
            for mode in ("live", "remote", "unarmed"):
                subprocess.run(cmd+[tmp, mode, "0"], check=True, timeout=15)
            probe = a.Probe(box, receipts, a.requests(), None, a.m.resources, "offline")
            def before(first):
                a.m.guard(a.m.resources(), first)
            with subprocess.Popen(cmd+[tmp, "local", "64"]) as proc:
                probe.supervise(before)
                self.assertEqual(proc.wait(timeout=15), 0)
            self.assertEqual(json.loads((receipts/"2.json").read_bytes())["metadata"], "EMPTY")
            self.assertEqual(json.loads((receipts/"4.json").read_bytes())["metadata"], "NULL")
            self.assertEqual(json.loads((receipts/"65.json").read_bytes())["check"]["active"], sum(t % 420000 != 0 for t in range(a.requests()[-1].first, a.requests()[-1].last+1, 60000)))
            self.assertEqual(len(list(box.glob("*.sent"))), 65)
            with self.assertRaises(RuntimeError):
                probe.recover()


if __name__ == "__main__":
    a.m.guard(a.m.resources(), True)
    unittest.main(verbosity=2)
