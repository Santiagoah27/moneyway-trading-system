"""Synthetic calendar, attribution and fit checks. No historical evaluation."""
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"tools/research"))
import nasdaq_prior_location as lab
from nasdaq_prior_location import MIN, np, p, v


def bar(o, z):
    return (o-1, 500., 1., z-1, o+1, z+1)


def feed(n, start=0):
    data = {start+i*MIN: bar(100., 100.) for i in range(n)}
    data[start+29*MIN] = bar(100., 90.)
    data[start+89*MIN] = bar(100., 110.)
    data[start+(n-1)*MIN] = bar(100., 105.)
    return data


def sample():
    rows = []
    for y in lab.annual.YEARS:
        for i in range(12):
            r = dict.fromkeys(v.FEATURES, 1.)
            r.update(cycle=y, gap=float(i), opening=float(i%3), openingRV=float(i%2),
                     spreadT=1., exitSpread=2., y=10.*(i%4-1), cost=2., buy=10.*(i%4-1)-2.)
            r[lab.FEATURE] = (i%4-1)/2
            rows.append(r)
    return rows


class Location(unittest.TestCase):
    def test_marks_and_calendar(self):
        for n in (210, 390):
            data = feed(n)
            data[0] = bar(80., 500.)
            data[30*MIN] = bar(700., 700.)
            data[n*MIN] = bar(50., 50.)
            self.assertAlmostEqual(lab.location("day", 0, n, data), 2*25/30-1)
            for z, expected in ((80., -1), (110., 1)):
                data[(n-1)*MIN] = bar(100., z)
                self.assertEqual(lab.location("day", 0, n, data), expected)
            for i in (0, *range(29, n, 60)):
                self.assertIsNone(lab.location("day", 0, n, {**data, i*MIN: None}))
        self.assertRaises(RuntimeError, lab.location, "day", 0, 391, {})

    def test_flat_missing_and_halt(self):
        flat = {i*MIN: bar(100., 100.) for i in range(390)}
        self.assertIsNone(lab.location("day", 0, 390, flat))
        self.assertIsNone(lab.location("day", 0, 390, {}))
        self.assertIsNone(lab.location("2020-03-18", 0, 390, feed(390)))

    def test_lag_crosses_holiday_and_custody_but_never_skips_a_gap(self):
        history, lag = [], {}
        day = 1440*MIN
        old = [("2021-11-26", 0, 210), ("2021-11-27", day, 0)]
        list(lab.observe(old, feed(210), "A", history, lag))
        days = [("2021-11-29", 3*day, 390), ("2021-11-30", 4*day, 390)]
        data = {**feed(390, 3*day), **feed(390, 4*day)}
        data[3*day+89*MIN] = None
        a, b = lab.observe(days, data, "B", history, lag)
        self.assertEqual(a["previousOpenDay"], "2021-11-26")
        self.assertEqual(a[lab.FEATURE], .5)
        self.assertEqual(b["previousOpenDay"], a["day"])
        self.assertIsNone(b[lab.FEATURE])

    def test_unavailable_dependency_is_not_a_candidate(self):
        lag = dict(day="prev", end=-1, value=1.)
        r = next(lab.observe([("2022-02-02", 0, 390)], feed(390), "X", [], lag, {}))
        self.assertIsNone(r[lab.FEATURE])
        self.assertIsNone(r["buy"])

    def test_immutable_decision_and_bilateral(self):
        def observe(final):
            data = feed(210)
            data[209*MIN] = bar(100., final)
            lag = dict(day="previous", end=-1, value=-.5)
            return next(lab.observe([("2020-11-27", 0, 210)], data, "X", [(95., 97., 1.)]*5, lag))
        a, b = observe(110.), observe(80.)
        for k in (*v.FEATURES, lab.FEATURE, "spreadT", "decisionMs", "entryMs"):
            self.assertEqual(a[k], b[k])
        self.assertEqual((a["decisionMs"], a["entryMs"], a["endMs"]), (30*MIN, 31*MIN, 210*MIN))
        self.assertEqual(a["buy"], 800.)
        self.assertEqual(b["buy"], -2200.)
        self.assertEqual(a["y"]-a["cost"], a["buy"])
        np.testing.assert_array_equal(p.decide(np.array([-5., 3., 3.01]), 1.), [False, False, True])

    def test_support_guard(self):
        rows = sample()
        rows[15][lab.FEATURE] = None
        self.assertRaises(RuntimeError, lab.design, rows)
        rows[15]["previousRV"] = None
        self.assertFalse(lab.design(rows).available[15])

    def test_chronological_regression(self):
        d = lab.design(sample())
        w = np.ones((1, len(d.rows)))
        ids, cost, _, fit, control, model = p.forecast(d, 2021, w)
        ref = v.forecast(d, 2021, w)
        np.testing.assert_allclose(control, ref[5][2])
        np.testing.assert_allclose(cost, ref[4])
        self.assertEqual(fit[-1].shape, (1, 4))
        self.assertFalse(np.allclose(control, model))
        d.y[d.year >= 2021] += 10000
        d.exitSpread[d.year >= 2021] *= 100
        d.design[ids[1:]] += 1000
        _, other, _, fit2, _, model2 = p.forecast(d, 2021, w)
        for x, y in zip(fit, fit2, strict=True):
            np.testing.assert_array_equal(x, y)
        np.testing.assert_array_equal(cost, other)
        np.testing.assert_array_equal(model[:, 0], model2[:, 0])

    def test_switches_and_unresolved(self):
        rows = [dict(controlActive=a, pathActive=b, y=y, cost=1., buy=y-1)
                for a,b,y in ((0,1,9.), (1,0,6.), (1,1,-3.))]
        rows.append(dict(controlActive=0, pathActive=1, buy=None))
        kept, added, omitted = lab.changes(rows)
        self.assertEqual(kept["contributionBp"], 0)
        self.assertEqual((added["decisions"], added["resolved"]), (2, 1))
        self.assertEqual(added["contributionBp"]+omitted["contributionBp"], 3.)

    def test_calibration_and_tied_ranks(self):
        rows = [dict(pathActive=int(x>2), pathForecast=x+1, expected=1., buy=x-1)
                for x in (1., 1., 3., 4.)]
        a = lab.calibration(rows, "path", False)
        b = lab.calibration(rows, "path", True)
        self.assertAlmostEqual(a["spearman"], 1.)
        self.assertEqual((a["bias"], b["n"], b["observed"]), (1., 2, 2.5))
        self.assertIsNone(lab.calibration([], "path", False)["pearson"])

    def test_contract(self):
        self.assertEqual(lab.freeze()["sourceLF"]["contract.md"], lab.PIN)


if __name__ == "__main__":
    unittest.main()
