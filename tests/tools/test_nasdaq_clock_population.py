"""Synthetic times and released artifacts only. No attached terminal or original price files."""
import csv
from datetime import timedelta
from decimal import Decimal as D
import unittest
from unittest.mock import patch

from tools.research import resolve_nasdaq_clock_population as membership
from tools.research import compare_nasdaq_clock_population as comparison

clock = membership.clock


def read_table(path):
    with path.open(encoding="ascii") as stream:
        return list(csv.DictReader(stream, delimiter="\t"))


def grid():
    start = membership.source.minute("2024-03-04")
    frames = {k: bytearray(14 * 1440) for k in membership.source.WIDTH}
    for day in range(14):
        if day % 7 >= 5:
            continue
        for key, width in membership.source.WIDTH.items():
            for n in range(0 if key == "H4" else 60, 1440, width):
                frames[key][day * 1440 + n] = 1
    return start, start + len(frames["M1"]), frames


class ClockMappingTests(unittest.TestCase):
    def test_same_python_integer_different_physical_assumptions(self):
        raw = 1798143120
        nominal = clock.interpret(raw, "D")
        self.assertEqual(nominal.isoformat(), "2026-12-24T20:12:00+00:00")
        mapped = clock.interpret(raw, "US")
        self.assertEqual(mapped, nominal - timedelta(hours=2))
        self.assertEqual(mapped.astimezone(clock.BOGOTA).hour, 13)
        for value in (mapped, mapped.timestamp(), mapped.isoformat()):
            with self.assertRaises(ValueError):
                clock.interpret(value, "US")

    def test_discontinuities_do_not_produce_a_silent_choice(self):
        for year in range(2022, 2026):
            for change in clock.bounds(year, "US"):
                ambiguous_or_missing = int(change.timestamp()) + 7200
                with self.assertRaises(ValueError):
                    clock.interpret(ambiguous_or_missing, "US")

    def test_conditional_pause_and_missing_outside_it_are_distinct(self):
        self.assertEqual(membership.classify(True, True, True, 0, 0, 0, 1, 1), membership.EXPECTED)
        self.assertEqual(membership.classify(True, True, False, 0, 0, 0, 1, 1), membership.MISSING)
        self.assertEqual(membership.classify(True, False, True, 0, 0, 0, 1, 1), membership.UNKNOWN)
        self.assertEqual(membership.classify(False, True, True, 0, 0, 0, 1, 1), membership.TRUNCATED)
        self.assertEqual(membership.classify(True, True, True, 1, 1, 1, 1, 1), membership.UNKNOWN)

    def test_partial_hour_does_not_prove_complete_trading(self):
        g = grid()
        audit = membership.midnight(g, "2024-03-04")
        self.assertEqual(audit["native00"], membership.EXPECTED)
        self.assertEqual(audit["chicagoStart"], "2024-03-03T16:00")
        self.assertEqual(audit["remainingAsiaM1"], 480)
        self.assertEqual(clock.coverage(g, g[0] + 900, 180)[0], 8)
        g[2]["M1"][2] = g[2]["M5"][0] = g[2]["H1"][0] = 1
        audit = membership.midnight(g, "2024-03-04")
        self.assertEqual((audit["midnightM1"], audit["native00"]), (1, membership.UNKNOWN))
        self.assertEqual(clock.coverage(g, g[0] + 900, 180)[0], 9)

    def test_offset_changes_without_moving_native_openings(self):
        g = grid()
        before = bytes(g[2]["H4"])
        control, seasonal = (membership.h4_index(g, key) for key in ("A", "US"))
        self.assertEqual(control[1], seasonal[1])
        self.assertEqual(seasonal[0][0] - control[0][0], 60)
        self.assertEqual(seasonal[0][-1], control[0][-1])
        self.assertEqual(bytes(g[2]["H4"]), before)

    def test_weekend_break_prevents_carryover_and_future_information(self):
        g = grid()
        prep = membership.source.minute("2024-03-11") + 780
        current = [membership.effective(membership.h4_index(g, k), prep, prep + 210) for k in ("A", "US")]
        self.assertEqual(current[0], current[1])
        self.assertEqual(len(current[0][0]), 4)
        i = prep + 180 - g[0]
        g[2]["H4"][i:] = bytes(len(g[2]["H4"]) - i)
        self.assertEqual(membership.effective(membership.h4_index(g, "US"), prep, prep + 210), current[1])

    def test_episode_extends_only_contiguous_history(self):
        close = list(range(240, 3121, 240))
        data = (close, [c - 240 for c in close])
        self.assertEqual(len(membership.effective(data, 3120, 3300)[0]), 13)
        gap = (close[0:1] + close[2:], data[1][0:1] + data[1][2:])
        self.assertEqual(len(membership.effective(gap, 3120, 3300)[0]), 11)
        with self.assertRaises(ValueError):
            membership.effective(data, 2880, 3121)

    def test_intraday_offset_alone_is_not_enough(self):
        r = {"day": "2024-03-11", "USOffset": "3", "A_1100": "Covered",
             "US_1100": "Covered", "A_1100_Until": "480"}
        g = grid()
        indices = {k: membership.h4_index(g, k) for k in ("A", "US")}
        self.assertEqual(membership.equivalent(r, "1100", indices)[0], "Equivalent")
        indices["US"][1][31] -= 1
        self.assertEqual(membership.equivalent(r, "1100", indices)[0], "DifferentH4")


class FrozenPopulationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.record, cls.rows = comparison.frozen()

    def test_authorization_rejects_replay_price_access_and_modified_inputs(self):
        for action in ("Replay", "ReadPrices", "ChangeClock", "Trade"):
            with self.assertRaises(PermissionError):
                comparison.authorize(self.record, action)
        for field in ("priceAccess", "newReplay", "brokerExecution", "canonicalAdmission"):
            with self.assertRaises(PermissionError):
                comparison.authorize({**self.record, field: True}, "AggregateExistingResults")
        with patch("pathlib.Path.read_bytes", return_value=b"{}"):
            with self.assertRaises(ValueError):
                comparison.frozen()

    def test_exact_membership_and_exclusions_in_both_windows(self):
        groups = []
        for cut, n in (("1100", 315), ("1130", 314)):
            part = [r for r in self.rows if r["windowEnd"] == cut]
            members = {key: {r["day"] for r in part if r[key] == "1"}
                       for key in ("P0", "P1", "P2", "P3Candidate", "P3", "P4")}
            self.assertEqual(len(members["P1"]), 583)
            self.assertEqual(members["P2"] - members["P1"], {"2024-11-25", "2024-12-02"})
            self.assertEqual(members["P0"] - members["P2"], members["P3Candidate"])
            self.assertEqual(len(members["P3Candidate"]), n)
            self.assertFalse(members["P3"] | members["P4"])
            self.assertFalse(members["P2"] - members["P0"])
            groups.append(members["P1"])
        self.assertEqual(*groups)

    def test_midnight_exceptions_and_other_inventories(self):
        table = {r["day"]: r for r in read_table(membership.DIR / "midnight.tsv")}
        for day in ("2024-11-25", "2024-12-02"):
            self.assertEqual(table[day]["midnightM1"], "1")
            self.assertEqual(table[day]["native00"], membership.UNKNOWN)
        part = [r for r in self.rows if r["P3Candidate"] == "1" and r["windowEnd"] == "1100"]
        self.assertTrue(all(table[r["day"]]["native00"] == membership.EXPECTED for r in part))
        self.assertEqual(sum(r["otherRequirements"] == membership.MISSING for r in part), 11)
        self.assertEqual(sum(r["otherRequirements"] == "H4Scope" for r in part), 1)
        self.assertEqual(sum(table[r["day"]]["delayed"] == "1" for r in part), 2)

    def test_unknown_results_never_enter_a_denominator_as_zero(self):
        sample = [dict(day=str(i), sessionR=v, unavailable=None, candidates=1, position=(v != 0))
                  for i, v in enumerate((D(2), D(0), None, D(-1), D(-1)))]
        result = comparison.summarize({}, 5, {"0", "1", "2", "3"}, sample)
        self.assertEqual((result["positions"], result["incomplete"], result["observable"]), (3, 1, 3))
        self.assertEqual((result["rPerClose"], result["rPerSession"]), ("0.500000", "0.333333"))
        self.assertEqual(comparison.summarize({}, 5, {"2"}, sample)["grossR"], "ND")

    def test_two_targets_on_same_close_do_not_imply_a_later_minute(self):
        a = dict(target=1, targetReferenceIds=["a"], status="TakeProfit",
                 exitEvidenceCloseUtc="2024-08-16T14:02:00+00:00")
        b = dict(a, target=2, targetReferenceIds=["b"])
        self.assertEqual(comparison.target_timing(a, b), (0, 0))
        self.assertEqual(comparison.target_timing(a, dict(b, exitEvidenceCloseUtc=None)), (0, "ND"))
        with self.assertRaises(ValueError):
            comparison.target_timing(a, dict(b, exitEvidenceCloseUtc="2024-08-16T14:01:00+00:00"))

    def test_calendar_and_economics_are_deterministic(self):
        rows = read_table(membership.DIR / "membership.tsv")
        self.assertEqual(clock.serialize(rows), clock.serialize(self.rows))
        cases = read_table(membership.DIR / "traces.tsv")
        for cut, expected in (("1100", 53), ("1130", 55)):
            events = [dict(r, deltaBA=D(r["deltaBA"]) if r["deltaBA"] != "ND" else "ND",
                           **{"TP-B_R": D(r["TP-B_R"]) if r["TP-B_R"] != "ND" else "ND"})
                      for r in cases if r["common"] == "1" and r["windowEnd"] == cut]
            summary = comparison.attribution({}, events)
            self.assertEqual(summary["bothResolved"], expected)
            self.assertEqual(summary["sameEntryDelta"], "-6.927066")
            self.assertEqual(summary, comparison.attribution({}, list(reversed(events))))
            self.assertEqual((summary["tpToSl"], summary["extended"]), (7, 5))

    def test_reproduces_original_and_conditional_metrics(self):
        ref = read_table(clock.DIR / "reference.tsv")
        table = read_table(membership.DIR / "metrics.tsv")
        control = [row for row in table if row["population"] == "P0"]
        for baseline in ref:
            row, = (r for r in control if all(r[k] == baseline[k] for k in ("windowEnd", "year", "arm")))
            self.assertTrue(all(row[k] == v for k, v in baseline.items() if k != "corrected"))
        cases = read_table(membership.DIR / "traces.tsv")
        members = {(r["windowEnd"], r["day"]) for r in self.rows if r["P1"] == "1"}
        for event in cases:
            self.assertEqual(event["common"] == "1", (event["windowEnd"], event["day"]) in members)
            if event["transition"] in ("StandaloneB", "Censored", "Neither"):
                self.assertEqual(event["deltaBA"], "ND")
        for row in table:
            if row["population"] != "P1":
                continue
            key = row["arm"] + "_R"
            group = [r for r in cases if r["common"] == "1" and r["windowEnd"] == row["windowEnd"]
                     and (row["year"] == "All" or r["day"].startswith(row["year"]))]
            self.assertEqual(D(row["grossR"]), round(sum(D(r[key]) for r in group if r[key] != "ND"), 6))
            self.assertEqual(int(row["positions"]), sum(r[row["arm"] + "_status"] != "Absent" for r in group))
