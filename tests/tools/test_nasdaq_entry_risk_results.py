"""Independent reconciliations using only published research tables."""
import csv
import json
import unittest
from collections import Counter
from datetime import datetime, timedelta
from decimal import Decimal as D

from tools.research.compare_nasdaq_entry_risk import DIR, PAIRS, SCOPE


def records(name):
    with (DIR / f"p1-{name}.tsv").open(encoding="utf-8", newline="") as f:
        return list(csv.DictReader(f, delimiter="\t"))


class EntryRiskResultsTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.exits = records("exits")
        cls.lookup = {(e["window"], e["day"], e["arm"]): e for e in cls.exits}

    def test_complete_exposed_calendar_and_separate_windows(self):
        meta = json.loads((DIR / "p1-reproduction.json").read_bytes())
        self.assertEqual(meta["manifestSha256"], SCOPE)
        self.assertEqual(meta["passes"], 2)
        self.assertEqual(sum(c["shards"] for c in meta["cohorts"]), 16)
        self.assertEqual(sum(c["sessions"] for c in meta["cohorts"]), 583)
        days = {r["day"] for r in json.loads((DIR / "manifest.json").read_bytes())["sessions"]}
        self.assertEqual(len(self.exits), len(self.lookup))
        rows = records("ablation")
        self.assertEqual(len(rows), 1166)
        for window in ("1100", "1130"):
            self.assertEqual({r["day"] for r in rows if r["window"] == window}, days)
        self.assertEqual(Counter(r["window"] for r in records("candidates")), {"1100": 1342, "1130": 1387})

    def test_realized_totals_risk_units_and_upper_bound(self):
        for m in records("metrics"):
            rows = [x for x in self.exits if x["window"] == m["window"] and x["arm"] == m["arm"]
                    and (m["year"] == "All" or x["day"].startswith(m["year"]))]
            realized = [D(x["grossR"]) for x in rows if x["grossR"] != "ND"]
            self.assertEqual(len(rows), int(m["positions"]))
            self.assertEqual(len(rows) - len(realized), int(m["incomplete"]))
            self.assertEqual(sum(v > 0 for v in realized), int(m["wins"]))
            self.assertEqual(sum(v < 0 for v in realized), int(m["losses"]))
            self.assertAlmostEqual(sum(realized), D(m["grossR"]), delta=D(".000001"))
            self.assertEqual(m["netR"], "ND")
            for r in rows:
                self.assertEqual(abs(D(r["price"]) - D(r["stop"])), D(r["risk"]))
                if r["grossR"] != "ND":
                    self.assertAlmostEqual(D(r["grossR"]), D(r["points"]) / D(r["risk"]), delta=D(".0000001"))
            if m["year"] == "All" and m["arm"] != "V4":
                unfinished = [x for x in rows if x["grossR"] == "ND"]
                for x in unfinished:
                    self.assertEqual(x["partial"], "ND")
                    self.assertEqual(x["target"], self.lookup[x["window"], x["day"], "A1"]["target"])
                self.assertLess(sum(realized) + sum(D(x["rewardRisk"]) for x in unfinished), 0)

    def test_counterfactuals_are_single_reservations_and_never_use_an_unavailable_exit(self):
        fields = ("key", "buy", "entry", "price", "target")
        for arm, baseline in PAIRS.items():
            def openings(name):
                return {(x["window"], x["day"]): tuple(x[k] for k in fields) for x in self.exits if x["arm"] == name}
            self.assertEqual(openings(arm), openings(baseline))
        for x in self.exits:
            if x["action"] == "ND":
                continue
            prior = self.lookup[x["window"], x["day"], PAIRS[x["arm"]]]
            event = datetime.fromisoformat(x["lossAt"])
            action = datetime.fromisoformat(x["action"])
            self.assertGreater(event, datetime.fromisoformat(x["entry"]))
            self.assertEqual(action, event + timedelta(minutes=1))
            self.assertEqual(datetime.fromisoformat(x["through"]), action + timedelta(minutes=1))
            self.assertLessEqual(x["through"], prior["through"])
            self.assertEqual(x["risk"], prior["risk"])
            self.assertEqual(x["partial"], "ND")
            self.assertTrue(x["activation"] == "ND" or x["activation"] <= x["action"])
            stop = x["price"] if x["activation"] != "ND" else x["stop"]
            lo, hi = sorted([D(stop), D(x["target"])])
            self.assertTrue(lo < D(x["fill"]) < hi)

    def test_censored_positions_do_not_receive_a_paired_delta(self):
        for w in ("1100", "1130"):
            for arm in PAIRS:
                pairs = [x for x in records("pairs") if x["window"] == w and x["arm"] == arm]
                missing = [x for x in pairs if x["delta"] == "ND"]
                self.assertEqual({x["day"] for x in missing}, {"2022-07-13", "2025-06-19"})
                resolved_delta = sum(D(x["delta"]) for x in pairs if x["delta"] != "ND")
                reported = next(r for r in records("paired") if r["window"] == w and r["arm"] == arm
                                and r["category"] == "All")
                self.assertAlmostEqual(resolved_delta, D(reported["delta"]), delta=D(".000001"))
                if arm == "G1-B":
                    self.assertEqual(len([x for x in pairs if x["category"] == "BothLoss"]), 24 if w == "1100" else 25)
                    self.assertEqual(resolved_delta > 0, w == "1100")
                    self.assertTrue(all(x["r0"] == "ND" and D(x["r1"]) < 0 for x in missing))

    def test_diagnostic_marks_and_stop_repricing_are_not_new_fills(self):
        for w in ("1100", "1130"):
            marks = [r for r in records("candidates") if r["window"] == w and r["e1_at"] != "ND"]
            self.assertEqual(len(marks), 1)
            self.assertLess(marks[0]["e1_confirmed"], marks[0]["e1_at"])
            self.assertEqual((marks[0]["e1_sameAttempt"], marks[0]["e1_stop"], marks[0]["e1_indicative"]),
                             ("False", "ND", "ND"))
            direct = [r for r in records("positions") if r["window"] == w and r["retest"] == "DirectTarget"]
            self.assertEqual(len(direct), 7)
            self.assertTrue(all(D(r["bR"]) > 0 and r["touch"] == "ND" for r in direct))
            changed = [x for x in records("pairs") if x["window"] == w and x["arm"] == "F2-B"
                       and x["stopChange"] == "True"]
            self.assertEqual(len(changed), 1)
            self.assertEqual(D(changed[0]["pointDelta"]), 0)
            self.assertLess(D(changed[0]["delta"]), 0)
