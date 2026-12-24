"""Synthetic checks only. No access to the R2 result directory."""
import hashlib
from datetime import date
from decimal import Decimal as D
from pathlib import Path
from types import SimpleNamespace
from unittest import TestCase
from unittest.mock import Mock

from tools.research import audit_nasdaq_v5_attribution as audit


class AttributionTests(TestCase):
    def test_censorship_is_not_a_flat_trade(self):
        sample = [SimpleNamespace(r=None, minutes=5)]
        self.assertEqual(audit.stats(sample), [1, 0, 0, 1, None, None, None, None, None, 5])
        sample.append(SimpleNamespace(r=D("0.5"), minutes=2))
        self.assertEqual(audit.stats(sample), [2, 1, 0, 1, D("0.5"), 0, D("0.5"), D("0.5"), 0, 7])

    def test_drawdown_from_zero_and_later_peak(self):
        self.assertEqual(audit.drawdown([-1, None, -1, 3]), 2)
        self.assertEqual(audit.drawdown([2, -1, None, -1, -1, 3]), 3)

    def test_exit_transitions(self):
        def trade(value):
            return SimpleNamespace(day="synthetic", r=value)

        for left, right, label in [(1, 2, "TP mayor"), (1, 1, "TP igual"), (1, -1, "TP → SL"),
                                   (-1, -1, "SL → SL"), (1, None, "Censura"), (None, None, "Censura")]:
            self.assertEqual(audit.transitions(trade(left), trade(right)), label)
        with self.assertRaises(ValueError):
            audit.transitions(trade(-1), trade(1))

    def test_calendar_includes_different_transition_weeks(self):
        self.assertEqual(audit.calendar_bounds(2024), (date(2024, 3, 10), date(2024, 11, 3),
                                                       date(2024, 3, 31), date(2024, 10, 27)))

    def test_wrong_digest_rejected_before_parsing(self):
        source = Mock(spec=Path)
        source.read_bytes.return_value = b"not json"
        with self.assertRaises(ValueError) as failure:
            audit.pinned(source, "0" * 64)
        self.assertEqual(failure.exception.args, (source.name,))

    def test_only_versioned_metadata_normalizes_line_endings(self):
        source = Mock(spec=Path)
        source.read_bytes.return_value = b"{}\r\n"
        digest = hashlib.sha256(b"{}\n").hexdigest()
        self.assertEqual(audit.pinned(source, digest, git_text=True), {})
        with self.assertRaises(ValueError):
            audit.pinned(source, digest)

    def test_same_price_is_insufficient(self):
        outcome = dict(direction="Bullish", realignmentId="r", entryUtc="t", availableAtUtc="s",
                       entryPrice=10, stopPivotId="p", stop=9, target=11)
        first = dict(key="x", priceRisk=1, outcome=outcome)
        changed = dict(first, outcome=dict(outcome, target=12))
        self.assertEqual(audit.identity(first), audit.identity(changed))
        for key in ("direction", "realignmentId", "entryUtc", "entryPrice", "stopPivotId", "stop", "availableAtUtc"):
            other = dict(first, outcome={**outcome, key: "changed"})
            self.assertNotEqual(audit.identity(first), audit.identity(other))

    def test_unpaired_open_is_masked_for_b_only(self):
        def row(day, value):
            return dict(day=day, sessionR=value, position=None)

        def pair(day, masked=False):
            value = None if masked else 0
            return dict(date=day, leftR=value, rightR=value, sameEntry=False, difference=value)

        days = [[row("d1", 0)] * 2 + [dict(row("d1", -1), position={"key": "b"})], [row("d2", 0)] * 3]
        full = dict(pairs=[pair("d1"), pair("d2")], observable=2, totalDifferenceR=0)
        masked = dict(pairs=[pair("d1", True), pair("d2")], observable=1, totalDifferenceR=0)
        window = dict(comparisons=[full, masked, masked])
        audit.validate_pairs(window, days, {"d1"})
        masked["pairs"][0]["difference"] = 0
        with self.assertRaises(ValueError):
            audit.validate_pairs(window, days, {"d1"})
