"""Synthetic clock, censoring, accounting and walk-forward invariants."""
from collections import defaultdict
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"tools/research"))
import nasdaq_value_of_waiting as w
from nasdaq_value_of_waiting import np, MIN


def bar(price):
    return (price-1, price-1, price-1, price-1, price+1, price+1)


def observe(changes, length=390, deps=None):
    data = defaultdict(lambda:bar(100))
    data.update({i*MIN:b for i,b in changes.items()})
    return next(w.observe([("2020-01-02",0,length)], data, "X", [(91.,98.,3.)]*5, deps))


def fixture():
    rows = []
    for y in w.annual.YEARS:
        for j in range(15):
            r = observe({59:bar(100+j%3), 61:bar(100+j%2),
                         209:bar(98+2*(j%3))}, 210)
            r.update(cycle=y, day=f"{y+1}-01-{j+1:02}", gap=j, opening=j%2, openingRV=j%4)
            rows.append(r)
    return w.dataset(rows)


class Waiting(unittest.TestCase):
    def test_timestamps_and_sides(self):
        r = observe({60:bar(300), 61:bar(120), 209:bar(130)}, 210)
        self.assertEqual([r[k]//MIN for k in ("decisionMs","entryMs","reviewMs","lateOpenMs","endMs")],
                         [30,31,60,61,210])
        self.assertAlmostEqual(r["lateBuy"], (129-121)*10000/120)
        self.assertAlmostEqual(r["lateY"]-r["lateCost"], r["lateBuy"])
        self.assertAlmostEqual(r["lateDown"], 10000*20/120, places=9)

    def test_decision_prefixes(self):
        a, b = observe({59:bar(103)}), observe({59:bar(103),60:None,61:bar(40),389:bar(50)})
        for k in (*w.NAMES,"spreadT","spread2"):
            self.assertEqual(a[k],b[k])
        self.assertNotEqual(a["lateBuy"], b["lateBuy"])
        self.assertAlmostEqual(a["update"], 10000*np.log(1.03))
        self.assertAlmostEqual(a["updateRV"], a["update"])
        self.assertEqual(a["openingRV"], observe({30:None})["openingRV"])
        self.assertIsNone(observe({30:None})["updateRV"])
        self.assertIsNone(b["down"])
        self.assertIsNotNone(b["lateDown"])

    def test_no_unapproved_context_or_imputation(self):
        self.assertIsNone(observe({},deps={})["lateBuy"])
        self.assertIsNone(observe({61:None})["lateBuy"])
        self.assertIsNotNone(observe({61:None})["update"])
        self.assertIsNone(observe({389:None})["lateBuy"])
        self.assertIsNone(observe({29:None})["opening"])

    def test_exclusive_and_strict(self):
        preds = [np.array(x) for x in ([4,4,3,3,0],[5,5,4,4,3],[5,5,5,5,3])]
        choices = w.actions(np.array([True,False,True,False,True]), preds, [1.]*3)
        np.testing.assert_array_equal(choices, [[1,1,0,0,0],[1,1,1,0,1],[0,0,1,0,0],[0,0,1,0,0]])

    def test_unconditional_paired_training_and_future_mutation(self):
        d = fixture()
        weights = np.ones((1,len(d.rows)))
        ids, fits, prices, preds = w.forecasts(d,2017,weights)
        self.assertEqual([f[2] for f in fits],[60]*3)
        self.assertEqual(fits[1][0][0],fits[2][0][0])
        d.lateY[d.year>=2017] -= 2000
        d.y[d.year>=2017] += 2000
        d.exitSpread[d.year>=2017] += 300
        d.design[ids[-1]] *= -49
        _,_,new_prices,new_preds = w.forecasts(d,2017,weights)
        np.testing.assert_array_equal(prices,new_prices)
        np.testing.assert_array_equal(np.array(preds)[:,:,:-1], np.array(new_preds)[:,:,:-1])

    def test_no_second_chance_after_unknown(self):
        d = fixture()
        d.available[d.year==2018] = False
        w.evaluate(d,[2018],np.ones((1,len(d.rows))),[])
        self.assertTrue(all(r["updated"] is None for r in d.rows if r["cycle"]==2018))

    def test_known_zero_and_unknown_outcomes(self):
        rows = [observe({61:None}),observe({389:None}),observe({61:None}),observe({30:None})]
        for r, active, value in zip(rows,[1,1,0,None],[None,None,0.,None]):
            r.update(updatedActive=active,updated=value,stage="Review" if active is not None else "MissingReview")
        stats = w.metrics(rows,"updated")
        for k in ("known","missingEntry","censored","abstain","unavailable"):
            self.assertEqual(stats[k],1)
        self.assertEqual(stats["session"],0.)

    def test_frequency_bridge(self):
        rows = [dict(cycle=2018,stage="Review",updatedActive=a,updated=a*b,
                     buy=x,lateBuy=b,lateY=b+2,lateCost=2,control=0.)
                for a,b,x in [(1,8,0),(0,-6,4)]]
        t = w.bridge(rows,"updated")
        self.assertEqual([t[k] for k in ("exposure","timing","selection","realized")],[2,-1,7,8])

    def test_synthetic_tables_and_resampling(self):
        d = fixture()
        years = w.opening.WINDOWS["Original"]
        point = w.evaluate(d,years,np.ones((1,len(d.rows))),[])[0]
        tables = defaultdict(list)
        w.summarize(tables,[r for r in d.rows if r["cycle"] in years],"Fixture",years,point)
        for group in tables.values():
            self.assertTrue(w.encode(group))
        def sample():
            return list(w.intervals(d,years,point,lambda:None,65))
        self.assertEqual(sample(),sample())

    def test_seal(self):
        self.assertEqual(w.freeze()["sourceLF"]["contract.md"],w.PIN)


if __name__ == "__main__":
    unittest.main()
