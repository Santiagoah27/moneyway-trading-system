"""Synthetic checks for the single economic classification contract."""
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"tools/research"))
import nasdaq_decision_focused as lab
from nasdaq_decision_focused import annual, np, p, v


def data():
    rows = []
    for y in annual.YEARS:
        for i in range(20):
            r = dict.fromkeys(v.FEATURES, 1.)
            r.update(cycle=y, gap=float(i), opening=float(i%3), openingRV=1.+i%5,
                     spreadT=2., exitSpread=4., y=10.*(i%4-1), cost=3., buy=10.*(i%4-1)-3.)
            rows.append(r)
    return annual.dataset(rows)


def solve(x, y, counts):
    return lab.logistic(x, y, counts, v.ridge(x, y, counts)[1:3])


class Decision(unittest.TestCase):
    def test_monetary_mass_not_hit_rate(self):
        u = np.array([0., 10., -1., -1., -1.])
        counts = np.ones((1, 5))
        w = lab.economic_weights(u, counts)
        np.testing.assert_allclose(w, [[0., 10/13, 1/13, 1/13, 1/13]])
        fit, info = solve(np.zeros((5, 3)), u, counts)
        self.assertAlmostEqual(fit[0][0], np.log(10/3))
        self.assertAlmostEqual(info["kish"], 169/103)
        self.assertRaises(RuntimeError, lab.economic_weights, abs(u), counts)
        self.assertRaises(RuntimeError, lab.economic_weights, u*0, counts)

    def test_objective_and_gradient(self):
        d = data()
        x, u = d.x[:, 3:], d.y-5
        counts = np.ones((1, len(u)))
        fit, info = solve(x, u, counts)
        z = (x-fit[1][0])/fit[2][0]
        w = lab.economic_weights(u, counts)
        def loss(a, b):
            return lab.objective(a[:, None]+b @ z.T, u>0, w, b)[0]
        a, _, _, b = fit
        self.assertAlmostEqual(loss(a, b), info["loss"])
        self.assertLess(loss(a, b), np.log(2.))
        self.assertAlmostEqual(lab.objective(np.zeros_like(w), u>0, w, np.ones((1, 3)))[0],
                               np.log(2.)+3/8)
        for da, db in zip(np.eye(4)[:, :1], np.eye(4)[:, 1:], strict=True):
            h = 1e-5
            derivative = (loss(a+h*da, b+h*db)-loss(a-h*da, b-h*db))/(2*h)
            self.assertAlmostEqual(derivative, 0., places=7)

    def test_scale_and_resampling(self):
        d = data()
        x, u = d.x[:20, 3:], d.y[:20]-5
        counts = np.arange(len(u))[None, :] % 3
        ids = np.repeat(np.arange(len(u)), counts[0])
        left, _ = solve(x, 4*u, counts)
        right, _ = solve(x[ids], u[ids], np.ones((1, len(ids))))
        for a, b in zip(left, right, strict=True):
            np.testing.assert_allclose(a, b, atol=1e-9)

    def test_margin_and_bilateral_once(self):
        mask = np.array([False, False, True])
        for a in lab.policies([np.array([3., 5., 6.]), np.arange(-1, 2), np.arange(-1, 2)], 3.):
            np.testing.assert_array_equal(a, mask)
        d = data()
        w = np.ones((1, len(d.rows)))
        bundle = lab.forecast(d, 2016, w)
        ids, expected, scores, fits, _ = bundle
        original = v.forecast(d, 2016, w)
        np.testing.assert_allclose(scores[0], original[5][2])
        np.testing.assert_allclose(expected, original[4])
        np.testing.assert_allclose(scores[1], scores[0]-5.)
        np.testing.assert_array_equal(*lab.policies(scores, expected)[:2])
        train = d.year < 2016
        self.assertAlmostEqual(fits[1][0][0], (d.y[train]-d.cost[train]-2).mean())
        self.assertEqual(len(ids), 20)

    def test_future_invariance(self):
        d = data()
        w = np.ones((1, len(d.rows)))
        ids, expected, scores, fits, _ = lab.forecast(d, 2019, w)
        future = d.year >= 2019
        d.cost[future] += 150
        d.y[future] *= -200
        d.exitSpread[future] += 999
        d.x[ids[1:]] *= 100.
        _, new_cost, new_scores, new_fits, _ = lab.forecast(d, 2019, w)
        for a, b in zip(scores, new_scores, strict=True):
            np.testing.assert_array_equal(a[:,0], b[:,0])
        for a, b in zip(fits, new_fits, strict=True):
            for x, y in zip(a, b, strict=True):
                np.testing.assert_array_equal(x, y)
        np.testing.assert_array_equal(expected, new_cost)

    def test_unknown_and_abstention(self):
        rows = [dict(controlActive=a, pathActive=b, buy=y, y=y+1 if y is not None else None,
                     cost=1., control=0 if not a else y, path=0 if not b else y)
                for a,b,y in ((1,0,-4.), (1,0,10.), (0,1,8.), (0,1,None), (0,0,None))]
        _, added, omitted, neither = lab.attribution(rows)
        self.assertEqual(added["contributionBp"], 8.)
        self.assertEqual(omitted["lossMagnitudeBp"], 4.)
        self.assertEqual(omitted["gainsBp"], 10.)
        self.assertEqual(omitted["contributionBp"], -6.)
        self.assertEqual(neither["resolved"], 0)
        self.assertEqual(p.paired(rows)["increment"], .5)

    def test_three_way_bridge(self):
        rows = [dict(control=0., utility=2., decision=2.), dict(control=3., utility=0., decision=0.),
                dict(control=0., utility=None, decision=0.)]
        result = lab.bridge(rows)
        self.assertEqual(result["common"], 2)
        self.assertEqual(result["objectiveAndCost"]+result["learning"], result["increment"])

    def test_bootstrap_reproduction(self):
        d = data()
        years = p.WINDOWS["Original"]
        point = lab.evaluate(d, years, np.ones((1,len(d.rows))))[0]
        def draw():
            return list(lab.intervals(d, years, point, lambda:None, 65))
        a = draw()
        self.assertEqual(a, draw())
        self.assertTrue(all(r["undefined"] == 0 for r in a))

    def test_contract_and_support(self):
        self.assertEqual(lab.freeze()["sourceLF"]["contract.md"], lab.PIN)
        self.assertRaises(RuntimeError, lab.base.coverage, data())


if __name__ == "__main__":
    unittest.main()
