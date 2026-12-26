import csv
import json
import unittest
from decimal import Decimal as D

from tools.research import compare_nasdaq_entry_risk as er


class EntryRiskTests(unittest.TestCase):
    def test_exposure_cost_capacity_and_censored_denominators(self):
        def row(result, risk, entry=True):
            return dict(opened=entry, risk=D(risk), candidates=2, covered=True, r=result, action=None,
                        rewardRisk=2, partial=None, points=None if result is None else result * risk,
                        mfe=2, mae=-1, ambiguous=False)
        m = er.metrics([row(None, 10, False), row(None, 10), row(D(2), 10), row(D(-1), 5)])
        self.assertEqual((m["sessions"], m["positions"], m["incomplete"]), (4, 3, 1))
        self.assertEqual(m["positionPerCandidate"], D("0.375"))
        self.assertEqual(m["knownRPerEligible"], D("0.25"))
        self.assertEqual(m["perSessionR"], D(1)/3)
        self.assertEqual(m["constantPointCostCapacity"], D(1)/D(".3"))
        self.assertEqual(m["withoutBestR"], -1)
        self.assertEqual(m["points"], 15)
        self.assertIsNone(er.metrics([row(None, 5)])["grossR"])
        self.assertIsNone(er.metrics([row(-1, 5)])["constantPointCostCapacity"])

    def test_repricing_does_not_erase_winners_or_unresolved_pairs(self):
        x = dict(arm="A2", entry="t", price=100, buy=True, target=112, key="q", risk=6, stopId="one",
                 volumeRatio=1, grossR=2, points=12, through="t2", lossAt=None, phase=None, action=None, fill=112)
        y = dict(x, arm="F2-B", risk=12, volumeRatio=D("0.5"), grossR=1, stopId="two")
        pair = er.pair({}, "Extension", x, y)
        self.assertEqual((pair["delta"], pair["pointDelta"]), (-1, 0))
        self.assertTrue(pair["winRetained"] and pair["worse"])
        unknown = er.pair({}, "Extension", x, dict(y, grossR=None, points=None))
        self.assertTrue(unknown["winCensored"])
        self.assertFalse(unknown["winLost"])
        self.assertIsNone(er.paired([unknown])["delta"])
        self.assertRaises(ValueError, er.pair, {}, "Extension", x, dict(y, key="z"))

    def test_frozen_scope_preserves_session_pins_and_limits(self):
        data = (er.DIR / "manifest.json").read_bytes().replace(b"\r\n", b"\n")
        self.assertEqual(er.digest(data), er.SCOPE)
        plan = json.loads(data)
        for name, k in (("phase-1.md", "attribution"), ("protocol.md", "protocol")):
            er.attribution.pinned(er.DIR / name, plan[k])
        previous = json.loads((er.seal.DIR / "manifest.json").read_bytes())
        self.assertEqual(plan["control"], er.prior.SCOPE)
        self.assertEqual(len(plan["sessions"]), 583)
        for old, new in zip(previous["sessions"], plan["sessions"], strict=True):
            self.assertEqual(len(new.pop("profitSha256")), 64)
            self.assertEqual(new, old)
        self.assertFalse(plan["independent"] or plan["brokerExecution"] or plan["canonicalAdmission"])
        self.assertEqual(plan["passes"], 2)
        self.assertRaises(ValueError, next, er.evidence("alternate", plan))

    def test_preliminary_attribution_reconciles_gross_and_net_counts(self):
        with (er.DIR / "attribution.tsv").open(encoding="utf-8") as f:
            rows = [x for x in csv.DictReader(f, delimiter="\t") if x["window"] == "1100"]
        flags = [(x["v4Open"] == "True", x["bOpen"] == "True") for x in rows]
        self.assertEqual((flags.count((True, True)), flags.count((False, True)), flags.count((True, False))),
                         (36, 27, 4))
        self.assertEqual(sum(x["mechanism"] == "TargetOnly" for x in rows), 13)
        self.assertTrue(all(x["pairedDelta"] == "ND" for x in rows if x["v4Open"] != x["bOpen"]))

    def test_development_keeps_every_control_and_reconciles_published_pairs(self):
        def table(name, window):
            with (er.DIR / f"development-{name}.tsv").open(encoding="utf-8") as f:
                return [r for r in csv.DictReader(f, delimiter="\t") if r["window"] == window]

        for window in ("1100", "1130"):
            exits = table("exits", window)
            candidates = table("candidates", window)
            self.assertEqual(len(table("ablation", window)), 75)
            self.assertEqual(len(candidates), 152)
            for row in table("metrics", window):
                arm = row["arm"]
                chosen = [e for e in exits if e["arm"] == arm]
                resolved = [D(e["grossR"]) for e in chosen if e["grossR"] != "ND"]
                self.assertEqual(int(row["sessions"]), 75)
                self.assertEqual(int(row["positions"]), len(chosen))
                self.assertEqual(len(chosen) - len(resolved), int(row["incomplete"]))
                self.assertAlmostEqual(sum(resolved), D(row["grossR"]), delta=D("0.000001"))
                if arm in er.PAIRS:
                    fields = ("day", "key", "entry", "price", "target")
                    def openings(label):
                        return [tuple(e[k] for k in fields) for e in exits if e["arm"] == label]
                    self.assertEqual(openings(arm), openings(er.PAIRS[arm]))
            self.assertEqual(sum(x["retest"] == "DirectTarget" for x in table("positions", window)), 3)
