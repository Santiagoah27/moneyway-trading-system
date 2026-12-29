"""Synthetic prices only, plus the pinned ET calendars. No archive read."""
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/research"))
import nasdaq_closing_pressure as m


def bar(close=101):
    return (100, max(close, 102), min(98, close), close, 100.25, close+.50)


def row(sign=1, early=-1, end=102, gaps=()):
    path = [bar()]*28+[bar(end)]
    for i in gaps:
        path[i] = None
    return m.measure(100, bar(100+early) if early is not None else None,
                     bar(100+sign) if sign is not None else None, path)


class Pressure(unittest.TestCase):
    def test_calendar_and_contract(self):
        m.validate_calendar([list(m.calendar(x)) for x in (True, False)])
        self.assertEqual(m.PIN, m.lf(m.DOC/"contract.md"))

    def test_timestamp_selection_and_previous(self):
        dates = ["2019-07-03", "2019-07-04", "2019-07-05", "2019-07-08", "2019-07-09"]
        days = [(d, m.fs.schedule(d)[0], n) for d, n in zip(dates, [210, 0, 390, 390, 390])]
        data = dict.fromkeys(m.needed(days), bar(100))
        t = days[2][1]+360*m.MIN
        data[t-m.MIN] = bar(99)
        data[t] = bar(105)  # delay minute cannot determine side
        data[t+m.MIN] = (200, 203, 198, 201, 201, 202)
        data[t+29*m.MIN] = None
        a, b, c, d, e = m.assess(days, data, "test")
        self.assertIn("16:30:", a["decisionUtc"])
        self.assertEqual(("MissingSignal", "Closed", "SELL"), (a["state"], b["state"], c["side"]))
        self.assertEqual(a["day"], c["prior"])
        self.assertEqual(("Censored", "MissingSignal", "Abstain"), (c["state"], d["state"], e["state"]))
        self.assertIn("19:31:", c["entryUtc"])
        data[t+29*m.MIN] = bar(201)
        changed = list(m.assess(days, data, "test"))[2]
        self.assertEqual(c["side"], changed["side"])
        self.assertEqual(-75, changed["adjusted"])

    def test_side_and_no_morning_filter(self):
        for initial, expected in ((None, "Unknown"), (0, "Flat"), (-1, "Disagree"), (1, "Agree")):
            r = row(early=initial)
            self.assertEqual((expected, 200, 175), (r["group"], r["gross"], r["adjusted"]))
        self.assertEqual(-250, row(-1)["adjusted"])
        self.assertEqual(150, row(-1, end=98)["adjusted"])
        self.assertEqual(-250, row()["initialAdjusted"])

    def test_partial_paths(self):
        for args, state in [(dict(sign=None), "MissingSignal"), (dict(sign=0), "Abstain"),
                            (dict(gaps=[0]), "MissingEntry"), (dict(gaps=[28]), "Censored")]:
            r = row(**args)
            self.assertEqual(state, r["state"])
            self.assertIsNone(r["adjusted"])
        r = row(gaps=[3])
        self.assertEqual(175, r["adjusted"])
        self.assertIsNone(r["mfe"])
        self.assertEqual((200, 200), (row()["mfe"], row()["mae"]))

    def test_cost_and_denominators(self):
        rows = [row(), row(-1, 1, 98), row(0), row(None), row(gaps=[0]), row(gaps=[-1])]
        result = m.summarize("x", [dict(r, minutes=390) for r in rows])
        self.assertEqual((6, 3, 4, 2), tuple(result[k] for k in ("opened", "known", "signals", "resolved")))
        self.assertEqual((50, 50), (result["coveragePct"], result["resolutionPct"]))
        for extra in [0, 1, 2]:
            comp = m.compare("x", rows, extra)
            self.assertAlmostEqual((325-2*extra)/3, comp["sessionBp"])
            self.assertEqual(-37.5-extra, comp["mixBp"])
            self.assertEqual(200, comp["deltaBp"])
            self.assertEqual(-237.5-extra, comp["morningBp"])

    def test_zero_activity_and_corruption(self):
        self.assertIsNone(m.quote(b"0,1,2,1,1,0", b"0,2,3,2,2,1", 0))
        for bad in (b"0,1,1,1,1,1", b"0,3,2,2,2,1", b"1,2,3,2,2,1"):
            with self.assertRaises(RuntimeError):
                m.quote(b"0,2,2,2,2,1", bad, 0)

    def test_resampling(self):
        parts = [[row(), row(-1, 1, 98), row(0)]*6]*2
        point = m.compare("test", sum(parts, []), 0)
        def draws():
            return list(m.bootstrap(parts, point, lambda: None, reps=100))
        actual = draws()
        self.assertEqual(actual, draws())
        self.assertEqual(4, len(actual))
        self.assertTrue(all(i["defined"] == 100 and i["lower95"] > 0 for i in actual))

    def test_synthetic_full_inventory(self):
        parts = []
        for archive, early in zip(m.ARCHIVES, (True, False)):
            days = list(m.calendar(early))
            data = dict.fromkeys(m.needed(days), bar(100))
            for day, start, n in days:
                if n:
                    data[start+(n-31)*m.MIN] = bar(102)
            parts.append(list(m.assess(days, data, archive)))
        from unittest.mock import patch
        original = m.bootstrap
        with patch.object(m, "bootstrap", lambda *args: original(*args, reps=20)):
            tables, ledger, result = m.reports(parts, lambda: None)
        self.assertEqual(2088, len(ledger.splitlines()))
        self.assertEqual(4, len(tables))
        self.assertEqual("EconomicOrStabilityVeto", result["decision"])


if __name__ == "__main__":
    unittest.main()
