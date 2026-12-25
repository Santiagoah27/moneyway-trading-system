import csv
import unittest
from decimal import Decimal as D

from tools.research import audit_nasdaq_profit_protection as tp


class ProfitProtectionTests(unittest.TestCase):
    def test_weighted_portfolio_is_linear_only_for_resolved_pairs(self):
        for fraction in tp.SPLITS.values():
            self.assertEqual(tp.realization(-1, -1, fraction), -1)
            self.assertIsNone(tp.realization(D(".4"), None, fraction))
            self.assertIsNone(tp.realization(None, 1, fraction))
            pairs = [(D(".2"), -1), (D("1.4"), 2), (-1, -1)]
            total = sum(tp.realization(a, b, fraction) for a, b in pairs)
            self.assertEqual(total, tp.realization(sum(a for a, b in pairs), sum(b for a, b in pairs), fraction))

    def test_censoring_and_absence_do_not_create_zero_trades(self):
        def row(r, opened=True):
            return dict(opened=opened, covered=True, candidates=1, r=r, partial=None, ambiguous=False)

        m = tp.metrics([row(None, False), row(-1), row(None), row(-1), row(0), row(3)])
        self.assertEqual((m["positions"], m["incomplete"], m["flat"], m["observedSessions"]), (5, 1, 1, 5))
        self.assertEqual((m["grossR"], m["meanR"], m["perSessionR"]), (1, D(".25"), D(".20")))
        self.assertEqual((m["maxDrawdown"], m["longestLosses"], m["withoutBestR"]), (2, 1, -2))
        self.assertIsNone(tp.metrics([row(None)])["grossR"])
        self.assertIsNone(tp.metrics([row(None, False)])["meanR"])
        self.assertIsNone(tp.metrics([row(-1)])["costCapacityR"])

    def test_same_reservation_is_not_sufficient_for_a_pair(self):
        def record(price, opened=True):
            order = dict(entryPrice=price, target=10, grossR=1)
            return dict(source=dict(packet="p", opened=opened, slot=dict(
                reserved="t", keys=["s"], convergence=None, outcome=order)))
        self.assertRaises(ValueError, tp.classify, record(2), record(3))
        self.assertEqual(tp.classify(record(None, False), record(2)), "BOnly")
        self.assertEqual(tp.classify(record(2), record(2)), "SameWin")

    def test_calendar_seal_and_controls_without_private_data(self):
        raw = (tp.DIR / "manifest.json").read_bytes().replace(b"\r\n", b"\n")
        self.assertEqual(tp.digest(raw), tp.SCOPE)
        plan = tp.decode(raw)
        self.assertEqual(len({r["day"] for r in plan["sessions"]}), 583)
        self.assertEqual(plan["passes"], 2)
        self.assertFalse(plan["brokerExecution"] or plan["canonicalAdmission"] or plan["independent"])
        self.assertTrue(all(len(r["rowsSha256"]) == 64 for r in plan["sessions"]))

    def published(self, table, window):
        with (tp.DIR / f"p1-{table}.tsv").open(encoding="utf-8", newline="") as f:
            return [row for row in csv.DictReader(f, delimiter="\t") if row["window"] == window]

    def test_published_totals_reconcile_without_accessing_sealed_candles(self):
        for window in ("1100", "1130"):
            pairs = self.published("pairs", window)
            metrics = self.published("metrics", window)
            self.assertEqual(len(pairs), len({r["day"] for r in pairs}))
            for m in (r for r in metrics if r["year"] == "All" and r["arm"] != "V4"):
                arm = m["arm"]
                eligible = [r for r in pairs if arm != "A1" or r["category"] != "BOnly"]
                values = [D(r[arm]) for r in eligible if r[arm] != "ND"]
                self.assertEqual(int(m["positions"]), len(eligible))
                self.assertEqual(int(m["incomplete"]), len(eligible) - len(values))
                self.assertAlmostEqual(sum(values), D(m["grossR"]), delta=D("0.000001"))
                annual = sum(D(r["grossR"]) for r in metrics if r["arm"] == arm and r["year"] != "All")
                self.assertAlmostEqual(annual, D(m["grossR"]), delta=D("0.000001"))
                self.assertEqual(int(m["wins"]), sum(x > 0 for x in values))
                self.assertEqual(int(m["losses"]), sum(x < 0 for x in values))
                self.assertEqual(int(m["flat"]), values.count(0))
                self.assertEqual(m["netR"], "ND")

    def test_passive_and_protected_legs_conserve_initial_risk_in_published_replay(self):
        for window in ("1100", "1130"):
            pairs = self.published("pairs", window)
            for row in pairs:
                for arm, last in (("D50", "A2"), ("D+B1", "B1"), ("D+B2", "B2")):
                    if row["category"] == "BOnly":
                        self.assertEqual(row["A1"], "ND")
                        self.assertEqual(D(row[arm]), D(row["A2"]))
                    elif row["category"] == "Censored":
                        self.assertEqual(row[arm], "ND")
                    else:
                        self.assertAlmostEqual(D(row[arm]), (D(row["A1"]) + D(row[last])) / 2,
                                               delta=D("0.00000002"))
            self.assertEqual({r["day"] for r in pairs if r["category"] == "Conversion"}, tp.CONVERSIONS)

    def test_protection_activations_follow_available_evidence(self):
        for window in ("1100", "1130"):
            traces = self.published("management", window)
            context = {r["day"]: r for r in self.published("context", window)}
            pivots = {(r["day"], r["observed"], r["active"]) for r in self.published("pivots", window)
                      if r["protective"] == "True" and r["observed"] == r["confirmed"]}
            self.assertEqual(len(traces), 8 * len(context))
            for r in traces:
                signal = context[r["day"]]
                if r["activation"] == "ND":
                    continue
                self.assertEqual(signal["simultaneous"], "False")
                self.assertNotEqual(signal["hitA"], "ND")
                self.assertLess(r["activation"], r["final"])
                if r["arm"].endswith("B2"):
                    self.assertGreater(r["activation"], signal["hitA"])
                    self.assertIn((r["day"], r["activation"], r["pivot"]), pivots)
                else:
                    self.assertTrue(r["arm"].endswith("B1"))
                    self.assertEqual(r["activation"], signal["hitA"])
