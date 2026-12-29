"""Synthetic histories and metadata only. No acquisition or private outcomes."""
import sys
import unittest
from pathlib import Path

sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"tools/research"))
import nasdaq_ridge_annual as a
from nasdaq_ridge_annual import v, np


def synthetic():
    rng = np.random.default_rng(54)
    rows = []
    for year in a.YEARS:
        for i in range(20):
            x = rng.normal(size=6)
            y = float(x[0]*35+x[4]*15+6)
            rows.append(dict(zip(v.FEATURES,x),cycle=year,day=f"{year}-12-{i+1:02}",
                             minutes=390,spreadT=2.,exitSpread=3.,cost=2.5,y=y,up=5.,down=3.,
                             entryOK=1,exitOK=1))
    obj = a.dataset(rows)
    obj.fixed = obj.y-obj.cost
    return obj


class Annual(unittest.TestCase):
    def test_calendar(self):
        days = {d:(t,n) for d,t,n in a.calendar({})}
        self.assertEqual(min(days),"2021-12-01")
        self.assertEqual(max(days),"2026-11-30")
        self.assertEqual(days["2021-12-24"][1],0)
        self.assertEqual(days["2026-11-27"][1],210)
        self.assertEqual(days["2024-03-08"][0]%86400000,52200000)
        self.assertEqual(days["2024-03-11"][0]%86400000,48600000)
        self.assertEqual(sum(d.startswith("2026") and bool(n) for d,(_,n) in days.items()),229)

    def test_every_cutoff_and_future_cost(self):
        for year in a.TEST:
            data = synthetic()
            w = np.ones((1,len(data.rows)))
            _, full, reduced, cost, estimate, predictions = v.forecast(data,year,w)
            train = data.year<year
            self.assertTrue(all(r["day"]<f"{year}-12-01" for r,ok in zip(data.rows,train) if ok))
            np.testing.assert_allclose(full[1][0],data.x[train].mean(0))
            np.testing.assert_allclose(full[2][0],data.x[train].std(0))
            data.exitSpread[~train] += 500
            data.y[~train] -= 90000
            data.x[data.year>year] *= -100
            _, refit, reduced2, cost2, est2, pred2 = v.forecast(data,year,w)
            for left,right in zip((*full,*reduced,cost,estimate,*predictions),
                                  (*refit,*reduced2,cost2,est2,*pred2),strict=True):
                np.testing.assert_array_equal(left,right)

    def test_valid_abstention_label_and_missing(self):
        d = synthetic()
        d.rows[0]["FullSide"] = 0
        d.rows[1]["y"] = None
        data = a.dataset(d.rows)
        self.assertTrue(data.valid[0])
        self.assertFalse(data.valid[1])
        ids = data.valid & (data.year<2021)
        fit = v.forecast(data,2021,np.ones((1,len(d.rows))))[1]
        self.assertAlmostEqual(fit[0][0],data.y[ids].mean())

    def test_joint_differences(self):
        d = synthetic()
        w = np.ones((1,len(d.rows)))
        # Unknown exit can leave a true abstention. Count only paired results.
        d.fixed[-1] = np.nan
        d.valid[-1] = False
        d.y[-1] = d.cost[-1] = np.nan
        y = a.evaluate(d,w,[])[0]
        part = [(r["Full"],f) for r,f in zip(d.rows,d.fixed) if r["cycle"]>=2021]
        diff = [b-f for b,f in part if b is not None and np.isfinite(f)]
        self.assertAlmostEqual(y[-1],np.mean(diff))
        self.assertEqual(len(diff),99)
        self.assertEqual(len(d.sizes),13)
        self.assertEqual(sum(d.sizes),len(d.rows))

    def test_reproduction(self):
        d = synthetic()
        point = a.evaluate(d,np.ones((1,len(d.rows))))[0]
        def draws():
            return list(a.bootstrap(d,point,lambda:None,65))
        first = draws()
        self.assertEqual(len(first),14)
        self.assertEqual(first,draws())
        self.assertTrue(all(x["undefined"]==0 for x in first))

    def test_economics_and_missing_month(self):
        rows = [dict(FullSide=None,Full=None,FrozenSide=None,Frozen=None)]
        m = a.economics("missing",rows,"Frozen")
        self.assertIsNone(m["session"])
        rows[0].update(FullSide=0,Full=0.,FrozenSide=0,Frozen=0.)
        m = a.economics("flat",rows,"Frozen")
        self.assertEqual((m["session"],m["sumBp"],m["stress2Session"]),(0,0,0))
        self.assertIsNone(m["meanBp"])

    def test_contract(self):
        self.assertEqual(a.PIN,a.prior.lf(a.DOC/"contract.md"))
        self.assertEqual(v.YEARS,tuple(range(2013,2021)))
        self.assertEqual(a.TEST,(2021,2022,2023,2024,2025))


if __name__ == "__main__":
    unittest.main()
