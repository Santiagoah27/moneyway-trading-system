"""Synthetic chronology, day weighting, freezing and statistical accounting."""
from collections import defaultdict
from pathlib import Path
import sys
import unittest

sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"tools/research"))
import nasdaq_short_horizon_learning as l
from nasdaq_short_horizon_learning import h, seq, np, MIN


def bar(price):
    return (price-1,price-1,price-1,price-1,price+1,price+1)


def day(changes, n=210):
    data = defaultdict(lambda: bar(10000))
    data.update({k*MIN:v for k,v in changes.items()})
    r = next(seq.observe([("2018-01-02",0,n)],data,"X",[(9900.,9950.,3.)]*5))
    l.relabel(r,data)
    return r


def fixture():
    rows = []
    for year in h.annual.YEARS:
        for i in range(16):
            n = 390 if i%2 else 210
            changes = {j:bar(10000+5*(i%4)+j/30) for j in range(59,n,30)}
            changes[70] = None if i==2 else bar(10001+i)
            r = day(changes,n)
            r.update(day=f"{year+1}-01-{i+1:02}",cycle=year,gap=i,opening=i%3,openingRV=i%5)
            if year>=2016:
                base = h.position(0,r,n-31) if i==0 else h.position(-1)
                r["policy"] = dict(day=r["day"],cycle=year,minutes=n,reduced=base,original=base,
                                   oldBlock=base,always=h.position(0,r,n-31),cash=h.position(-1))
            rows.append(r)
    return l.dataset(rows)


class Short(unittest.TestCase):
    def test_boundary_and_future_invariance(self):
        a = day({61:bar(120),89:bar(130),90:bar(400)})["slots"][0]
        b = day({61:bar(120),89:bar(130),90:None,209:None})["slots"][0]
        self.assertEqual(a,b)
        self.assertEqual((a["decisionMs"],a["entryMs"],a["endMs"]),(60*MIN,61*MIN,90*MIN))
        self.assertAlmostEqual(a["buy"],8*10000/120)
        self.assertAlmostEqual(a["y"]-a["cost"],a["buy"])
        self.assertAlmostEqual(a["exitSpread"],2*10000/130)
        self.assertEqual(day({})["slots"][-1]["endMs"],210*MIN)
        self.assertEqual(day({},390)["slots"][-1]["endMs"],390*MIN)

    def test_missing_never_imputed(self):
        for m in (61,89):
            z = day({m:None})["slots"]
            self.assertEqual(z[0]["prefix"],1)
            self.assertIsNone(z[0]["y"])
            self.assertEqual(z[1]["prefix"],0)
        self.assertIsNone(day({70:None})["slots"][0]["up"])
        self.assertIsNotNone(day({70:None})["slots"][0]["buy"])

    def test_pooled_uses_block_target_and_cost_even_after_initial_buy(self):
        d = fixture()
        w = np.ones((1,len(d.rows)))
        ids,fits,close,cost,scores,choices = l.fold(d,2018,w)
        ii,j = np.where((d.year[:,None]<2018)&np.isfinite(d.buy))
        self.assertTrue(d.early[ii].any())
        z = [d.rows[i]["slots"][m] for i,m in zip(ii,j)]
        mass = 1/d.labels[ii]
        self.assertAlmostEqual(close[0],np.average([r["exitSpread"] for r in z],weights=mass))
        for k,n in enumerate((4,6)):
            direct = h.v.ridge(d.design[ii,j,:n],np.array([r["y"] for r in z]),mass[None])
            for a,b in zip(fits[k],direct):
                np.testing.assert_allclose(a,b,atol=1e-8)
            self.assertEqual(choices[k][0,0],0)
        self.assertAlmostEqual(cost[0,1,0],(d.spread[ids[1],0]+close[0])/2)

    def test_no_target_year_leakage(self):
        d = fixture()
        w = np.ones((1,len(d.rows)))
        ids,_,_,cost,scores,choices = l.fold(d,2017,w)
        future = d.year>=2017
        d.stats[future] *= 1000
        d.buy[future] -= 5000
        d.exitSpread[future] += 999
        d.design[ids[-1],1:] += 4000
        _,_,_,newcost,newscores,newchoices = l.fold(d,2017,w)
        np.testing.assert_array_equal(cost,newcost)
        for k in range(2):
            np.testing.assert_array_equal(scores[k][:,:,0],newscores[k][:,:,0])
            np.testing.assert_array_equal(choices[k][:,:-1],newchoices[k][:,:-1])

    def test_risk_set_removes_earlier_buys(self):
        choices = np.array([[1,2,-1,0],[1,2,-1,0]])
        late = np.full((4,seq.CLOCKS),np.nan)
        late[:,:2] = [[6,1000],[0,12],[3,6],[999,999]]
        w = np.array([[1.,1.,1.,1.],[0.,2.,0.,1.]])
        value = l.benchmark(choices,late,np.full(4,210),np.array([0,0,0,1],bool),w)
        np.testing.assert_allclose(value,[12.,24.])

    def test_ordering_and_censored_records(self):
        points = [dict(short=4.,expected=1.,buy=b,shortEligible=1,shortSelected=1,slot=1)
                  for b in (7.,None)]
        stats,_ = l.diagnostics([dict(clocks=[p]) for p in points],"short","Selected")
        self.assertEqual([stats[k] for k in ("clocks","unknown","days","bias","pearson")],[2,1,1,-4.,None])
        np.testing.assert_allclose(l.ranks(np.array([1,1,2]),np.array([.2,.4,.4])),[.3,.3,.8])

    def test_resampling_and_reconciliation(self):
        d = fixture()
        years = h.opening.WINDOWS["Original"]
        point = l.evaluate(d,years,np.ones((1,len(d.rows))),[])[0]
        test = [r["policy"] for r in d.rows if r["cycle"] in years]
        tables = defaultdict(list)
        l.summarize(tables,"test",test,years,point)
        for records in tables.values():
            self.assertTrue(l.encode(records))
        self.assertTrue(all(r["short"] == r["reduced"] for r in test if r["reduced"]["active"]))
        def draw():
            return l.encode(list(l.intervals(d,years,point,lambda:None,65)))
        self.assertEqual(draw(),draw())


if __name__=="__main__":
    unittest.main()
