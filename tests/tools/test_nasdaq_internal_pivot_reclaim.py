"""Synthetic attribution and N/D semantics. No archive or replay."""
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/research/InternalPivotReclaim"))
from compare import category, delta


def sample(state, value=None, time="09:00", references="original"):
    return dict(x=dict(State=state, References=references), value=value,
                t=dict(Direction=0, EntryUtc=time), opened=state in ("Censored", "Resolved"),
                known=state in ("NoTrade", "Resolved"))


class PairedAccountingTests(unittest.TestCase):
    def test_absent_outcome_is_not_a_zero(self):
        win = sample("Resolved", 2)
        for state in ("NotEvaluable", "Censored"):
            unknown = sample(state)
            self.assertIsNone(delta(win, unknown))
            self.assertIsNone(delta(unknown, win))
            self.assertEqual("Unknown", category(sample("NoTrade"), unknown))

    def test_session_contribution_and_membership_are_separate(self):
        loss, abstain = sample("Resolved", -1), sample("NoTrade")
        self.assertEqual("Removed", category(loss, abstain))
        self.assertEqual("New", category(abstain, loss))
        self.assertEqual(1, delta(loss, abstain))
        self.assertEqual(-1, delta(abstain, loss))
        self.assertEqual(0, delta(abstain, abstain))
        self.assertIsNone(abstain["value"])

    def test_structural_identity_precedes_time_comparison(self):
        a, b = sample("Resolved", 1), sample("Resolved", 1, "09:05")
        self.assertEqual("Preserved", category(a, a))
        self.assertEqual("Earlier", category(b, a))
        self.assertEqual("Later", category(a, b))
        self.assertEqual("Replaced", category(a, sample("Resolved", 1, "08:50", "other")))
