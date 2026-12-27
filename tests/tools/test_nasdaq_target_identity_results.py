"""Reconcile the published I/J results independently of the protected market packets."""
import csv
import json
import unittest
from collections import Counter, defaultdict
from datetime import datetime, timedelta
from decimal import Decimal as D

from tools.research.compare_nasdaq_target_identity import ARMS, DIR, MAIN, SCOPE


def records(name):
    with (DIR / f"p1-{name}.tsv").open(encoding="utf-8", newline="") as stream:
        yield from csv.DictReader(stream, delimiter="\t")


def key(row):
    return row["day"], row["window"], row["policy"], row["setup"]


class TargetIdentityResultsTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.slots = list(records("slots"))
        cls.positions = [r for r in cls.slots if r["opened"] == "True"]
        cls.opened = {(x["window"], x["day"], x["arm"]): x for x in cls.positions}

    def test_calendar_ledger_and_candidate_conservation(self):
        proof = json.loads((DIR / "p1-reproduction.json").read_bytes())
        self.assertEqual(proof["manifestSha256"], SCOPE)
        self.assertEqual(proof["passes"], 2)
        self.assertEqual(sum(x["shards"] for x in proof["cohorts"]), 16)
        self.assertEqual(sum(x["sessions"] for x in proof["cohorts"]), 583)
        plan = json.loads((DIR / "manifest.json").read_bytes())
        expected = {(x["day"], w) for x in plan["sessions"] for w in ("1100", "1130")}
        self.assertEqual(len(expected), 1166)
        calendar = list(records("calendar"))
        self.assertEqual(len(calendar), len(expected))
        self.assertEqual({(x["day"], x["window"]) for x in calendar}, expected)
        self.assertEqual(len(self.opened), len(self.positions))
        self.assertEqual(len(self.slots), len({(r["window"], r["day"], r["arm"]) for r in self.slots}))
        n = Counter((x["day"], x["window"]) for x in records("opportunities"))
        for x in calendar:
            self.assertEqual(n[x["day"], x["window"]], int(x["candidates"]))
            for arm in ARMS:
                self.assertEqual(x[arm] == "Opened", (x["window"], x["day"], arm) in self.opened)

    def test_reference_coordinates_and_ties(self):
        ids = defaultdict(lambda: defaultdict(set))
        for r in records("references"):
            self.assertLessEqual(r["available"], r["at"])
            if r["firstContact"] != "ND":
                self.assertLessEqual(r["firstContact"], r["at"])
            for arm in "AB":
                if r["selected" + arm] == "True":
                    self.assertEqual((r["frame"], r["status"], r["firstContact"]), ("M5", "Untouched", "ND"))
                    self.assertGreater(D(r["fromSignal"]), 0)
                    ids[key(r)][arm].add(r["id"])
        for r in records("signals"):
            for arm in "AB":
                names = r[arm.lower() + "Ids"]
                self.assertEqual(ids[key(r)][arm], set(names.split("|")) if names else set())
            if r["changed"] == "True":
                self.assertEqual(r["ruleB"], "Extension")
                self.assertEqual(D(r["b"]) > D(r["a"]), r["buy"] == "True")

    def test_setup_recovery_and_same_close(self):
        for x in records("signals"):
            if x["persistent"] != "True":
                continue
            self.assertNotEqual(x["policy"], "Off")
            self.assertNotEqual(x["initialAttempt"], x["attempt"])
            self.assertEqual(x["initialState"], "ActiveStructuralStopUnavailable")
            self.assertLess(x["first"], x["signal"])
            self.assertLessEqual(x["arrival"], x["signal"])
            self.assertLessEqual(x["protection"], x["signal"])
            if x["joint"] == "True":
                self.assertEqual(x["policy"], "P1T1")
                self.assertEqual(max(x["arrival"], x["protection"]), x["signal"])
            if x["policy"] == "P0T0":
                self.assertEqual(x["early"], "False")
        for x in self.positions:
            t = datetime.fromisoformat(x["entry"])
            self.assertEqual(t, datetime.fromisoformat(x["reservation"]) + timedelta(minutes=1))
            self.assertEqual(t + timedelta(minutes=1), datetime.fromisoformat(x["entryProof"]))
            self.assertEqual(abs(D(x["price"]) - D(x["stop"])), D(x["risk"]))
            self.assertGreater(D(x["risk"]), 0)

    def test_no_second_target_or_leg_without_a_common_valid_entry(self):
        for (w, day, arm), x in self.opened.items():
            if arm not in ("B1", "B2", "D50", "D+B1", "D+B2", "Off-D+B1", "Off-D+B2"):
                continue
            clock = "Off" if arm.startswith("Off-") else "P1T1"
            a = self.opened.get((w, day, clock + "-A"))
            b = self.opened[w, day, clock + "-B"]
            for field in ("entry", "attempt", "price", "risk", "keys", "pivot", "stop", "target"):
                self.assertEqual(b[field], x[field])
            if a is None or a["target"] == b["target"]:
                self.assertEqual((x["legs"], x["activation"], x["r"]), ("1", "ND", b["r"]))
            if x["activation"] != "ND":
                self.assertGreater(x["activation"], x["entry"])

    def test_attribution_and_sc_vetoes(self):
        for window, p, both in (("1100", 19, 2), ("1130", 20, 3)):
            cases = [r for r in records("attribution") if r["window"] == window]
            counts = Counter(x["mechanism"] for x in cases)
            self.assertEqual((counts["Persistence"], counts["PersistenceAndTargetGate"], counts["TargetGate"]),
                             (p, both, 6))
            changed = [r for r in cases if r["mechanism"] == "TargetOnly"]
            self.assertEqual(len(changed), 13)
            self.assertAlmostEqual(sum(D(x["paired"]) for x in changed), D("-7.699484901"), delta=D(".000001"))
            for x in changed:
                self.assertEqual((x["v4"], x["v4Ids"]), (x["a"], x["aIds"]))
                self.assertNotEqual(x["a"], x["b"])
            vetoes = {x["day"] for x in records("vetoes") if x["window"] == window and x["b1Lost"] != "ND"}
            self.assertEqual(len(vetoes), 4)
            for day in vetoes:
                self.assertIn((window, day, "V4"), self.opened)
                self.assertNotIn((window, day, MAIN), self.opened)

    def test_reconcile_full_and_yearly_metrics_without_imputation(self):
        metrics = list(records("metrics"))
        self.assertEqual(len(metrics), 2 * 5 * len(ARMS))
        for m in metrics:
            selected = [x for x in self.positions if x["window"] == m["window"] and x["arm"] == m["arm"]
                        and (m["year"] == "All" or x["day"].startswith(m["year"]))]
            values = [D(x["r"]) for x in selected if x["r"] != "ND"]
            self.assertEqual(len(selected), int(m["positions"]))
            self.assertEqual(len(selected) - len(values), int(m["incomplete"]))
            self.assertEqual(sum(v > 0 for v in values), int(m["wins"]))
            self.assertEqual(sum(v < 0 for v in values), int(m["losses"]))
            self.assertEqual(values.count(0), int(m["flat"]))
            self.assertEqual(m["netR"], "ND")
            if values:
                self.assertAlmostEqual(sum(values), D(m["grossR"]), delta=D(".000001"))
            if len(values) > 1:
                self.assertAlmostEqual(sum(values) - max(values), D(m["withoutBestR"]), delta=D(".000001"))
        for x in records("pairs"):
            if x["shared"] == "False" or "ND" in (x["r0"], x["r1"]):
                self.assertEqual(x["delta"], "ND")
            else:
                self.assertAlmostEqual(D(x["r1"]) - D(x["r0"]), D(x["delta"]), delta=D(".00000002"))
