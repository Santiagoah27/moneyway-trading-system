"""Synthetic observations only. No private historical data."""
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/research"))
import nasdaq_temporary_pressure as m


def bar(start, end, width=2):
    a, b = start-1, end-width/2
    return (a, max(a,b), min(a,b), b, start+1, end+width/2)


def sample(step=1, width=4, end=100, n=210):
    data = [bar(100+i*step,100+(i+1)*step,width if i == 14 else 2) for i in range(15)]
    return data+[bar(100+15*step, 100+15*step)]+[bar(100,end)]*(n-16)


def fixture():
    cases = [sample(1,4,95),sample(.5,2,99),sample(1.5,2,97),sample(0,2,100)]
    days = [(f"2015-01-{i+1:02}", i*210*m.MIN, 210) for i in range(4)]
    data = {j*m.MIN:v for j,v in enumerate(sum(cases,[]))}
    return list(m.observe(days,data,m.ARCHIVES[0]))


class PressureTest(unittest.TestCase):
    def test_freeze_and_clock(self):
        self.assertEqual(m.PIN, m.prior.lf(m.DOC/"contract.md"))
        self.assertEqual((165,345), (max(m.slots(210)), max(m.slots(390))))
        self.assertEqual(1,len(m.slots(46)))
        self.assertEqual(0,len(m.slots(45)))
        self.assertEqual(210,len(list(m.required([("early",0,210),("closed",0,0)]))))

    def test_no_future_or_reselection(self):
        for width, group in ((4,"Wide"),(2,"Ordinary"),(1,"Ordinary")):
            data = sample(-1,width)
            before = m.classify(data)
            data[15:] = [None]*195
            self.assertEqual(before,m.classify(data))
            self.assertEqual((group,15,"BUY"),before[:3])
            data[0] = None
            self.assertEqual("MissingSignal",m.classify(data)[0])

    def test_spread_alone_and_single_jump_do_not_trigger(self):
        data = sample(0,6)
        self.assertEqual("NoEvent",m.classify(data)[0])
        data[14] = bar(100,115,6)
        self.assertEqual("NoEvent",m.classify(data)[0])

    def test_bilateral_and_recovery(self):
        for step, side in [(1,"SELL"),(-1,"BUY")]:
            data = sample(step,4,100-step*3)
            data[15] = bar(100+step*15,100)
            row = m.measure(data,15,side)
            self.assertEqual((300,100,200,300,0,1),tuple(row[k] for k in
                             ("gross","adjusted","friction","mfe","mae","timeMin")))
            self.assertAlmostEqual(1.2,row["backRatio"])
            data[45] = bar(100,100,6)
            result = m.measure(data,15,side)
            self.assertEqual((0,-400), (result["gross"],result["adjusted"]))
            self.assertEqual(result["bid"],-result["ask"])

    def test_loss_of_data_is_local(self):
        for i, state, path in [(15,"Resolved",True),(16,"MissingEntry",False),
                               (44,"Resolved",False),(45,"Censored",False),(46,"Resolved",True)]:
            bars = sample()
            bars[i] = None
            row = m.measure(bars,15,"SELL")
            self.assertEqual(state,row["state"])
            self.assertEqual(path,row["mfe"] is not None)
            self.assertEqual(i==46, bool(row["complete"]))

    def test_coverage_and_control_interpolation(self):
        rows,pool = m.evaluate(fixture())
        group = m.summary("sample",rows)
        self.assertEqual((4,1,2,1,25,100), tuple(group[k] for k in
                         ("known","wide","ordinary","noEvent","frequencyPct","coveragePct")))
        point = m.Controls(rows,pool).compute(m.np.ones((1,4)),rows)[0]
        self.assertEqual(.5,rows[0]["highWeight"])
        self.assertEqual(0,rows[0]["ordinaryBp"])
        self.assertEqual(25,rows[0]["marketBp"])
        m.np.testing.assert_allclose(point,[75,275,300,300])

    def test_no_extrapolation_and_no_borrowing_from_other_sign(self):
        rows,pool = m.evaluate(fixture())
        model = m.Controls(rows,pool)
        result = model.compute(m.np.array([[1,0,1,1],[1,1,0,1]]))
        self.assertTrue(m.np.isnan(result[:,2:]).all())
        rows[1]["side"] = "BUY"
        self.assertTrue(m.np.isnan(m.Controls(rows,pool).compute(m.np.ones((1,4)))[0,2]))

    def test_duplicate_sizes_use_earliest_available(self):
        sizes = m.np.array([4,4,4],float)
        for d in (-1,1):
            plan = m.anchors(sizes,[0],[1,2],d)
            out = m.neighbour(m.np.array([[1,1,1],[1,0,1],[1,0,0]]),plan)
            self.assertEqual([1,2,-1],out[:,0].tolist())

    def test_observability_stop(self):
        with self.assertRaises(RuntimeError):
            m.evaluate(fixture()[1:])

    def test_full_synthetic_pipeline(self):
        def generate():
            cases = fixture()
            observations = []
            for k in range(8):
                for j in range(20):
                    r, bars = cases[j%4]
                    observations.append((dict(r, archive=m.ARCHIVES[k>=5],cycle=2013+k,
                                              day=f"{2014+k}-01-{j+1:02}"),bars))
            rows,pool = m.evaluate(observations)
            return m.reports(rows,pool,[100,60],lambda:None, reps=15)
        tables,ledger,meta = generate()
        self.assertEqual("Insufficient",meta["decision"])
        self.assertEqual((tables,ledger,meta),generate())
        self.assertEqual(161,len(ledger.splitlines()))
