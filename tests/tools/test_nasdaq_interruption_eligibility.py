"""Synthetic boundary tests only. No historical data or terminal access."""
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/research"))
import audit_nasdaq_interruption_eligibility as audit


def inventory(*gaps):
    data = bytearray([1]) * (audit.MIDNIGHT-audit.START)
    for minute in gaps:
        data[minute-audit.START] = 0
    return audit.classify("example", "C2", data)


def formation():
    bars = [(10, 7)]*72 + [(11, 7), (9, 5), (13, 8), (12, 8), (11, 6), (12, 8)]
    return [(9, high, low, 9) for high, low in bars for _ in range(5)]


class InterruptionTests(unittest.TestCase):
    def test_gap_known_at_close_and_no_restart(self):
        self.assertIsNone(audit.first_loss([1, 1]))
        self.assertEqual(audit.first_loss([1, 1, 0]), 122)
        self.assertEqual(audit.first_loss([1, 1, 0, 1]), 122)
        row = inventory(509, 520)
        self.assertEqual((row["firstGapOpen"], row["firstGapKnown"]), ("08:29", "08:30"))
        self.assertEqual((row["reason"], row["usableWindowM1"]), ("FormationBroken", 0))

    def test_opening_and_last_exclusive_close(self):
        self.assertEqual(inventory(510)["reason"], "DecisionInterrupted")
        self.assertEqual(inventory(658)["prefixStatus"], "NotEvaluable")
        self.assertEqual(inventory(658)["positiveM5"], 107)
        row = inventory(659)
        self.assertEqual((row["positiveM1"], row["positiveM5"]), (539, 107))
        self.assertEqual((row["prefixStatus"], row["firstTailGap"]), ("Eligible", "10:59"))

    def test_late_loss_keeps_earlier_cut(self):
        row = inventory(624)
        self.assertEqual((row["intactThrough"], row["usableWindowM1"]), ("10:24", 114))
        self.assertEqual(row["contiguousM5"], 100)
        self.assertEqual(row["positiveM5"], 106)
        self.assertEqual(inventory(624, 644)["intactThrough"], row["intactThrough"])

    def test_right_neighbor_and_dual_pivot(self):
        rows = formation()
        self.assertIsNone(audit.structural_cut(rows[:-1]))
        self.assertEqual(audit.structural_cut(rows)[0], 390)
        rows[-6] = (9, 14, 6, 9)
        self.assertIsNone(audit.structural_cut(rows))

    def test_first_failed_reclaim_is_terminal_on_both_directions(self):
        rows = formation() + [(10, 11, 8, 9), (9, 10, 8, 10), (10, 11, 8, 9)]
        mirror = [(20-o, 20-low, 20-high, 20-close) for o, high, low, close in rows]
        for prefix in (rows, mirror):
            self.assertEqual(audit.dependencies(prefix[:-1])[1], "ReclaimPending")
            state = ("08:30", "TerminalReclaimInterrupted", "08:33")
            self.assertEqual(audit.dependencies(prefix), state)
            self.assertEqual(audit.dependencies(prefix + [(9, 14, 5, 13)]), state)

    def test_contact_precedes_reclaim_and_delay_is_not_a_fill(self):
        rows = formation() + [(10, 11, 8, 9)]
        self.assertEqual(audit.dependencies(rows + [(9, 13, 8, 12)])[1], "TerminalReferenceContact")
        rows.append((9, 12, 8, 12))
        self.assertEqual(audit.dependencies(rows)[1], "DelayPending")
        self.assertEqual(audit.dependencies(rows + [(10, 11, 9, 10)])[1], "OpeningEvidencePending")

    def test_loss_does_not_reverse_known_decisions(self):
        decide = audit.disposition
        self.assertEqual(decide(interrupted=True), "NotEvaluable")
        self.assertEqual(decide(interrupted=True, no_trade=True), "NoTrade")
        self.assertEqual(decide(interrupted=True, entered=True), "Censored")
        self.assertEqual(decide(horizon=True, entered=True), "Censored")
        self.assertEqual(decide(interrupted=True, entered=True, settled=True), "Resolved")
        self.assertEqual(decide(entered=True), "Open")
        with self.assertRaises(RuntimeError):
            decide(entered=True, no_trade=True)

    def test_partial_decision_never_changes_fixed_mask(self):
        row = inventory(624)
        cuts = [dict(dayBogota="example", side=s, state="TerminalReclaimInterrupted",
                     establishedAt="10:06") for s in ("BID", "ASK")]
        self.assertEqual(audit.incidents([row], cuts)[0]["decisionAtGap"], "NoTrade")
        self.assertEqual(row["prefixStatus"], "NotEvaluable")
        cuts[0]["state"] = "StructurePending"
        self.assertEqual(audit.incidents([row], cuts)[0]["decisionAtGap"], "NotEvaluable")


if __name__ == "__main__":
    unittest.main()
