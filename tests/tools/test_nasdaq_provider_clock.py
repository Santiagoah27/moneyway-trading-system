"""Synthetic clocks and committed metadata only. No broker, session folder or historical prices."""
from collections import Counter
import csv
from datetime import date, datetime, timedelta, timezone
import json
from pathlib import Path
import unittest
from unittest.mock import patch

from tools.research import audit_nasdaq_provider_clock as clock
from tools.research import check_nasdaq_clock_archive as archive

UTC = timezone.utc


def epoch(text):
    return int(datetime.fromisoformat(text).replace(tzinfo=UTC).timestamp())


def grid():
    frames = {}
    for key, step in clock.source.WIDTH.items():
        v = bytearray(7200)
        v[::step] = bytes([1]) * (len(v) // step)
        frames[key] = v
    return 0, 7200, frames


def load(name):
    with (clock.DIR / name).open(encoding="ascii") as handle:
        return list(csv.DictReader(handle, delimiter="\t"))


class TimeTests(unittest.TestCase):
    def test_direct_utc_and_server_labels(self):
        raw = epoch("2024-01-01T01:00")
        self.assertEqual(clock.interpret(raw, "D"), datetime(2024, 1, 1, 1, tzinfo=UTC))
        self.assertEqual(clock.interpret(raw, "B"), datetime(2023, 12, 31, 23, tzinfo=UTC))
        self.assertEqual(clock.interpret(raw, "A").astimezone(clock.BOGOTA).hour, 17)
        self.assertEqual(clock.interpret(raw, "US").astimezone(clock.BOGOTA).hour, 18)

    def test_no_second_mapping_or_guessed_calendar(self):
        mapped = clock.interpret(epoch("2025-04-08T16:00"), "US")
        for bad in (mapped, mapped.isoformat(), mapped.timestamp(), True):
            with self.assertRaises(ValueError):
                clock.interpret(bad, "A")
        with self.assertRaises(ValueError):
            clock.interpret(0, "OANDA")
        with self.assertRaises(ValueError):
            clock.offset_at(datetime(2024, 1, 1), "US")

    def test_legal_dates_and_both_directions(self):
        for year, us, eu in [(2022, (313, 1106), (327, 1030)), (2023, (312, 1105), (326, 1029)),
                             (2024, (310, 1103), (331, 1027)), (2025, (309, 1102), (330, 1026))]:
            for model, expected in (("US", us), ("EU", eu)):
                start, end = clock.bounds(year, model)
                self.assertEqual(tuple(d.month * 100 + d.day for d in (start, end)), expected)
                self.assertEqual((start.hour, end.hour), (7, 6) if model == "US" else (1, 1))
                for stamp, old, new in [(start, 2, 3), (end, 3, 2)]:
                    self.assertEqual(clock.offset_at(stamp - timedelta(seconds=1), model), old)
                    self.assertEqual(clock.offset_at(stamp, model), new)

    def test_fold_and_gap_are_not_guessed(self):
        for model in ("US", "EU"):
            for cut in clock.bounds(2023, model):
                invalid = int(cut.timestamp()) + 7200
                for second in (invalid, invalid + 1800, invalid + 3599):
                    with self.assertRaises(ValueError):
                        clock.interpret(second, model)
                before = clock.interpret(invalid - 1, model)
                after = clock.interpret(invalid + 3600, model)
                self.assertLess(before, after)

    def test_bogota_does_not_follow_us_or_eu(self):
        for day, us, eu in [(date(2025, 3, 7), 2, 2), (date(2025, 3, 17), 3, 2),
                            (date(2025, 4, 1), 3, 3), (date(2025, 10, 27), 3, 2)]:
            prep = clock.preparation(day)
            self.assertEqual((clock.offset_at(prep, "US"), clock.offset_at(prep, "EU")), (us, eu))
            self.assertEqual([(prep + timedelta(minutes=t)).astimezone(clock.BOGOTA).strftime("%H:%M")
                              for t in (-900, -360, 0, 30, 180, 210)],
                             ["17:00", "02:00", "08:00", "08:30", "11:00", "11:30"])


class CoverageTests(unittest.TestCase):
    def test_cutoffs_and_gaps(self):
        g = grid()
        t = 3840
        self.assertEqual(clock.coverage(g, t, 180), (9, 6, 107, 539, "Covered", 960))
        self.assertEqual(clock.coverage(g, t, 210), (9, 6, 113, 569, "Covered", 960))
        g[2]["M1"][t + 179] = 0
        self.assertEqual(clock.coverage(g, t, 180)[-2:], ("Covered", 179))
        self.assertEqual(clock.coverage(g, t, 210)[-2:], ("MissingM1", 0))
        g[2]["M5"][t + 170] = 0
        self.assertEqual(clock.coverage(g, t, 180)[4], "MissingM5")
        g[2]["H1"][t - 900] = 0
        self.assertEqual(clock.coverage(g, t, 180)[4], "MissingH1")
        self.assertEqual(clock.coverage(g, 2160, 180)[4], "H4Scope")

    def test_unfinished_bars_and_prefix_invariance(self):
        g = grid()
        t = 3840
        initial = clock.visible_h4(g, t)
        self.assertEqual(clock.count(g, "M5", t - 5, t - 1), 0)
        self.assertEqual(clock.count(g, "M5", t - 5, t), 1)
        prefix = clock.coverage(g, t, 180)
        for key in g[2]:
            g[2][key][t + 180:] = bytes(7200 - t - 180)
        self.assertEqual(clock.visible_h4(g, t), initial)
        self.assertEqual(clock.coverage(g, t, 180)[:-1], prefix[:-1])
        self.assertEqual(clock.coverage(g, t, 180)[-1], 180)
        self.assertEqual(clock.coverage(g, t, 210)[4], "MissingM5")

    def test_h4_unchanged_and_never_inferred_from_minutes(self):
        g = grid()
        t = 3840
        original = bytes(g[2]["H4"])
        self.assertEqual(clock.visible_h4(g, t), (0, 10))
        self.assertEqual(clock.visible_h4(g, t - 60), (180, 10))
        self.assertEqual(bytes(g[2]["H4"]), original)
        g[2]["H4"][t - 240] = 0
        self.assertEqual(clock.visible_h4(g, t), (240, 9))
        self.assertEqual(clock.coverage(g, t, 180)[4], "Covered")

    def test_management_never_resumes_after_missing_minute(self):
        g = grid()
        g[2]["M1"][4100] = 0
        self.assertEqual(clock.coverage(g, 3840, 180)[-1], 260)
        g[2]["M1"][4101:] = bytes(7200 - 4101)
        self.assertEqual(clock.coverage(g, 3840, 180)[-1], 260)

    def test_real_weekends_and_split_prefix_are_retained(self):
        native = load("native.tsv")
        self.assertEqual(len({r["nativeDate"] for r in native}), 1461)
        weekends = [r for r in native if r["weekend"] == "1"]
        self.assertEqual(len(weekends), 418)
        self.assertTrue(all(r[f + "Count"] == "0" for r in weekends for f in clock.source.WIDTH))
        fragments = [r for r in native if r["nativeDate"] == "2025-09-24"]
        self.assertEqual([(r["startMinute"], r["endExclusive"]) for r in fragments],
                         [("0", "300"), ("300", "1440")])

    def test_chicago_hours_are_corroboration_only(self):
        # Civil benchmark only. Chicago changes one UTC hour later than New York.
        def chicago(label, model):
            utc = clock.interpret(epoch(label), model)
            summer = clock.offset_at(utc - timedelta(hours=1), "US") == 3
            return utc - timedelta(hours=5 if summer else 6)

        edges = {}
        for r in load("native.tsv"):
            if r["M1First"] != "-":
                d = r["nativeDate"]
                first = edges[d][0] if d in edges else r["M1First"]
                edges[d] = (first, r["M1Last"])
        self.assertEqual(len(edges), 1031)
        for model, starts, ends, near in (("A", 671, 654, 654), ("B", 355, 337, 333), ("D", 0, 7, 0),
                                          ("US", 1025, 990, 987), ("EU", 956, 921, 918)):
            opened = closed = near_close = 0
            for d, (first, last) in edges.items():
                day = date.fromisoformat(d)
                start = chicago(d + "T" + first, model)
                end = chicago(d + "T" + last, model)
                opened += start.date() == day - timedelta(days=1) and start.hour == 17
                if end.date() == day and end.hour == 15:
                    closed += 1
                    near_close += end.minute >= 58
            self.assertEqual((opened, closed, near_close), (starts, ends, near))

    def test_standard_time_exclusions_and_surviving_dates(self):
        _, rows = archive.sealed_inventory()
        for suffix, expected in (("1100", 317), ("1130", 316)):
            original = [r for r in rows if r["A_" + suffix] == "Covered"]
            shifted = [r for r in original if r["USOffset"] == "2"]
            self.assertEqual(len(shifted), expected)
            self.assertTrue(all((r["A_H4Age"], r["B_H4Age"]) == ("0", "180") for r in shifted))
            remaining = [r["day"] for r in shifted if r["US_" + suffix] == "Covered"]
            self.assertEqual(remaining, ["2024-11-25", "2024-12-02"])
            lost = [r for r in shifted if r["day"] not in remaining]
            self.assertTrue(all((r["B_AsiaH1"], r["B_LondonH1"]) == ("8", "6") for r in lost))
            for model in ("B", "D", "US", "EU"):
                self.assertFalse(any(r["A_" + suffix] != "Covered" and r[model + "_" + suffix] == "Covered"
                                     for r in rows))

    def test_frozen_controls_and_all_calendars(self):
        _, rows = archive.sealed_inventory()
        scope = json.loads((clock.source.DOC / (clock.source.NAME + "-scope.json")).read_bytes())
        for cohort in scope["cohorts"]:
            part = [r for r in rows if r["cohort"] == cohort["id"]]
            self.assertEqual(len(part), cohort["dates"])
            for screen in cohort["screens"]:
                k = {0: "D", 2: "B", 3: "A"}[screen["offset"]] + "_" + clock.CUTS[screen["cutoffMinutes"]]
                self.assertEqual(Counter(r[k] for r in part), screen["counts"])
                lines = ["{}|{}|{}\n".format(r["day"], r[k], r[k + "_Until"] if r[k] == "Covered" else 0) for r in part]
                self.assertEqual(clock.source.sha("".join(lines).encode()), screen["calendarSha256"])
        self.assertEqual(sum(r["A_1100"] == "PrefixOnly" for r in rows), 5)
        for r in rows:
            for ref in ("US", "EU"):
                for suffix in ("1100", "1130"):
                    k = "A" if r[ref + "Offset"] == "3" else "B"
                    self.assertEqual(r[ref + "_" + suffix], r[k + "_" + suffix])

    def test_refuse_execution_and_modified_seal(self):
        record, _ = archive.sealed_inventory()
        self.assertEqual(archive.authorize(record, "CheckArchive"),
                         "19232458ddf68bb69c6f7ffb8bc27ab66d7964d244628a8186f73f0c488e278e")
        for request in ("Replay", "ReadPrices", "AuthenticatedCalendar"):
            with self.assertRaises(PermissionError):
                archive.authorize(record, request)
        for bad in ({}, dict(record, economicReplay=True), dict(record, permission="SignedR2")):
            with self.assertRaises(PermissionError):
                archive.authorize(bad, "CheckArchive")
        with patch.object(Path, "read_bytes", return_value=b"{}"):
            with self.assertRaises(ValueError):
                archive.sealed_inventory()

    def test_no_pair_for_censored_or_unilateral_entries(self):
        rows = load("openings.tsv")
        self.assertTrue(all(row["corrected"] == "ND" for row in rows))
        for cutoff, standalone, flips in (("1100", 11, 11), ("1130", 12, 12)):
            group = [d for d in rows if d["windowEnd"] == cutoff]
            counts = Counter(d["transition"] for d in group)
            self.assertEqual((counts["StandaloneB"], counts["TPtoSL"], counts["Censored"]), (standalone, flips, 3))
            self.assertTrue(all(d["deltaBA"] == "ND" for d in group
                                if d["transition"] in ("StandaloneB", "Censored", "Neither")))
            self.assertTrue(all(d["TP-A_R"] == "ND" for d in group if d["transition"] == "StandaloneB"))


if __name__ == "__main__":
    unittest.main()
