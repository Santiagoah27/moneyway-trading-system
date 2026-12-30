"""Offline synthetic fixtures for the one-column participation comparison."""
from collections import defaultdict
from pathlib import Path
import sys
import unittest

sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"tools/research"))
import nasdaq_opening_path as p
from nasdaq_opening_path import v, np


def bar(o,c):
    return (o-1,max(o,c),min(o,c)-1,c-1,o+1,c+1)


def opening(i):
    prices = [100.+float(j>i) for j in range(31)]
    return [bar(a,b) for a,b in zip(prices,prices[1:])]


def day(final, length=390):
    data = defaultdict(lambda:bar(final,final))
    data.update({i*p.MIN:b for i,b in enumerate(opening(7))})
    history = [(90.,95.,1.)]*5
    return next(p.observe([("2020-01-02",0,length)],data,"X",history))


def sample():
    rows = []
    for year in p.annual.YEARS:
        for j in range(12):
            row = dict.fromkeys(v.FEATURES,1.)
            row.update(cycle=year,gap=float(j),opening=float(j%3),tilt=float(j%4),
                       openingRV=10.+j%2,spreadT=1.,exitSpread=1.,
                       y=(j%4-1)*12.,cost=1.,buy=(j%4-1)*12.-1.)
            rows.append(row)
    data = p.annual.dataset(rows)
    data.design = np.array([[r[k] for k in p.NAMES] for r in rows])
    return data


class OpeningPath(unittest.TestCase):
    def test_time_order_and_scale(self):
        a,b = opening(0),opening(29)
        self.assertAlmostEqual(float(p.WEIGHTS.sum()),0)
        self.assertAlmostEqual(float(p.WEIGHTS @ p.WEIGHTS),1)
        self.assertLess(p.tilt(a),0)
        self.assertAlmostEqual(p.tilt(a),-p.tilt(b))
        self.assertEqual(v.context([],a)[0],v.context([],b)[0])
        self.assertEqual(p.tilt([bar(10.,10.)]*30),0.)
        a[0] = None
        self.assertIsNone(p.tilt(a))
        self.assertRaises(RuntimeError,p.tilt,b[:-1])

    def test_future_cannot_change_opening(self):
        a,b = day(110.),day(50.,210)
        for k in (*p.NAMES,"spreadT","entryMs","decisionMs"):
            self.assertEqual(a[k],b[k])
        self.assertNotEqual(a["buy"],b["buy"])
        self.assertAlmostEqual(a["buy"],-2*10000/110)
        self.assertAlmostEqual(b["buy"],-2*10000/50)
        self.assertEqual(b["endMs"],210*p.MIN)

    def test_future_cannot_change_fit(self):
        d = sample()
        w = np.ones((1,len(d.rows)))
        ids,cost,_,_,control,path = p.forecast(d,2017,w)
        original = v.forecast(d,2017,w)
        np.testing.assert_allclose(original[5][2],control)
        np.testing.assert_allclose(original[4],cost)
        d.exitSpread[d.year>=2017] += 1000
        d.y[d.year>=2017] -= 5000
        d.design[d.year>2017] *= -100
        d.design[ids[-1]] += 333
        _,cost2,_,_,control2,path2 = p.forecast(d,2017,w)
        np.testing.assert_array_equal(cost,cost2)
        np.testing.assert_array_equal(path[:,:-1],path2[:,:-1])
        np.testing.assert_array_equal(control[:,:-1],control2[:,:-1])

    def test_buy_only(self):
        np.testing.assert_array_equal(p.decide(np.array([-10.,3.,3.01]),np.ones(3)),
                                      [False,False,True])

    def test_zero_control_delta(self):
        d = sample()
        d.design[:,3] = 0.
        x = p.evaluate(d,p.WINDOWS["Recent"],np.ones((1,len(d.rows))))
        np.testing.assert_allclose(x[0,[0,5,6]],0)

    def test_opportunity_bridge(self):
        rows = []
        for i,(a,b,y) in enumerate([(1,0,6),(0,1,9),(1,1,-2),(0,0,-5)]):
            rows.append(dict(cycle=2022,controlActive=a,pathActive=b,y=y,cost=1,
                             control=a*(y-1),path=b*(y-1),down=2,day=f"2023-01-0{i+1}"))
        self.assertEqual(p.paired(rows)["increment"],.75)
        self.assertEqual(p.market(rows)["delta"],.75)
        self.assertEqual(p.market(rows)["selection"],.75)
        self.assertEqual(p.metrics(rows,"path")["ddBp"],3)
        self.assertEqual(p.metrics(rows,"path")["session2"],.25)
        rows[1].update(path=None,y=None)
        self.assertEqual(p.paired(rows)["paired"],3)
        self.assertEqual(p.metrics(rows,"path")["resolution"],.5)
        self.assertEqual(p.metrics(rows,"path")["known"],3)

    def test_resample(self):
        d = sample()
        years = p.WINDOWS["Original"]
        w = np.ones((1,len(d.rows)))
        point = p.evaluate(d,years,w)[0]
        def draw():
            return list(p.intervals(d,years,point,lambda:None,65))
        a = draw()
        self.assertEqual(a,draw())
        self.assertEqual(len(a),14)

    def test_contract(self):
        self.assertEqual(p.freeze()["pins"]["contract.md"],p.PIN)


if __name__ == "__main__":
    unittest.main()
