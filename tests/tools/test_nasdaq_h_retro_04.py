"""Repository metadata and synthetic intervals only. No provider or local dataset."""
import importlib.util
import json
import unittest
from datetime import datetime, timedelta
from pathlib import Path
from unittest.mock import patch

ROOT = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location("retro04", ROOT / "tools/research/audit_nasdaq_h_retro_04.py")
audit = importlib.util.module_from_spec(spec)
spec.loader.exec_module(audit)


class ExposureTests(unittest.TestCase):
    def test_all_dates_blocked_without_access_to_market_or_result_files(self):
        read = Path.read_bytes
        visited = []

        def metadata_only(path):
            if path != Path(audit.__file__):
                self.assertEqual(path.parent, audit.DOCS)
                self.assertIn(path.suffix, (".md", ".json"))
            visited.append(path)
            return read(path)

        with patch.object(Path, "read_bytes", metadata_only):
            out = audit.evaluate()
        self.assertEqual(len(visited), 7)
        self.assertEqual(out["priorSessionDates"], 1038)
        self.assertEqual(out["additionalRawOverlap"], [f"2025-09-{i}" for i in [24, 25, 26, 29, 30]])
        self.assertEqual(out["nominalDays"], 1043)
        self.assertEqual(out["overlappingStudyShards"], 16)
        self.assertEqual(out["adjacentRequestIntersections"], [
            {"id": "jan-apr-2026-a", "from": "2026-01-01T05:00:00", "untilExclusive": "2026-01-01T08:00:00"}])
        self.assertFalse(out["unverifiedDates"])
        self.assertEqual(out["independentAdmissibleDates"], 0)
        for flag in ["independentCustodyVerified", "acquisitionAuthorized", "populationSealed",
                     "evaluationAuthorized", "evaluationExecuted", "brokerExecution", "canonicalAdmission"]:
            self.assertFalse(out[flag])
        expected = (audit.DOCS / (audit.SCOPE + "-decision.json")).read_bytes().replace(b"\r\n", b"\n")
        self.assertEqual(expected, (json.dumps(out, indent=2) + "\n").encode())

    def test_half_open_and_invalid_ranges(self):
        t = datetime(2026, 1, 1)
        d = timedelta(days=1)
        self.assertFalse(audit.overlaps(t - d, t, t, t + d))
        self.assertTrue(audit.overlaps(t - d, t + timedelta(seconds=1), t, t + d))
        with self.assertRaises(ValueError):
            audit.overlaps(t, t, t, t + d)

    def test_projected_prefix_only_and_unknown_do_not_authorize(self):
        day = "2025-09-24"
        start = datetime(2025, 9, 25, 7)
        windows = [(start, start + timedelta(minutes=1))]
        self.assertEqual(audit.classify(day, set(), windows, [0, 2]), "Unverified")
        self.assertEqual(audit.classify(day, set(), windows, [0, 2, 3]), "PriorRawInterval")
        self.assertEqual(audit.classify(day, {day}, [], [3]), "PriorSession")

    def test_tampered_scope_stops_at_first_read(self):
        with patch.object(Path, "read_bytes", return_value=b"{}") as read:
            with self.assertRaisesRegex(ValueError, "Unverified metadata"):
                audit.evaluate()
            read.assert_called_once()

    def test_untrusted_exposure_record_fails_closed(self):
        with patch.object(audit, "EXPOSURE", "0" * 64):
            with self.assertRaisesRegex(ValueError, "Unverified metadata"):
                audit.evaluate()


if __name__ == "__main__":
    unittest.main()
