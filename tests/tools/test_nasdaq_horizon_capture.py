"""Synthetic frozen-action tests for horizon attribution. No price acquisition."""
from collections import defaultdict
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2]/"tools/research"))
import nasdaq_horizon_capture as h
from nasdaq_horizon_capture import MIN, np, seq


def bar(x):
    return (x-1,x-1,x-1,x-1,x+1,x+1)


def fixture(changes=None, index=1, other=-1, n=210):
    data = defaultdict(lambda:bar(100))
    data.update({j*MIN:x for j,x in (changes or {}).items()})
    r = next(seq.observe([("2020-01-02",0,n)],data,"X",[(91.,98.,1.)]*5))
    for j,z in enumerate(r["slots"],1):
        z.update(expected=1., updated=4. if j==index else 3., delayed=4. if j==other else 0.)
    for k,i in (("control",0 if index==0 else -1), ("updated",index), ("delayed",other)):
        r[k+"Index"] = i
        r[k+"Active"] = None if i == -2 else int(i>=0)
        r[k] = None if i == -2 else 0. if i == -1 else (r if i == 0 else r["slots"][i-1])["buy"]
    return r,data


def session(*args, **kwargs):
    return h.session(*fixture(*args, **kwargs))


class Capture(unittest.TestCase):
    def test_crossing_and_boundary(self):
        a = session({60:bar(500),61:bar(120),89:bar(130),90:bar(10),209:bar(150)})
        p = a["block"]
        self.assertAlmostEqual(p["buy"], 10000*(129-121)/120)
        self.assertAlmostEqual(p["cost"], 10000*2/120)
        self.assertEqual(p["minutes"],29)
        self.assertEqual(a["original"]["minutes"],149)
        self.assertEqual(a["clocks"][0]["exitMs"],90*MIN)
        self.assertEqual(p["index"],1)

    def test_first_acceptance_and_future_invariance(self):
        a = session({89:bar(105)})
        b = session({89:bar(105),90:None,209:bar(300)},other=-2)
        self.assertEqual(a["block"],b["block"])
        self.assertNotEqual(a["original"]["buy"],b["original"]["buy"])
        r,data = fixture(index=2)
        r["slots"][0]["updated"] = 4.
        with self.assertRaises(RuntimeError):
            h.session(r,data)

    def test_last_clock_identity_and_rejection(self):
        for n in (210,390):
            r = session({n-1:bar(122)}, index=n//30-2, n=n)
            self.assertEqual(r["block"],r["original"])
        with self.assertRaises(RuntimeError):
            h.block_path([bar(10)]*210,210)

    def test_early_unchanged_and_risk_set(self):
        a = session({89:bar(150)},0,0)
        self.assertEqual(a["original"],a["block"])
        self.assertEqual(a["reduced"],a["block"])
        self.assertEqual(a["risk"],[])
        b = session(index=2,other=3)
        self.assertEqual(len(b["risk"]),2)
        self.assertEqual(b["initial"]["index"],3)
        self.assertEqual(b["block"]["index"],2)

    def test_separate_censoring(self):
        a = session({209:None})
        b = session({89:None},other=-2)
        c = session({61:None},other=-2)
        d = session({30:None},-2,-2)
        e = session(index=-1)
        rec = h.capture([a,b,c,d,e])
        self.assertEqual((rec["blockOnly"],rec["closeOnly"]),(1,1))
        m = h.metrics([a,b,c,d,e],"block")
        for k in ("unknown","censored","missingEntry","resolved","abstain"):
            self.assertEqual(m[k],1)
        self.assertEqual(m["known"],2)

    def test_intermediate_mark_is_not_a_fill(self):
        r = session({62:bar(150),89:bar(99),209:bar(103)})
        self.assertGreater(r["block"]["up"],0)
        self.assertLess(r["block"]["buy"],0)
        m = h.capture([r])
        self.assertEqual((m["interimLost"],m["recovered"]),(1,1))
        broken = session({62:None,89:bar(99)},other=-2)
        self.assertIsNone(broken["block"]["down"])
        self.assertEqual(broken["block"]["buy"],r["block"]["buy"])

    def test_equivalent_weighting(self):
        rows = [session({89:bar(108)}),session({89:bar(100)},-1)]
        t = h.equivalent(rows)
        self.assertAlmostEqual(t["equivalent"],200.)
        self.assertAlmostEqual(t["selection"],400.)
        # A sampled day contributes all its clocks, and frequency is recomputed.
        result = h.weighted_bridge(list(h.groups(rows)), np.array([[2.,0.],[0.,2.]]))
        np.testing.assert_allclose(result[1],[1200.,0.])

    def test_tables_and_bootstrap(self):
        rows = []
        for year in range(2016,2021):
            for i in range(1,17):
                r = session({89:bar(96+i),209:bar(99+i)},1 if i%2 else -1)
                r.update(day=f"{year+1}-01-{i:02}",cycle=year)
                rows.append(r)
        out = defaultdict(list)
        h.summarize(out,"test",rows,tuple(range(2016,2021)),lambda:None,65)
        for records in out.values():
            self.assertTrue(h.encode(records))
        again = list(h.intervals(rows,lambda:None,65))
        self.assertEqual(again,[{k:v for k,v in row.items() if k!="sample"} for row in out["uncertainty"]])
        self.assertAlmostEqual(again[0]["estimate"],h.paired(rows,"reduced")["increment"])
        self.assertAlmostEqual(again[7]["estimate"],h.equivalent(rows)["perSession"])

    def test_no_model_calls_and_no_live_dependencies(self):
        import ast
        calls = {ast.unparse(node.func) for node in ast.walk(ast.parse(Path(h.__file__).read_text()))
                 if isinstance(node,ast.Call)}
        self.assertTrue(calls.isdisjoint({"v.ridge","v.predict","seq.evaluate","seq.forecasts"}))
