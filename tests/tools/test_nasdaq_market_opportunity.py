"""Synthetic tests only. No historical data or execution."""
from datetime import datetime, timezone
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/research"))
import nasdaq_market_opportunity as m


def window(first=99, end=102, inactive=()):
    bids = [(100, 100, 100, 100, 1)]*150
    bids[0] = (first, 120, 80, 100, 1)
    bids[5] = (100, 104, 97, 101, 1)
    bids[-1] = (100, max(end, 100), min(end, 100), end, 1)
    asks = [(o+1, h+1, l+1, c+1, 1) for o, h, l, c, _ in bids]
    active = bytes(i not in inactive for i in range(150))
    return bids, asks, active


def sample(*args, **kwargs):
    return m.observe("2020-03-12", "C3", *window(*args, **kwargs))


class MarketOpportunityTests(unittest.TestCase):
    def test_clock_and_horizon(self):
        for day in ("2018-12-03", "2020-03-09", "2021-07-01", "2021-11-30"):
            stamp = m.start(day)
            for offset, expected in [(0, "13:30"), (5, "13:35"), (149, "15:59"), (150, "16:00")]:
                self.assertEqual(datetime.fromtimestamp(stamp/1000+offset*60, timezone.utc).strftime("%H:%M"),
                                 expected)
        b, a, active = window()
        for n in (149, 151):
            with self.assertRaises(RuntimeError):
                m.observe("x", "x", (b+b)[:n], (a+a)[:n], (active+active)[:n])

    def test_first_closed_candle_only(self):
        b, _, active = window()
        self.assertEqual(m.initial(b[:5], active[:5]), 1)
        with self.assertRaises(RuntimeError):
            m.initial(b[:6], active[:6])
        self.assertEqual(sample(end=85)["direction"], "BUY")
        self.assertEqual(sample(first=101, end=112)["direction"], "SELL")
        self.assertEqual(sample(first=100)["direction"], "Neutral")
        self.assertIsNone(sample(first=100)["orientedBp"])

    def test_post_extremes_and_side(self):
        for first, expected in [(99, (200, 400, 300)), (101, (-200, 300, 400))]:
            row = sample(first)
            self.assertEqual(tuple(row[k] for k in ("orientedBp", "favorableBp", "adverseBp")), expected)
            self.assertEqual(row["spreadPoints"], 1)
            self.assertEqual(row["spreadBp"], 100)

    def test_missing_information_stays_local(self):
        for i in (5, 80, 149):
            r = sample(inactive=[i])
            self.assertEqual(r["direction"], "BUY")
            self.assertIsNone(r["marketBp"])
            self.assertIsNone(r["favorableBp"])
        self.assertEqual(sample(inactive=[0])["marketBp"], 200)
        self.assertEqual(sample(inactive=[0])["direction"], "Unknown")
        self.assertIsNone(sample(inactive=[4])["marketBp"])
        s = m.summary([sample(), sample(inactive=[1]), sample(inactive=[9]), sample(100), sample(end=100)])
        self.assertEqual([s[k] for k in ("dates", "marketKnown", "paired", "tie", "missingAfterDirection")],
                         [5, 4, 2, 1, 1])
        self.assertEqual(s["continuityPct"], 50.)

    def test_drift_and_independence(self):
        rows = [sample(), sample(), sample(), sample(101)]
        self.assertEqual(m.summary(rows)["continuityPct"], 75.)
        for k in ("excessPp", "gainOverDriftBp"):
            self.assertEqual(m.summary(rows)[k], 0)
        balanced = m.summary([sample(), sample(101, 98)])
        self.assertEqual(balanced["excessPp"], 50.)
        self.assertEqual(balanced["gainOverDriftBp"], 200.)

    def test_extreme_ties_keep_original(self):
        rows = [dict(sample(end=x), day=str(i)) for i, x in enumerate([102, 99, 102, 100])]
        variants = list(m.sensitivity(rows))
        self.assertEqual([x["datesRemoved"] for x in variants], ["-", "0", "1", "0,1"])
        self.assertEqual([x["paired"] for x in variants], [4, 3, 3, 2])
        self.assertEqual(len(rows), 4)

    def test_blocks_and_unknowns(self):
        rows = [sample(), sample(101, 98), sample(inactive=[5])]*6
        for length in (5, 10):
            a = list(m.bootstrap(rows, length, 80))
            self.assertEqual(a, list(m.bootstrap(rows, length, 80)))
            self.assertEqual(a[0]["low95"], 100.)
            missing = list(m.bootstrap([sample(inactive=[6])]*18, length, 80))
            self.assertEqual(missing[0]["undefined"], 80)
            self.assertIsNone(missing[0]["low95"])
