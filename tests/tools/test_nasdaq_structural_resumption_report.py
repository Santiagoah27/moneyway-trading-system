"""Synthetic accounting only. No raw files or real replay."""
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/research/StructuralResumption"))
import report


def example(value=None, known=True, opened=False):
    return dict(value=value, main=True, known=known, opened=opened or value is not None)


class ReportTests(unittest.TestCase):
    def test_missing_outcomes_have_no_return(self):
        result = report.stats([example(-1), example(), example(.5), example(None, False),
                               example(None, False, True)])
        self.assertEqual((3, 2, 1, 1), tuple(result[k] for k in ("K", "U", "abstain", "censored")))
        self.assertAlmostEqual(-.5/3, result["observed"])
        self.assertEqual(-.25, result["perTrade"])
        self.assertEqual(.25, result["breakEvenUnknown"])
        self.assertEqual(.5, result["PF"])
        self.assertEqual(1, result["DD"])
        self.assertIsNone(report.stats([example(None, False)])["S"])

    def test_drawdown_starts_at_zero_and_streaks_count_closures(self):
        result = report.stats([example(-1), example(2), example(-1), example(), example(-1)])
        self.assertEqual(2, result["DD"])
        self.assertEqual(2, result["losingRun"])
        self.assertIsNone(report.stats([example()])["perTrade"])

    def test_same_block_draws_preserve_calendar_and_undefined_replicates(self):
        rows = [example(1), example(-1), example(), example(None, False), example(2)]
        rows[2]["main"] = False
        out = report.bootstrap(rows, 5, 10)
        self.assertEqual(1, len({r["startsSha256"] for r in out}))
        self.assertEqual(2/3, out[0]["low95"])
        self.assertEqual(.5, out[4]["high95"])
        self.assertEqual(10, report.bootstrap([example()]*5, 5, 10)[1]["undefined"])
