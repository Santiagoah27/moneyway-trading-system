"""Synthetic full-session tests. No historical prices or remote calls."""
from pathlib import Path
import sys
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/research"))
import nasdaq_full_session as m


def tails(end=101):
    return [(100, 102, 97, 100, 100.1, 100.2)]*29+[(100, 103, 99, end, 100.1, end+.2)]


def sample(side="BUY", gaps=(), end=101):
    return dict(side=side, **m.measure(side, tails(end), [i not in gaps for i in range(30)]))


class FullSessionTests(unittest.TestCase):
    def test_clock(self):
        for d, expected in [("2019-03-08", "09:30 10:00 15:30 16:00"),
                            ("2019-03-11", "08:30 09:00 14:30 15:00"),
                            ("2020-11-02", "09:30 10:00 15:30 16:00"),
                            ("2019-07-03", "08:30 09:00 11:30 12:00"),
                            ("2021-11-26", "09:30 10:00 12:30 13:00")]:
            self.assertEqual(" ".join(m.clock(d, t) for t in m.schedule(d)), expected)

    def test_previous_regular_close_and_causal_signal(self):
        days = ["2019-07-03", "2019-07-04", "2019-07-05", "2019-07-08"]
        calendar = [dict(dayBogota=day, cycle="C2") for day in days]
        data = {}
        for day in days:
            if day in m.CLOSED:
                continue
            _, known, entry, close = m.schedule(day)
            data[known-m.c.MINUTE] = (0, 0, 0, 102)
            data.update(zip(range(entry, close, m.c.MINUTE), tails(), strict=True))
        with patch.object(m, "window", return_value=bytearray([1]*390)):
            rows = m.assess(calendar, data, None)
            self.assertEqual(rows[0]["state"], "MissingSignal")
            self.assertEqual(rows[1]["state"], "Closed")
            self.assertEqual(rows[2]["previousDay"], days[0])
            self.assertEqual(rows[2]["side"], "BUY")
            last = m.schedule(days[2])[-1]-m.c.MINUTE
            data[last] = tails(103)[-1]
            changed = m.assess(calendar, data, None)
            self.assertEqual(changed[2]["side"], "BUY")
            self.assertEqual(changed[3]["side"], "SELL")
        valid = bytearray([1]*390)
        with patch.object(m, "window", side_effect=[valid, valid[:-1]+b"\0", valid]):
            rows = m.assess(calendar, data, None)
            self.assertEqual(rows[2]["state"], "Censored")
            self.assertEqual(rows[3]["state"], "MissingSignal")

    def test_sign_and_abstention(self):
        self.assertEqual(m.signal(1, 1), "Flat")
        self.assertEqual(m.signal(1, 1.0000000001), "BUY")
        self.assertEqual(m.signal(1, None), "Unknown")
        self.assertIsNone(sample("Flat")["adjusted"])
        self.assertEqual(sample("Flat")["market"], 100)

    def test_entry_exit_spread_and_excursions(self):
        for side, values in [("BUY", (100, 90, 10, 300, 300)), ("SELL", (-100, -120, 20, 300, 300))]:
            row = sample(side)
            for name, expected in zip(("gross", "adjusted", "spread", "mfe", "mae"), values, strict=True):
                self.assertAlmostEqual(row[name], expected)
        with self.assertRaises(RuntimeError):
            m.measure("BUY", tails()[:29], bytes([1])*30)

    def test_interior_gap_preserves_observed_endpoints(self):
        row = sample(gaps=[12])
        self.assertEqual(row["adjusted"], sample()["adjusted"])
        self.assertIsNone(row["mae"])
        self.assertIsNone(row["mfe"])
        self.assertEqual(sample(gaps=[0])["state"], "MissingEntry")
        self.assertEqual(sample(gaps=[29])["entered"], 1)
        self.assertIsNone(sample(gaps=[29])["adjusted"])

    def test_halt_inside_not_after_opening_window(self):
        day = "2020-03-18"
        with patch.object(m.c, "FIRST", m.schedule(day)[0]):
            mask = m.window(day, bytes([1])*390)
        self.assertEqual(mask.count(0), 16)
        self.assertTrue(all(mask[:30]) and all(mask[-30:]))

    def test_matched_mix_and_draws(self):
        rows = [sample(), sample("SELL", end=99), sample("Unknown"), sample(gaps=[29])]
        out = m.contrast(m.components(rows).sum(axis=0))
        self.assertAlmostEqual(out["adjustedBp"], 85)
        self.assertAlmostEqual(out["mixtureBp"], -15)
        self.assertAlmostEqual(out["incrementalBp"], 100)
        self.assertAlmostEqual(m.contrast(m.components([sample()]).sum(axis=0))["incrementalBp"], 0)
        self.assertEqual(list(m.bootstrap(rows*5, 5, 50)), list(m.bootstrap(rows*5, 5, 50)))
        self.assertEqual(list(m.bootstrap([sample("Flat")]*11, 10, 50))[0]["undefined"], 50)

    def test_stress_preserves_original(self):
        rows = [dict(day=str(i), **sample(end=end)) for i, end in enumerate((102, 100, 99, 102))]
        outputs = list(m.stress(rows))
        self.assertEqual(outputs[2]["omitted"], "0")
        self.assertEqual(outputs[3]["n"], 1)
        self.assertAlmostEqual(outputs[3]["meanBp"], -110)
        self.assertEqual(len(rows), 4)

    def test_decision_conjunction(self):
        stats = [dict(period=x, model="adjusted", meanBp=1) for x in ("C2", "C3", "C4", "Regular-EDT", "Regular-EST")]
        bounds = [dict(period="All", metric=x, low95=1) for x in ("adjustedBp", "incrementalBp") for _ in range(2)]
        stress = [dict(period="All", extraBp=a, removed=b, meanBp=1) for a, b in ((2, 0), (0, 3))]
        self.assertEqual(m.decision(stats, bounds, stress), "RiskResearchOnly")
        bounds[-1]["low95"] = 0
        self.assertEqual(m.decision(stats, bounds, stress), "Reject")
