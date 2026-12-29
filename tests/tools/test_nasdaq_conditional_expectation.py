"""Synthetic histories only. Walk-forward and bilateral accounting checks."""
import sys
from pathlib import Path
import unittest

sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"tools/research"))
import nasdaq_conditional_expectation as m

np = m.np


def bar(price, spread=2.):
    b, a = price-spread/2, price+spread/2
    return b,b,b,b,a,a


def sample(n=24):
    rng = np.random.default_rng(109)
    rows = []
    for year in m.YEARS:
        for j in range(n):
            x = rng.normal(size=6)
            y = float(x[0]*40+x[-1]*12+5)
            rows.append(dict(zip(m.FEATURES,x),cycle=year,day=f"{year+1}-02-{j%28+1:02}",
                             minutes=390,spreadT=2.,exitSpread=3.,cost=2.5,y=y,up=5.,down=3.,
                             entryOK=1,exitOK=1,archive=m.prior.ARCHIVES[year>=2018]))
    return rows


class Ridge(unittest.TestCase):
    def test_seal_and_calendar(self):
        self.assertEqual(m.PIN,m.prior.lf(m.DOC/"contract.md"))
        self.assertEqual((756,1258),(251+252+253,252+252+250+252+252))

    def test_future_bars_and_missing_history(self):
        prev = [(91,92,1),(92,93,1),(93,94,1),(94,95,1),(95,96,1)]
        bars = [bar(100)]*210
        x, _ = m.context(prev,bars)
        self.assertAlmostEqual(x["fourPrior"],10000*np.log(95/91))
        self.assertEqual(x["openingRV"],0)
        bars[30:] = [bar(1010,400)]*180
        self.assertEqual(x,m.context(prev,bars)[0])
        self.assertIsNone(m.context(prev[1:],bars)[0]["fourPrior"])
        prev[-1] = (95,None,None)
        self.assertIsNone(m.context(prev,bars)[0]["gap"])
        bars[14] = None
        self.assertIsNone(m.context(prev,bars)[0]["openingRV"])

    def test_short_day_previous_volatility(self):
        bars = [bar(100)]*210
        bars[89] = bar(110)
        rv = m.context([],bars)[1][-1]
        self.assertAlmostEqual(rv,np.sqrt(2)*10000*np.log(1.1))
        bars[89] = None
        self.assertIsNone(m.context([],bars)[1][-1])

    def test_timing_and_crossing(self):
        bars = [bar(100)]*210
        bars[30],bars[-1] = bar(250),bar(104,4)
        r = m.outcomes(bars)
        self.assertEqual((400,300,100,-700),tuple(r[k] for k in ("y","cost","buy","sell")))
        bars[46] = None
        self.assertIsNone(m.outcomes(bars)["up"])
        self.assertEqual(m.outcomes(bars)["buy"],100)
        bars[31] = None
        self.assertIsNone(m.outcomes(bars)["y"])

    def test_penalty_and_weighting(self):
        x = np.array([[2.,1.],[4.,1.],[6.,1.]])
        y = np.array([1.,5.,9.])
        w = np.array([[1,2,1],[1,1,0]])
        fit = m.ridge(x,y,w)
        np.testing.assert_allclose(fit[0],[5,3])
        np.testing.assert_allclose(m.predict(fit,x),[[3,5,7],[2,4,6]])

    def test_strict_boundary(self):
        np.testing.assert_array_equal(m.threshold(np.array([-4.1,-4,4,4.1]),2.),[-1,0,0,1])

    def test_fold_future_invariance(self):
        rows = sample()
        w = np.ones((1,len(rows)))
        old = m.forecast(m.Sample(rows),2017,w)
        for i,r in enumerate(rows):
            if r["cycle"] >= 2017:
                r.update(y=-5000,cost=600,exitSpread=999)
            if i > 96:
                r.update(previous=1e7,spreadT=99)
        new = m.forecast(m.Sample(rows),2017,w)
        for i in (1,2,3):
            for a,b in zip(old[i],new[i]):
                np.testing.assert_array_equal(a,b)
        self.assertEqual(old[4][0,0],new[4][0,0])
        for a,b in zip(old[5],new[5]):
            self.assertEqual(a[0,0],b[0,0])
        self.assertEqual(old[4][0,0],2.5)

    def test_no_abstention_imputation(self):
        rows = sample()
        rows[72].update(previous=None)
        rows[73].update(previous=500,y=None,exitOK=0)
        rows[74].update(spreadT=9999,y=None,exitOK=0)
        m.reports(rows,lambda:None,reps=5)
        self.assertIsNone(rows[72]["FullSide"])
        self.assertEqual(rows[73]["FullSide"],1)
        self.assertIsNone(rows[73]["Full"])
        self.assertEqual(rows[74]["Full"],0.)
        self.assertIsNone(rows[74]["AlwaysBuy"])
        s = m.summary("check",rows[72:75],"Full")
        self.assertEqual((1,1,1,1),tuple(s[k] for k in ("known","abstain","censored","unavailable")))

    def test_end_to_end_reproduction(self):
        a = m.reports(sample(),lambda:None,reps=65)
        b = m.reports(sample(),lambda:None,reps=65)
        self.assertEqual(a,b)
        self.assertEqual(13,len(a[0]["uncertainty.tsv"].splitlines()))
        self.assertEqual(6,len(a[0]["models.tsv"].splitlines()))
        self.assertEqual("Insufficient",a[2]["decision"])

    def test_zero_activity_policy(self):
        rows = sample()
        for r in rows:
            r["y"] = 0.
        tables,_,meta = m.reports(rows,lambda:None,reps=5)
        self.assertEqual("Insufficient",meta["decision"])

    def test_calendar_integration_and_prefix_invariance(self):
        days = [("2018-11-30",0,390),("2018-12-03",390*m.MIN,210)]
        data = {ts:bar(101) for ts in m.pressure.required(days)}
        history = [(95,100,2)]*5
        first = list(m.observe(days[:1],data,"early",history))[0]
        second = list(m.observe(days[1:],data,"late",history))[0]
        self.assertEqual((2017,2018),(first["cycle"],second["cycle"]))
        self.assertEqual(0.,second["gap"])
        self.assertEqual(359*m.MIN,first["endMs"]-first["entryMs"])
        self.assertEqual(179*m.MIN,second["endMs"]-second["entryMs"])

    def test_bootstrap_weights_replicate_one_fit(self):
        rows = sample()
        weights = np.random.default_rng(77).integers(0,3,size=(7,len(rows))).astype(float)
        data = m.Sample(rows)
        several = m.evaluate(data,weights)
        separate = np.vstack([m.evaluate(data,w[None,:]) for w in weights])
        self.assertEqual(several.shape,(7,6))
        np.testing.assert_allclose(several,separate)

    def test_driver_with_fake_inputs_and_no_writes(self):
        from unittest.mock import patch
        from contextlib import ExitStack, redirect_stdout
        import io
        with ExitStack() as stack:
            for name in ("directory","write","report"):
                stack.enter_context(patch.object(m.c,name))
            stack.enter_context(patch.object(m.c,"read",return_value=b"fake"))
            stack.enter_context(patch.object(m.prior,"lf",return_value=m.PIN))
            stack.enter_context(patch.object(m.prior,"calendar",return_value=[]))
            stack.enter_context(patch.object(m.prior,"validate_calendar"))
            reads = stack.enter_context(patch.object(m.prior,"quotes",return_value={}))
            stack.enter_context(patch.object(m,"reports",return_value=({},b"fake",{})))
            stack.enter_context(redirect_stdout(io.StringIO()))
            m.run()
            self.assertEqual([a.args[0] for a in reads.call_args_list],[True,False,True,False])
