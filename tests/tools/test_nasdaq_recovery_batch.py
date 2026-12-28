"""Synthetic events only. No file access to historical prices."""
from datetime import datetime, timezone
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/research"))
import nasdaq_recovery_batch as batch


def sample(arm="A", previous=99, changes=None, gaps=(), day="2019-10-10"):
    bids = [(100, 100, 100, 100)]*7
    for i, bar in (changes or {}).items():
        bids[i] = bar
    asks = [tuple(x+.1 for x in bar) for bar in bids]
    return batch.measure(arm, day, bids, asks, [i not in gaps for i in range(7)], previous)


class RecoveryTests(unittest.TestCase):
    def test_calendar(self):
        def clocks(day):
            return [datetime.fromtimestamp(t/1000, timezone.utc).strftime("%H:%M") for t in batch.bounds(day)]
        self.assertEqual(clocks("2019-03-08"), ["14:30", "16:00", "21:00"])
        self.assertEqual(clocks("2019-03-11"), ["13:30", "16:00", "20:00"])
        self.assertEqual(clocks("2020-10-30")[0], "13:30")
        self.assertEqual(clocks("2020-11-02")[0], "14:30")
        self.assertEqual(clocks("2019-07-03")[-1], "17:00")
        self.assertEqual(clocks("2021-11-26")[-1], "18:00")
        self.assertIn("2018-12-05", batch.CLOSED)
        self.assertEqual(len(batch.CLOSED), 28)

    def test_log_gap_and_no_fallback(self):
        self.assertEqual(batch.gap(100.2, 100), 0)
        self.assertEqual(batch.gap(99.8, 100), 1)
        self.assertEqual(sample(previous=None)["reason"], "PreviousClose")
        self.assertEqual(sample(previous=100, gaps=[2])["state"], "NoEvent")
        self.assertEqual(sample(previous=101)["side"], "BUY")
        self.assertEqual(sample()["side"], "SELL")

    def test_spread_and_excursions(self):
        bars = {1: (100, 120, 80, 100), 6: (100, 102, 97, 101)}
        for prev, expected in [(101, (100, 90, 200, 300)), (99, (-100, -110, 300, 200))]:
            row = sample(previous=prev, changes=bars)
            self.assertEqual((row["signal"], row["entry"], row["known"]), (1, 2, 7))
            for field, x in zip(("gross", "spreadAdjusted", "favorable", "adverse"), expected):
                self.assertAlmostEqual(row[field], x)

    def test_expansion_and_order(self):
        self.assertEqual(sample("B", changes={0: (100, 100.5, 100, 100)})["state"], "NoEvent")
        self.assertEqual(sample("B", changes={0: (100, 101, 99, 100)})["reason"], "DoubleTouch")
        self.assertEqual(sample("B", changes={1: (99, 101, 99, 100)})["side"], "SELL")
        self.assertEqual(sample("B", changes={0: (100, 101, 100, 100), 2: (100, 100, 99, 99)})["side"], "BUY")
        self.assertEqual(batch.expansion((100, 101, 100), 101, 99), 1)

    def test_last_possible_entry(self):
        late = (100, 101, 100, 101)
        self.assertEqual(sample("B", changes={4: late})["entry"], 6)
        self.assertEqual(sample("B", changes={5: late})["state"], "NoEvent")
        self.assertEqual(sample("B", gaps=[4])["state"], "Unknown")
        self.assertEqual(sample("B", gaps=[5])["state"], "NoEvent")

    def test_causal_interruptions(self):
        for i in (0, 1, 2):
            r = sample(gaps=[i])
            self.assertEqual(r["state"], "Unknown")
            self.assertEqual(r["signal"], None if not i else 1)
            self.assertIsNone(r["entry"])
        for i in (3, 6):
            r = sample(gaps=[i])
            self.assertEqual((r["entry"], r["state"], r["spreadAdjusted"]), (2, "Censored", None))
        self.assertEqual(sample(day="2020-03-16")["state"], "Unknown")
        self.assertEqual(sample(day="2020-03-09")["state"], "Censored")

    def test_aggregate_and_blocks(self):
        self.assertEqual(batch.economic([-2, 1, -2, 3]),
                         dict(meanBp=0, sumBp=0, pf=1, ddBp=3))
        self.assertIsNone(batch.economic([])["sumBp"])
        rows = [dict(day=str(i), A=sample(), B=sample("B")) for i in range(12)]
        rows[0]["A"] = sample(gaps=[5])
        out = list(batch.bootstrap(rows, 5, 100))
        self.assertEqual(out, list(batch.bootstrap(rows, 5, 100)))
        self.assertAlmostEqual(out[0]["lowerBp"], -10)
        self.assertEqual(out[1]["undefined"], 100)
        self.assertEqual(list(batch.summarize(rows, "A"))[0]["censored"], 1)
        self.assertEqual(list(batch.sensitivities(rows, "A"))[-1]["n"], 8)

    def test_two_arm_decision(self):
        annual = [dict(period=p, arm=a, model="spreadAdjusted", meanBp=1.)
                  for p in ("C2", "C3", "C4") for a in batch.ARMS]
        stress = [dict(period="All", arm=a, meanBp=1., removed=k, extraBp=x)
                  for a in batch.ARMS for k, x in [(0, 2), (3, 0)]]
        limits = [dict(period="All", arm=a, lowerBp=1.) for a in batch.ARMS for _ in range(2)]
        self.assertEqual(batch.decision(annual, stress, limits), "Close")

        limits[0]["lowerBp"] = -.1
        self.assertEqual(batch.decision(annual, stress, limits), "B")
        annual[1]["meanBp"] = -1
        self.assertEqual(batch.decision(annual, stress, limits), "Close")

    def test_winter_close_after_utc_block_boundary(self):
        day = "2018-12-19"
        last = batch.c.stamp(day + "T20:59Z")
        mask = {(last-batch.c.FIRST)//60000: True}
        prior = (last-60*60000, [b"bad"])
        current = (last-59*60000, [b"bad"]*59 + [f"{last},1,2,1,2,1".encode()])
        self.assertEqual(batch.prior_close(day, [prior, current], mask), 2.)
        self.assertIsNone(batch.prior_close(None, [], mask))
        self.assertIsNone(batch.prior_close(day, [current], dict.fromkeys(mask, False)))
        with self.assertRaises(RuntimeError):
            batch.prior_close(day, [prior], mask)
