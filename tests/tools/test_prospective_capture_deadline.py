"""Deterministic ordering tests for the supervisor and Worker deadline."""

from datetime import datetime, timedelta, timezone
from pathlib import Path
import tempfile
from types import SimpleNamespace
import unittest
from unittest.mock import Mock, patch

from test_prospective_capture_supervisor import make_plan, read, supervisor


class DeadlineCoordinationTests(unittest.TestCase):
    def test_power_telemetry_records_transitions_and_suppresses_duplicates(self):
        with tempfile.TemporaryDirectory() as directory:
            capture = supervisor.Capture(SimpleNamespace(root=Path(directory), battery_resilient=True))
            with patch.object(supervisor, "system_power", side_effect=[
                ("AC", False), ("DC", False), ("DC", False), ("Unknown", None), ("DC", True)
            ]):
                for phase in ("preflight", "before_worker", "observation", "observation", "observation"):
                    capture.record_power(phase)
            events = supervisor.complete_lines(capture.root / "power-events.ndjson")
            self.assertEqual([(e["source"], e["criticalBattery"]) for e in events],
                             [("AC", False), ("DC", False), ("Unknown", None), ("DC", True)])

    def test_unavailable_power_telemetry_or_sleep_request_does_not_block_start(self):
        for state in (("Unknown", None), ("DC", True)):
            with self.subTest(state=state), tempfile.TemporaryDirectory() as directory:
                instant = datetime(2026, 12, 3, 12, 30, tzinfo=timezone.utc)
                root = Path(directory)
                (root / "collector.lock").touch()
                deployment = SimpleNamespace(root=root, source=root, battery_resilient=True,
                                             preflight=instant, begin=instant + timedelta(seconds=1),
                                             cutoff=instant + timedelta(seconds=4),
                                             require_unused=Mock(), verify_artifacts=Mock())
                capture = supervisor.Capture(deployment)
                fresh = {"sequence": 2, "sha256": "fresh"}
                capture.preflight_source = Mock(return_value=fresh)
                capture.healthy = Mock(return_value=fresh)
                capture.record_paths = Mock(return_value=[capture.record_path(2)])
                capture.execution_state = Mock(return_value=False)
                capture.observe = Mock(return_value=("scheduled_cutoff", {"reason": "deadline_reached"}))
                capture.finish = Mock(return_value=0)
                current = instant

                def pause(end):
                    nonlocal current
                    current = end

                capture.pause = pause
                with (patch.object(supervisor, "system_power", return_value=state),
                      patch.object(supervisor, "clock_snapshot"), patch.object(supervisor, "now",
                      side_effect=lambda: current)):
                    result = capture.run()
                self.assertEqual(result, 0, (root / "task-error.json").read_text() if result else "")
                capture.observe.assert_called_once()
                capture.finish.assert_called_once()
                capture.execution_state.assert_called_once()  # No request to release.

    def observe(self, *, wall=lambda t: t, worker_exit=10, cancel_at=None, resume_at=None, power_state=None):
        start = datetime(2026, 12, 1, tzinfo=timezone.utc)
        elapsed = 0.0

        def utc():
            return start + timedelta(seconds=wall(elapsed))

        def sleep(seconds):
            nonlocal elapsed
            elapsed += seconds if seconds > 0 else 0.001
            if resume_at is not None and 10 < elapsed < resume_at:
                elapsed = resume_at

        with tempfile.TemporaryDirectory() as directory:
            deployment = SimpleNamespace(root=Path(directory), cutoff=start + timedelta(seconds=10),
                                         dotnet="dotnet", worker="worker", source="fixture", interval=500,
                                         plan={}, synthetic=True, battery_resilient=power_state is not None)
            capture = supervisor.Capture(deployment)
            capture.cancel = SimpleNamespace(exists=lambda: cancel_at is not None and elapsed >= cancel_at)
            discoveries = []
            capture.discover = lambda *_: discoveries.append(elapsed)
            capture.milestones = Mock()
            worker = Mock(pid=42, deadline=deployment.cutoff)
            worker.poll.side_effect = lambda: 0 if elapsed >= worker_exit else None

            def stop(_):
                natural = worker.poll() is not None
                worker.returncode = 0 if natural else 130
                worker.session_end = {"reason": "deadline_reached" if natural else "cancelled"}

            worker.stop.side_effect = stop
            with (patch.object(supervisor, "now", utc), patch.object(supervisor.time, "monotonic", lambda: elapsed),
                  patch.object(supervisor.time, "sleep", sleep),
                  patch.object(supervisor, "system_power", return_value=power_state),
                  patch.object(supervisor, "ScheduledObservationWorker", return_value=worker)):
                reason, end = capture.observe({"sequence": 1, "sha256": "anchor"}, None)
            return reason, end["reason"], elapsed, discoveries

    def test_monotonic_guard_wins_with_subsecond_wall_clock_lag(self):
        reason, end, _, discoveries = self.observe(wall=lambda t: t if t < 9 else t - 0.2, worker_exit=10.3)
        self.assertEqual(("scheduled_cutoff", "deadline_reached"), (reason, end))
        self.assertLess(max(discoveries), 10)

    def test_power_telemetry_does_not_stop_a_running_worker(self):
        for state in (("DC", False), ("Unknown", None), ("DC", True)):
            with self.subTest(state=state):
                reason, end, _, discoveries = self.observe(power_state=state)
                self.assertEqual(("scheduled_cutoff", "deadline_reached"), (reason, end))
                self.assertGreater(max(discoveries), 9)

    def test_worker_wins_when_wall_clock_advances_between_supervisor_polls(self):
        reason, end, _, discoveries = self.observe(wall=lambda t: t if t < 8 else t + 2, worker_exit=8)
        self.assertEqual(("scheduled_cutoff", "deadline_reached"), (reason, end))
        self.assertLess(max(discoveries), 8)

    def test_near_simultaneous_deadlines_and_delayed_finalization(self):
        for worker_exit in (10, 10.001, 14.5):
            with self.subTest(worker_exit=worker_exit):
                reason, end, elapsed, discoveries = self.observe(worker_exit=worker_exit)
                self.assertEqual(("scheduled_cutoff", "deadline_reached"), (reason, end))
                self.assertGreaterEqual(elapsed, worker_exit)
                self.assertLess(max(discoveries), 10)

    def test_natural_exit_wait_is_bounded_when_worker_hangs(self):
        reason, end, elapsed, discoveries = self.observe(worker_exit=60)
        self.assertEqual(("natural_exit_timeout", "cancelled"), (reason, end))
        self.assertEqual(elapsed, 15)
        self.assertLess(max(discoveries), 10)

    def test_operator_stop_near_cutoff_takes_priority(self):
        for cancel_at in (9.75, 10, 10.2):
            with self.subTest(cancel_at=cancel_at):
                reason, end, _, _ = self.observe(worker_exit=12, cancel_at=cancel_at)
                self.assertEqual(("operator_stop", "cancelled"), (reason, end))

    def test_wall_clock_regression_exceeding_budget_triggers_immediate_cleanup(self):
        reason, end, elapsed, discoveries = self.observe(wall=lambda t: t if t < 8 else t - 6, worker_exit=16)
        self.assertEqual(("monotonic_deadline", "cancelled"), (reason, end))
        self.assertEqual(elapsed, 10)
        self.assertLess(max(discoveries), 10)

    def test_resume_after_wait_budget_does_not_reopen_acquisition_or_pass_cutoff(self):
        reason, _, elapsed, discoveries = self.observe(worker_exit=11, resume_at=20)
        self.assertEqual("natural_exit_timeout", reason)
        self.assertEqual(20, elapsed)
        self.assertLess(max(discoveries), 10)

    def test_receipt_read_finishing_at_or_after_cutoff_is_excluded(self):
        cutoff = datetime(2026, 12, 1, tzinfo=timezone.utc)
        for seconds in (0, 0.001):
            with self.subTest(seconds=seconds), tempfile.TemporaryDirectory() as directory:
                capture = supervisor.Capture(SimpleNamespace(root=Path(directory), cutoff=cutoff))
                capture.record_paths = lambda: [Path("record-000000000002.json")]
                capture.load_receipt = lambda _: ({"event": "new_native_m1"}, "receipt")
                reads = [cutoff - timedelta(seconds=0.001), cutoff + timedelta(seconds=seconds)]
                with patch.object(supervisor, "now", side_effect=reads):
                    capture.discover(1, float("inf"))
                self.assertFalse(capture.discovered)
                self.assertFalse(capture.journal.exists())

    def test_a_late_pass_blocks_an_otherwise_natural_exit(self):
        cutoff = datetime(2026, 12, 1, tzinfo=timezone.utc)
        with tempfile.TemporaryDirectory() as directory:
            plan = make_plan(*(cutoff - timedelta(seconds=i) for i in (4, 3, 2, 1, 0)))
            capture = supervisor.Capture(SimpleNamespace(root=Path(directory), cutoff=cutoff, plan=plan,
                                                        synthetic=True))
            capture.started = cutoff.isoformat()
            capture.discovered[2] = {"sequence": 2, "sha256": "receipt",
                                     "observedAtHostUtcCandidate": (cutoff - timedelta(seconds=1)).isoformat()}
            capture.audit_chain = lambda _: {"receiptCount": 0, "verifiedReceiptCount": 0,
                                              "sequenceOrLinkGaps": [], "receiptVerificationErrors": []}
            final = {"type": "session_end", "completedPasses": 1, "failedPasses": 0,
                     "reason": "deadline_reached", "endedAtHostUtcCandidate": cutoff.isoformat()}
            output = capture.root / "observer.ndjson"
            supervisor.append(output, {"type": "observation", "exitCode": 0,
                                       "passCompletedAtHostUtcCandidate": cutoff.isoformat()})
            supervisor.append(output, final)
            self.assertEqual(capture.finish({}, "", "scheduled_cutoff", final), 3)
            readiness = read(capture.root / "final-readiness.json")
            self.assertEqual(readiness["stopReason"], "observer_late_passes")
            self.assertEqual(readiness["observerLatePasses"], 1)
            self.assertFalse((capture.root / "final-pin.json").exists())


if __name__ == "__main__":
    unittest.main()
