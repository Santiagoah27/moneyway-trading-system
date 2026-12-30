"""Synthetic tests only. No private economic sample read by the fixtures."""
from collections import defaultdict
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"tools/research"))
import nasdaq_sequential_opportunity as s
from nasdaq_sequential_opportunity import MIN, np


def bar(x):
    return (x-1, x-1, x-1, x-1, x+1, x+1)


def observe(changes, length=390, deps=None):
    data = defaultdict(lambda:bar(10000))
    data.update({i*MIN:b for i,b in changes.items()})
    return next(s.observe([("2020-01-02",0,length)], data, "X", [(9990.,9998.,3.)]*5, deps))


def fixture():
    rows = []
    for y in s.annual.YEARS:
        for j in range(15):
            n = 390 if j%2 else 210
            r = observe({59:bar(10000+j%3), 61:bar(10000+j%2), 110:None if j == 2 else bar(10003),
                         n-1:bar(9990+15*(j%3))}, n)
            r.update(cycle=y, day=f"{y+1}-01-{j+1:02}", gap=j, opening=j%2, openingRV=j%4)
            rows.append(r)
    return s.dataset(rows)


class Sequential(unittest.TestCase):
    def test_clock_and_crossing(self):
        for n, count in ((210,5), (390,11)):
            slots = observe({60:bar(500), 61:bar(120), n-1:bar(130)}, n)["slots"]
            self.assertEqual(len(slots), count)
            self.assertEqual(slots[-1]["entryMs"], (n-29)*MIN)
            self.assertEqual(slots[0]["entryMs"], 61*MIN)
            self.assertAlmostEqual(slots[0]["buy"], 10000*8/120)
            self.assertAlmostEqual(slots[0]["y"]-slots[0]["cost"], slots[0]["buy"])
            self.assertEqual(slots[-1]["remaining"], 30)

    def test_prefix_causality(self):
        a = observe({59:bar(10020)})["slots"]
        b = observe({59:bar(10020),60:None,61:None,389:bar(20000)})["slots"]
        for k in ("update","updateRV","spread","prefix"):
            self.assertEqual(a[0][k], b[0][k])
        self.assertAlmostEqual(a[0]["update"], 10000*np.log(1.002))
        self.assertAlmostEqual(a[0]["updateRV"], a[0]["update"])
        self.assertIsNone(b[0]["buy"])
        self.assertTrue(all(not z["prefix"] for z in b[1:]))
        self.assertFalse(observe({},deps={})["slots"])

    def test_first_passage_and_missing(self):
        early = np.array([[1,0,0,0,0,0]], dtype=bool)
        needed = np.ones((6,3), dtype=bool)
        needed[-1,2] = False
        prefix = needed.copy()
        prefix[:3,1:] = False
        hit = s.opening.decide(np.array([[[9,8,9],[3,9,9],[4,9,9],[3,3,3],[3,4,6],[3,3,8]]]), 1.)
        choice = s.first_choice(early, needed, prefix, hit)
        np.testing.assert_array_equal(choice, [[0,-2,1,-1,2,-1]])
        late = np.full((6,3), 8.)
        late[2,0] = np.nan
        np.testing.assert_allclose(s.outcomes(choice, np.ones(6), late), [[1,np.nan,np.nan,0,8,0]])

    def test_weighted_average_loss_equivalence(self):
        d = fixture()
        weights = np.random.default_rng(1).integers(0,4,(4,len(d.rows)))
        fits, close = s.pooled(d.stats, weights)
        ids, j = np.where(d.prefix & np.isfinite(d.buy))
        y = np.array([d.rows[i]["slots"][m]["y"] for i,m in zip(ids,j)])
        w = weights[:,ids]/d.labels[ids]
        np.testing.assert_allclose(close, w @ d.exitSpread[ids]/w.sum(1))
        for fit, n in zip(fits, (4,6)):
            direct = s.v.ridge(d.design[ids,j,:n], y, w)
            for a,b in zip(fit, direct):
                np.testing.assert_allclose(a,b,atol=1e-9)
        np.testing.assert_allclose(d.stats[:,0,0],1.)

    def test_annual_isolation(self):
        d = fixture()
        weights = np.ones((1,len(d.rows)))
        ids, _, _, prices, preds = s.forecasts(d,2017,weights)
        later = d.year >= 2017
        d.stats[later] *= 99
        d.y[later] -= 10000
        d.exitSpread[later] += 300
        d.design[ids[0],1:] += 5000
        _, _, _, new_prices, changed = s.forecasts(d,2017,weights)
        for a,b in zip(prices,new_prices):
            np.testing.assert_array_equal(a,b)
        np.testing.assert_array_equal(preds[0],changed[0])
        for a,b in zip(preds[1:],changed[1:]):
            np.testing.assert_array_equal(a[:,:,0],b[:,:,0])

    def test_timing_difference_even_if_both_buy(self):
        part = [dict(a=8.,b=3.,aActive=1,bActive=1,aIndex=2,bIndex=1),
                dict(a=None,b=4.),dict(a=0.,b=0.,aActive=0,bActive=0,aIndex=-1,bIndex=-1)]
        p = s.paired(part,"a","b")
        self.assertEqual([p[k] for k in ("paired","changed","increment","increment2")],[2,1,2.5,2.5])

    def test_calibration_and_frequency(self):
        rows = []
        for j, value in enumerate((8.,-6.)):
            z = dict(prefix=1, buy=value, y=value+1, cost=1, updated=10, expected=2)
            rows.append(dict(controlActive=0, cycle=2020, minutes=390, buy=2., slots=[z],
                             updatedIndex=1 if not j else -1, updated=value if not j else 0., control=0.))
        self.assertEqual(s.calibration(rows,"updated",True)["realized"],8.)
        self.assertEqual(s.calibration(rows,"updated",False)["realized"],1.)
        t = s.bridge(rows,"updated")
        self.assertEqual([t[k] for k in ("exposure","timing","selection","matched")],[2,-1,7,8])

    def test_synthetic_tables_and_whole_day_resampling(self):
        d = fixture()
        years = s.opening.WINDOWS["Original"]
        point = s.evaluate(d,years,np.ones((1,len(d.rows))),[])[0]
        result = defaultdict(list)
        s.summarize(result,[r for r in d.rows if r["cycle"] in years],"Fixture",years,point)
        for records in result.values():
            self.assertTrue(s.encode(records))
        def draw():
            return list(s.intervals(d,years,point,lambda:None,65))
        self.assertEqual(draw(),draw())

    def test_seal(self):
        self.assertEqual(s.freeze()["sourceLF"]["contract.md"],s.PIN)


if __name__ == "__main__":
    unittest.main()
