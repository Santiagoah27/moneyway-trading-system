"""Synthetic contract checks. No access to the archive or protected populations."""
from fractions import Fraction as F
from pathlib import Path
import sys
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/research"))
import nasdaq_opening_range_state as m


def example(gaps=(), last=120):
    days = ["2019-07-03", "2019-07-04", "2019-07-05", "2019-07-08", "2019-07-09"]
    calendar = [dict(cycle="C2", dayBogota=d) for d in days]
    data, masks = {}, {}
    for i, day in enumerate(days):
        if day in m.CLOSED:
            continue
        first, known, _, close = m.schedule(day)
        mask = masks[day] = bytearray([1]*((close-first)//m.c.MINUTE))
        if i == 2:
            for gap in gaps:
                mask[gap] = 0
        for t in range(first, known, m.c.MINUTE):
            data[t] = tuple(map(F, (100, 102+i, 99, 100, 101)))
        data[close-m.c.MINUTE] = (0, 0, 0, F(last), F(last+1))
    with patch.object(m, "window", side_effect=lambda day, _: masks[day]):
        return m.assess(calendar, data, None)


def row(i, state, y):
    return dict(day=f"2020-{i:02}-01", state=state, y=y, up=int(i % 3 == 0), flat=0,
                d=10, s=None if y is None else 10-y, session="Regular",
                status="MissingClose" if y is None else "Observed")


class OpeningStateTests(unittest.TestCase):
    def test_dst_and_early_session(self):
        for d, clocks in [("2019-03-08", ("10:00", "16:00")), ("2019-03-11", ("09:00", "15:00")),
                          ("2020-11-27", ("10:00", "13:00")), ("2019-07-03", ("09:00", "12:00"))]:
            _, known, _, end = m.schedule(d)
            self.assertEqual((m.clock(d, known), m.clock(d, end)), clocks)

    def test_overnight_and_closure(self):
        rows = example()
        self.assertEqual([r["state"] for r in rows[:3]], ["MissingPrior", "Closed", "High"])
        self.assertEqual(rows[2]["previousDay"], "2019-07-03")
        self.assertEqual(rows[2]["knownUtc"], "2019-07-05T14:00:00+00:00")

    def test_never_skip_unobserved_prior(self):
        for gap in (0, 15, 29):
            rows = example([gap])
            self.assertEqual([r["state"] for r in rows[2:]], ["MissingOpening", "MissingPrior", "High"])

    def test_no_future_information(self):
        good, other, missing = example(), example([30], 90), example([-1])
        for rows in (good, other, missing):
            self.assertEqual(rows[2]["state"], "High")
            self.assertEqual(rows[3]["state"], "High")
        self.assertEqual(other[2]["gapsInterior"], 1)
        self.assertEqual(other[2]["up"], 0)
        self.assertEqual(good[2]["up"], 1)
        self.assertIsNone(missing[2]["y"])
        self.assertEqual(missing[2]["status"], "MissingClose")

    def test_exact_normalization_and_tie(self):
        bars = [(F(200), F(205), F(199))]*30
        self.assertEqual(m.opening(bars, [1]*30, F(3, 100)), (F(3, 100), "Reference"))
        with self.assertRaises(RuntimeError):
            m.opening(bars[:-1], [1]*29, None)

    def test_absolute_net_displacement_not_extremes(self):
        self.assertEqual(m.label((100, 102), (95, 96))["y"], 300)
        self.assertEqual(m.label((100, 101), (105, 107))["y"], 300)
        self.assertEqual(m.label((100, 101), (100, 102)),
                         dict(d=0, s=200, y=-200, up=0, flat=1))
        with self.assertRaises(RuntimeError):
            m.label((100, 101), (105, 104))

    def test_removals_keep_state_and_first_tie(self):
        rows = [row(1, "High", 4), row(2, "Reference", -4), row(3, "High", 3), row(4, "Reference", 1)]
        day, month = m.removals(rows)
        self.assertEqual((day["removed"], month["removed"]), ("2020-01-01", "2020-01"))
        self.assertEqual(day["delta_y"], 4.5)
        self.assertEqual(len(rows), 4)

    def test_bootstrap_matches_direct_sampling_with_missing(self):
        rows = [row(i, "High" if i % 2 else "Reference", i if i != 4 else None) for i in range(1, 12)]
        rng = m.np.random.Generator(m.np.random.PCG64(20261203))
        expected = []
        for starts in rng.integers(0, 7, (267, 3), dtype=m.np.int32):
            h, r = m.split([a for i in starts for a in rows[i:i+5]][:11])
            expected.append([scale*(sum(t[k] for t in h)/len(h)-sum(t[k] for t in r)/len(r))
                             for scale, k in ((1, "y"), (100, "up"))])
        with patch.object(m.monitor, "resources"):
            m.np.testing.assert_allclose(m.draws(rows, 5, 267), expected, atol=1e-12)

    def test_basic_interval_and_fail_closed(self):
        self.assertEqual(m.interval(7, m.np.arange(1, 21), .05), (-5, 13))
        self.assertEqual(m.interval(7, m.np.array([2, m.np.nan]), .05), (None, None))

    def test_gate_order(self):
        periods = [dict(period=p, delta_y=3, delta_rate=-1, delta_absolute=3) for p in ("All","C2","C3","C4")]
        cuts = [dict(delta_y=1), dict(delta_y=2)]
        intervals = [dict(metric=k, lower=l, upper=u, undefined=0)
                     for k, l, u in (("delta_y", 1, 5), ("delta_rate", -2, -.1)) for _ in range(2)]
        self.assertEqual(m.decision(periods, cuts, intervals), ("ObservableSupport", "DirectionalIndication"))
        intervals[0]["lower"] = -1
        self.assertEqual(m.decision(periods, cuts, intervals), ("Inconclusive", "DescriptiveOnly"))
        cuts[1]["delta_y"] = -1
        self.assertEqual(m.decision(periods, cuts, intervals)[0], "StabilityVeto")
        intervals[1]["undefined"] = 1
        self.assertEqual(m.decision(periods, cuts, intervals)[0], "Inconclusive")
