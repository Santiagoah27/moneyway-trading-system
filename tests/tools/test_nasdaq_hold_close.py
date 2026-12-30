"""Synthetic cash clocks and exit-value attribution. No market evaluation."""
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"tools/research"))
import nasdaq_hold_close as lab
from nasdaq_hold_close import annual, np, p, v


def bar(o=100., end=100., half=1.):
    return o-half, 300., 1., end-half, o+half, end+half


def sample():
    rows = []
    for year in annual.YEARS:
        for j in range(14):
            r = dict.fromkeys(v.FEATURES, 1.)
            active = int(j%2 == 0 and year >= 2016)
            r.update(cycle=year, gap=float(j), opening=float(j%3), spreadT=1., exitSpread=1.,
                     y=2.+j, cost=1., move=j-5., rv=j%4, delta=j-8., controlActive=active,
                     control=active*(j+1.), early=9.)
            rows.append(r)
    return lab.design(rows)


class Review(unittest.TestCase):
    def test_timing_and_increment(self):
        for n in (210, 390):
            bars = [bar()]*n
            bars[59] = bar(end=102.)
            bars[60] = bar(180., 98.)
            bars[61] = bar(105., 240.)
            bars[-1] = bar(end=110.)
            r = lab.exits(bars)
            self.assertAlmostEqual(r["move"], 10000*np.log(1.02))
            self.assertAlmostEqual(r["rv"], r["move"])
            self.assertEqual(r["early"], 300.)
            self.assertEqual(r["delta"], 500.)
            self.assertEqual((r["earlyUp"], r["earlyDown"]), (500., 200.))
            self.assertEqual(r["early"]+r["delta"], v.outcomes(bars)["buy"])
            bars[31] = bar(half=2.)
            self.assertEqual(lab.exits(bars)["early"], 200.)
            self.assertEqual(lab.exits(bars)["delta"], 500.)

    def test_prefix_does_not_see_future(self):
        bars = [bar()]*390
        bars[50] = bar(end=105.)
        a = lab.exits(bars)
        bars[60:] = [bar(52., 191.)]*330
        b = lab.exits(bars)
        for key in ("rv","move"):
            self.assertEqual(a[key], b[key])
        self.assertNotEqual(a["delta"], b["delta"])
        self.assertRaises(RuntimeError, lab.movement, bars[31:61])

    def test_missing_is_not_a_fallback(self):
        bars = [bar()]*390
        bars[61] = None
        a = lab.exits(bars)
        self.assertEqual(a["move"], 0.)
        self.assertIsNone(a["delta"])
        self.assertIsNone(a["early"])
        bars[61], bars[31+5] = bar(), None
        b = lab.exits(bars)
        self.assertIsNone(b["rv"])
        self.assertIsNone(b["earlyUp"])
        self.assertEqual(b["delta"], 0.)

    def test_no_selector_or_outcome_leakage(self):
        d = sample()
        w = np.ones((1, len(d.rows)))
        ids, pred, fit = lab.forecast(d, 2018, w)
        train = d.year < 2018
        self.assertAlmostEqual(fit[0][0], np.mean(d.target[train]))
        self.assertTrue(d.purchased[ids].all())
        d.purchased[train] = False
        d.target[~train] *= -999
        d.fit[~train] = False
        d.features[d.year>2018] *= -999
        d.features[ids[-1]] *= 4
        d.y[~train] *= 999
        ids2, pred2, fit2 = lab.forecast(d, 2018, w)
        np.testing.assert_array_equal(ids, ids2)
        np.testing.assert_array_equal(pred[:, :-1], pred2[:, :-1])
        for a, b in zip(fit, fit2, strict=True):
            np.testing.assert_array_equal(a, b)

    def test_zero_is_hold(self):
        d = sample()
        d.target[:] = 0.
        lab.evaluate(d, (2016,), np.ones((1, len(d.rows))), [])
        self.assertTrue(all(r["close"]==0 for r in d.rows if r["cycle"]==2016 and r["controlActive"]))

    def test_crossing_zero_once_and_duration(self):
        rows = [dict(controlActive=1, control=h, early=b, managed=b if flag else h,
                     close=flag, minutes=210, q=2/3, delta=h-b, up=5., down=5.,
                     earlyUp=4., earlyDown=2.) for h,b,flag in ((-5., 3., 1),(6.,-1.,1),(9.,4.,0))]
        rows.extend([dict(controlActive=0),dict(controlActive=None)])
        a = lab.attribute(rows)
        self.assertEqual((a["avoidedLoss"], a["preservedGain"]), (5., 3.))
        self.assertEqual((a["missedGain"], a["extraLoss"]), (6., 1.))
        self.assertEqual(a["increment"], .25)
        self.assertAlmostEqual(a["timing"]+a["selection"], .25)
        m = lab.metrics(rows,"managed")
        self.assertAlmostEqual(m["minutes"], (30+30+179)/3)
        self.assertEqual((m["known"],m["unavailable"],m["abstain"]), (4,1,1))
        self.assertEqual(m["earlyStress2"], (11-4)/4)
        self.assertEqual(m["session2"], (11-6)/4)

    def test_repeated_draws_and_coverage_guard(self):
        d = sample()
        self.assertRaises(RuntimeError, lab.coverage, d)
        years = p.WINDOWS["Original"]
        point = lab.evaluate(d, years, np.ones((1,len(d.rows))))[0]
        def draw():
            return list(lab.intervals(d, years, point, lambda:None, 65))
        self.assertEqual(draw(), draw())

    def test_identical_exits_have_no_positive_concentration(self):
        rows = [dict(day="2025-01-02", cycle=2024, control=.3, managed=.1+.2, close=0),
                dict(day="2025-02-03", cycle=2024, control=5., managed=-2., close=1)]
        z = next(x for x in lab.concentration(rows)
                 if x["metric"] == "increment" and x["omit"] == "bestDay")
        self.assertIsNone(z["top5Share"])
        self.assertIsNone(z["bestMonth"])
        self.assertEqual(z["remaining"], -7.)

    def test_contract(self):
        self.assertEqual(lab.freeze()["sourceLF"]["contract.md"], lab.PIN)


if __name__ == "__main__":
    unittest.main()
