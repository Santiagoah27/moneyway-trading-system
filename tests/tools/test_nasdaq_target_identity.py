import unittest
from decimal import Decimal as D

from tools.research import compare_nasdaq_target_identity as study


def slot():
    return dict(reserved="2026-07-02T13:40:00+00:00", keys=["one", "two"], convergence="shared",
                reason="Terminal", outcome=dict(availableAtUtc="2026-07-02T13:40:00+00:00",
                    entryUtc="2026-07-02T13:41:00+00:00", entryEvidenceCloseUtc="2026-07-02T13:42:00+00:00",
                    entryPrice=D(100), direction="Bullish", stop=D(90), stopPivotId="hl", target=D(120),
                    realignmentId="first", targetReferenceIds=["hh"], grossR=D(2), status="TakeProfit"))


class TargetIdentityTests(unittest.TestCase):
    def test_delayed_opening_and_risk_are_mandatory(self):
        for field, value in [("entryUtc", slot()["reserved"]), ("stop", 100), ("target", 99)]:
            value_slot = slot()
            value_slot["outcome"][field] = value
            with self.assertRaises(ValueError):
                study.leg_row(study.MAIN, value_slot, 2)

    def test_split_with_uncertain_order_never_turns_into_flat(self):
        leg = dict(status="TakeProfit", through="13:45", reason="Touch", r=D(1), volume=D(".5"))
        second = dict(leg, status="Unresolved", reason="OrderUnknown", r=None)
        result = dict(status="Unresolved", legs=[leg, second], partialRealized=D(".5"), grossR=None)
        trial = study.leg_row("D+B1", slot(), 2, result)
        base = study.leg_row(study.MAIN, slot(), 2)
        pair = study.compare(base, trial, True)
        self.assertTrue(pair["shared"] and pair["unresolved"] and trial["ambiguous"])
        self.assertTrue(pair["censoredWinner"])
        self.assertIsNone(pair["delta"])
        self.assertIsNone(study.prior.metrics([trial])["grossR"])
        self.assertEqual(study.prior.metrics([trial])["realizedPartial"], D(".5"))
        with self.assertRaises(ValueError):
            study.leg_row("D+B1", slot(), 2, dict(result, grossR=D(0)))
        with self.assertRaises(ValueError):
            study.leg_row("D+B1", slot(), 2, dict(result, legs=[leg]))
        with self.assertRaises(ValueError):
            study.leg_row("D+B1", slot(), 2, dict(result, legs=[leg, leg], grossR=D(".5")))

    def test_break_even_and_extension_are_paired_only_with_equal_geometry(self):
        base = study.leg_row(study.MAIN, slot(), 2)
        leg = dict(status="TakeProfit", through="13:45", reason="Touch", r=D(1), volume=D(".5"))
        be = dict(leg, status="BreakEven", r=D(0))
        trial = study.leg_row("D+B2", slot(), 2, dict(status="Win", legs=[leg, be], grossR=D(".5")))
        pair = study.compare(base, trial, True)
        self.assertTrue(pair["positiveExtension"] and pair["preservedWinners"])
        self.assertFalse(pair["fullExtension"])
        self.assertEqual(pair["delta"], D("-1.5"))
        for field in study.FIELDS:
            altered = study.compare(base, dict(trial, **{field: "other"}), True)
            self.assertTrue(altered["removed"] and altered["added"] and altered["lostWinners"])
            self.assertIsNone(altered["delta"])
        self.assertEqual(study.paired([pair, altered])["delta"], D("-1.5"))

    def test_frozen_plan_and_contrasts(self):
        self.assertEqual(study.digest(study.pinned(study.DIR / "manifest.json", study.SCOPE)), study.SCOPE)
        pairs = list(study.contrasts())
        self.assertEqual(len(pairs), len(set(pairs)))
        self.assertTrue(all(x in study.ARMS and y in study.ARMS and x != y for x, y in pairs))
        self.assertEqual(len(study.ARMS), 16)
        for clock in study.CLOCKS:
            self.assertIn((clock + "-A", clock + "-B"), pairs)
        self.assertEqual(len(study.released(study.DIR, "baseline")), 90)

    def test_unchanged_reservation_is_not_an_opening(self):
        base = study.leg_row(study.MAIN, slot(), 2)
        veto = study.leg_row("Off-B", dict(slot(), outcome=None, reason="Invalidated"), 2)
        pair = study.compare(base, veto, True)
        self.assertTrue(pair["removed"] and pair["lostWinners"])
        self.assertFalse(pair["reservationChanged"])
        self.assertIsNone(pair["delta"])
        self.assertIsNone(study.prior.metrics([veto])["grossR"])
        self.assertEqual(study.prior.metrics([base])["positions"], 1)
