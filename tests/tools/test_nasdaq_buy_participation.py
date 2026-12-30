"""Tests on invented ledger rows only."""
import sys
import unittest
from pathlib import Path

sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"tools/research"))
import nasdaq_buy_participation as b


def row(i,side,y,cost=1):
    r = dict(day=f"2021-02-{i:02}",minutes="390",startUtcMs="0",decisionMs="1800000",
             entryMs="1860000",endMs="23400000",ReducedSide=str(side),
             down="5",up="7",y=str(y),cost=str(cost))
    if y is None:
        r.update(buy="ND",AlwaysBuy="ND",Reduced="ND",up="ND",down="ND")
    else:
        r.update(buy=str(y-cost),AlwaysBuy=str(y-cost),Reduced=str(side*y-abs(side)*cost))
    return r


def fixture():
    return b.prepare([row(1,1,9),row(2,-1,-7),row(3,0,13),row(4,1,-3)],2020)


class Participation(unittest.TestCase):
    def test_side_only(self):
        for s,expected in (("ND",(None,None)),("-1",(0,0)),("0",(0,0))):
            self.assertEqual(b.project(dict(ReducedSide=s)),expected)
        self.assertEqual(b.project(row(1,1,None)),(1,None))
        for y in (-1000,1000):
            self.assertEqual(b.project(row(1,1,y))[0],1)
            self.assertEqual(b.project(row(1,-1,y)),(0,0))

    def test_pair_and_opportunity_cost(self):
        r = b.attribution(fixture())
        self.assertEqual((r["equivalent"],r["selection"]),(4,0))
        self.assertEqual((r["missedGross"],r["savedCost"]),(6,2))
        self.assertEqual((r["omittedSellDates"],r["omittedIdleDates"]),(-8,12))
        self.assertEqual(r["vsAlwaysBuy"],-4)

    def test_costs_and_path(self):
        m = b.metrics(fixture())
        self.assertEqual((m["wins"],m["losses"],m["pf"],m["dd"]),(1,1,2,4))
        self.assertEqual((m["total"],m["stress1"],m["stress2"]),(4,2,0))
        self.assertEqual((m["trade"],m["session"],m["mae"]),(2,1,5))
        self.assertEqual(b.drawdown([-2,7,-3,-4,5]),7)

    def test_unknowns_and_early_close(self):
        raw = [row(1,1,7),row(2,1,None),row(3,-1,None),row(4,0,None)]
        raw[0].update(down="ND",up="ND",minutes="210",endMs="12600000")
        raw[3]["ReducedSide"] = "ND"
        days = b.prepare(raw,2020)
        r = b.metrics(days)
        self.assertEqual((r["known"],r["common"],r["censored"],r["missingDecision"]),(2,1,1,1))
        self.assertEqual((r["paths"],r["mae"],r["session"],r["paired"]),(0,None,3,6))
        self.assertIsNone(b.metrics(days[-1:])["total"])
        self.assertIsNone(b.attribution([])["selection"])
        raw[0]["entryMs"] = "1800000"
        self.assertRaises(RuntimeError,b.prepare,raw,2020)

    def test_fail_closed(self):
        for field in ("cost","buy","AlwaysBuy","Reduced","ReducedSide"):
            r = row(1,1,7)
            r[field] = "125"
            self.assertRaises(RuntimeError,b.prepare,[r],2020)

    def test_nonpurchase_rounding_preserves_control(self):
        r = row(1,0,5)
        r["AlwaysBuy"] = "3.999999999"
        days = b.prepare([r],2020)
        self.assertEqual(b.attribution(days)["controlMinusDirectNano"],-1)
        self.assertEqual(b.attribution(days)["opportunityCost"],3.999999999)
        r["AlwaysBuy"] = "3.999999998"
        self.assertRaises(RuntimeError,b.prepare,[r],2020)

    def test_block_draws(self):
        mat = b.matrix(fixture(),["Reduced"])
        stats = b.statistics(mat.sum(0,keepdims=True),["Reduced"])
        self.assertEqual(stats["selection"][0],0)
        self.assertEqual(stats["vsReduced"][0],-6)
        partial = b.statistics(mat[:3].sum(0,keepdims=True),[])
        self.assertAlmostEqual(partial["selection"][0],8-12/3)
        draw = lambda: b.bootstrap([b.np.tile(mat,(8,1))],["Reduced"],5,lambda:None,65)
        b.np.testing.assert_array_equal(draw()["selection"],draw()["selection"])

    def test_concentration(self):
        c,leave = b.concentration(fixture(),"value")
        self.assertEqual((c["withoutBest"],c["withoutMonth"],leave[0]["remaining"]),(-4,0,0))

    def test_pins(self):
        self.assertEqual(b.c.digest(b.prior.lf(b.DOC/"contract.md")),b.CONTRACT)
        self.assertEqual(b.c.digest(b.prior.lf(Path(b.prior.__file__))),b.READER)


if __name__ == "__main__":
    unittest.main()
