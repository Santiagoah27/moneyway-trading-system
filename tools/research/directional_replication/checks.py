"""Synthetic checks only. Never opens an archive or a provider connection."""
from fractions import Fraction as F
from pathlib import Path
import os
import subprocess
import tempfile
import unittest

import analysis as a
import custody as c
import control as g
import monitor
from primitives import draws, interval

ST = g.STATION


class Checks(unittest.TestCase):
    def test_calendar(self):
        days = list(g.calendar())
        self.assertEqual((len(days), sum(n > 0 for _, _, _, n in days[1:]),
                          sum(n == 210 for _, _, _, n in days)), (1828, 1762, 16))
        self.assertEqual(days[0][2], 0)
        self.assertEqual(days[-1][2]+390, (c.END-c.FIRST)//60000)
        d = {k: (c.FIRST+t*60000, n) for k, _, t, n in days}
        self.assertEqual(d["2012-10-29"][1]+d["2012-10-30"][1], 0)
        self.assertEqual(d["2018-07-03"], (c.stamp("2018-07-03T13:30Z"), 210))
        self.assertEqual(d["2018-11-05"], (c.stamp("2018-11-05T14:30Z"), 390))
        self.assertEqual(d[g.HALT][1], 390)

    def test_coverage(self):
        r = g.Reference()
        self.assertEqual(sum(map(len, r.ranges.values())), 14)
        r.admit()
        r.active[:] = b"\1"*len(r.active)
        def feasible(n):
            return g.coverage(r.days, r.active, n)["feasible"]
        self.assertTrue(feasible(len(r.active)))
        r.active[r.days[1][2]] = 0
        self.assertTrue(feasible(len(r.active)))
        r.active[r.days[4][2]] = 0
        self.assertTrue(feasible(r.days[4][2]))
        self.assertFalse(feasible(r.days[4][2]+1))

    def test_causality(self):
        days = [(str(i), i-1, i*390, 390) for i in range(5)]
        mask = bytearray(b"\1"*1950)
        data = dict.fromkeys(range(1950), tuple(map(F, (100, 104, 99, 100, 101))))
        data[780] = tuple(map(F, (100, 105, 99, 100, 101)))
        data[1169] = tuple(map(F, (100, 110, 99, 110, 112)))
        mask[778] = 0
        r = a.observe(days, mask, data)
        self.assertEqual((r[0]["state"], r[1]["state"]), ("Reference", "High"))
        self.assertEqual((r[1]["y"], r[1]["adjusted"], r[1]["proxy"]), (1000, 800, 900))
        mask[1169] = 0
        r = a.observe(days, mask, data)
        self.assertEqual((r[1]["state"], r[1]["y"], r[2]["state"]), ("High", None, "Reference"))
        mask[782] = 0
        r = a.observe(days, mask, data)
        self.assertEqual([x["status"] for x in r[1:]], ["MissingOpening", "MissingPrior", "Observed"])

    def test_bootstrap(self):
        rows = [dict(y=F(i) if i%7 else None, up=1, state="High" if i%2 else "Reference")
                for i in range(31)]
        for length in [5, 10]:
            rng = a.np.random.Generator(a.np.random.PCG64(20261203))
            expected = []
            for starts in rng.integers(0, 32-length, (13, (30+length)//length), dtype=a.np.int32):
                block = [rows[k+i] for k in starts for i in range(length)][:31]
                x, y = [[r["y"] for r in block if r["state"] == state and r["y"] is not None]
                        for state in ("High", "Reference")]
                expected.append(float(sum(x)/len(x)-sum(y)/len(y)))
            a.np.testing.assert_allclose(draws(rows, length, 13)[:, 0], expected)
        self.assertEqual(interval(10, a.np.arange(1, 21), .05), (1, 19))
        self.assertEqual(interval(10, a.np.array([1, a.np.nan]), .05), (None, None))

    def test_decision(self):
        self.assertEqual(a.classify([(-1, 2), (1, 2)], [])[0], "Inconclusive")
        self.assertEqual(a.classify([(-2, 0)]*2, [])[0], "Unfavorable")
        self.assertEqual(a.classify([(1, 2)]*2, ["month"])[1], "Positive")
        rows = []
        for i in range(7):
            for j in range(40):
                y = F((100 if i else -1) if j%2 else 0)
                rows.append(dict(day=f"{2012+i}-{1+j//20:02}-{j%20+1:02}", cycle=i, y=y,
                                 state="High" if j%2 else "Reference", status="Observed",
                                 up=int(y > 0), spread=1, adjusted=y-1, proxy=y-1))
        s = a.evaluate(rows, monitor.resources)
        self.assertEqual(s["heterogeneity"]["negative"], 1)
        self.assertEqual(s["verdict"], "Favorable")
        self.assertAlmostEqual(s["overall"]["unconditional"]["mean"], float(F(599, 14)))

    def test_budget(self):
        q = c.schedule(ST / "proposed-blocks.tsv")
        self.assertEqual((len(q), sum(x.count for x in q)), (286, 7364940))
        self.assertEqual(q[-1].last, c.END-60000)
        self.assertEqual(q[-2].count, 1830)
        with self.assertRaises(RuntimeError):
            monitor.guard([15*2**30]*4, True)
        with self.assertRaises(RuntimeError):
            monitor.guard([20*2**30]*4, False, 0)

    def test_reader(self):
        java = a.HOME / "jre/bin/java.exe"
        jar = a.HOME / "libs/demo/4.9.16/jforex-api-4.9.8.jar"
        cmd = [str(java), "-Xmx128m", "-cp", str(ST / "verify")+os.pathsep+str(jar),
               "NQArchiveOffline"]
        with tempfile.TemporaryDirectory(dir=ST / "verify") as tmp:
            base = Path(tmp)
            box, root = base / c.MAILBOX, base / "synthetic"
            box.mkdir()
            root.mkdir()
            for mode in ("remote", "live", "unarmed"):
                subprocess.run(cmd+[tmp, mode, "0"], check=True, timeout=15)
            q = c.schedule(ST / "proposed-blocks.tsv")
            runner = c.Custody(box, root, q, g.Reference(), monitor.resources, "synthetic")
            def authorize(first):
                if (root / "2.grant").exists():
                    raise RuntimeError("SyntheticStop")
            with subprocess.Popen(cmd+[tmp, "local", "2"]) as proc:
                with self.assertRaisesRegex(RuntimeError, "SyntheticStop"):
                    runner.supervise(authorize)
                self.assertEqual(proc.wait(timeout=15), 0)
            self.assertEqual(runner.recover(), 3)
            (root / "01.sealed/BID.csv").write_bytes(b"corrupt\n")
            with self.assertRaises((ValueError, RuntimeError)):
                runner.recover()


if __name__ == "__main__":
    monitor.guard(monitor.resources(), True)
    unittest.main(verbosity=2)
