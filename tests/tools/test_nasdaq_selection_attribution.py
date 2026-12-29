"""Synthetic accounting and conditional resampling. No private ledgers."""
import sys
import unittest
from fractions import Fraction as Q
from pathlib import Path

sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"tools/research"))
import nasdaq_selection_attribution as a

U = a.UNIT
ARMS = ["Full","Reduced","AlwaysBuy","InterceptOnly","Mix"]


def rows():
    out = []
    for i,(s,y,k) in enumerate([(1,4,1),(-1,-8,2),(0,10,3),(1,7,2)]):
        out.append(dict(day=f"2021-02-0{i+1}",y=str(y),cost=str(k),buy=str(y-k),sell=str(-y-k),
                        FullSide=str(s),Full=str(s*y-abs(s)*k),mixBuy="0.666666667",
                        Mix=f"{abs(s)*(y/3-k):.9f}",AlwaysBuySide="1",AlwaysBuy=str(y-k),
                        InterceptOnlySide="0",InterceptOnly="0",ReducedSide=str(abs(s)),
                        Reduced=str(abs(s)*(y-k))))
    return out


class Attribution(unittest.TestCase):
    def test_cash_and_constant_direction(self):
        out,_ = a.data_cycle(rows(),ARMS)
        cash = a.allocate(*out["InterceptOnly"])
        self.assertEqual(sum(x[1][9] for x in cash),0)
        buy = a.allocate(*out["AlwaysBuy"])
        self.assertTrue(all(x[1][2]==x[1][7]==x[1][13]==0 for x in buy))
        reduced = a.allocate(*out["Reduced"])
        self.assertEqual(sum(x[1][2] for x in reduced),0)
        self.assertEqual(sum(x[1][11] for x in reduced),3*U)
        self.assertEqual(sum(x[1][10] for x in reduced),-10*U)

    def test_direction_and_exact_exposure(self):
        out,_ = a.data_cycle(rows(),ARMS)
        full = a.allocate(*out["Full"])
        mix = a.allocate(*out["Mix"])
        self.assertEqual(sum(x[1][9] for x in full),14*U)
        self.assertEqual(sum(x[1][9] for x in mix),-4*U)
        self.assertEqual(sum(x[1][2] for x in full),18*U)
        self.assertTrue(all(x[1][2]==0 for x in mix))
        self.assertEqual(sum(x[1][0] for x in full),Q(13*U,4))
        for _,z,active,_,_ in full:
            self.assertEqual(z[9],sum(z[:5]))
            self.assertEqual(z[15],z[9]-2*active*U)
            self.assertEqual(z[13],sum(z[10:13]))

    def test_unobserved_and_fail_closed(self):
        data = rows()
        for key in ("y","buy","sell","cost","AlwaysBuy"):
            data[2][key] = "ND"
        out,mat = a.data_cycle(data,ARMS)
        self.assertEqual(len(out["Full"][0]),3)
        self.assertEqual(mat[2].sum(),0)
        data[2]["AlwaysBuy"] = "0"
        self.assertRaises(RuntimeError,a.data_cycle,data,ARMS)
        for key in ["cost","sell","buy","Full","Mix","mixBuy"]:
            bad = rows()
            bad[0][key] = "77"
            self.assertRaises(RuntimeError,a.data_cycle,bad,ARMS)

    def test_bridge_rounding(self):
        out,_ = a.data_cycle(rows(),ARMS)
        vals = a.allocate(*out["Mix"])
        r = dict(resolved="3",known="4",abstain="1",sumBp="-4.000000000",opened="4")
        v = a.bridge("demo","all","Mix",vals,r)
        self.assertEqual(Q(v["identityNano"])+Q(v["ledgerMinusIdentityNano"])+
                         v["publishedMinusLedgerNano"],v["publishedNano"])
        r["sumBp"] = "-4.000000100"
        self.assertRaises(RuntimeError,a.bridge,"demo","all","Mix",vals,r)

    def test_draws(self):
        out,mat = a.data_cycle(rows(),ARMS)
        sums = a.contributions(mat.sum(0,keepdims=True),len(ARMS))[0]
        for i,arm in enumerate(ARMS):
            src = a.allocate(*out[arm])
            for j,_ in enumerate(a.FIELDS):
                self.assertAlmostEqual(sums[i,j],float(sum(x[1][j] for x in src)/U))
        draws = lambda: a.np.vstack(list(a.draws([a.np.tile(mat,(6,1))],ARMS,5,65,lambda:None)))
        a.np.testing.assert_array_equal(draws(),draws())
        self.assertEqual(draws().shape,(65,len(ARMS),len(a.FIELDS)))

    def test_seal(self):
        self.assertEqual(a.c.digest(a.lf(a.DOC/"contract.md")),a.PIN)


if __name__ == "__main__":
    unittest.main()
