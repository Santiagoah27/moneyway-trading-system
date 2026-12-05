"""Synthetic Windows lifecycle qualification. Never opens MT5 or an official session."""

import ctypes
from ctypes import wintypes as w
from datetime import datetime, timedelta, timezone
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
from tempfile import TemporaryDirectory
import time
import unittest
from unittest.mock import patch


REPO = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / "tools" / "market-data" / "mt5"))
import scheduled_observation_worker as lifecycle


def future_plan(seconds=15):
    cutoff = datetime.now(timezone.utc) + timedelta(seconds=seconds)
    plan = {"zone": "America/Bogota",
            "operatingDate": cutoff.astimezone(timezone(timedelta(hours=-5))).date().isoformat()}
    for index, key in enumerate(("preflight", "begin", "preparation", "evaluationCheckpoint", "cutoff")):
        plan[key] = (cutoff - timedelta(seconds=4 - index)).isoformat()
    return plan


class ObservationPlanTests(unittest.TestCase):
    def test_observation_may_begin_before_london_on_the_same_bogota_date(self):
        local = timezone(timedelta(hours=-5))
        instants = [datetime(2026, 12, 8, hour, minute, tzinfo=local) for hour, minute in
                    ((1, 30), (1, 40), (8, 0), (8, 30), (11, 30))]
        plan = {"zone": "America/Bogota", "operatingDate": "2026-12-08"}
        plan.update((key, at.isoformat()) for key, at in zip(
            ("preflight", "begin", "preparation", "evaluationCheckpoint", "cutoff"), instants, strict=True))
        self.assertEqual(datetime(2026, 12, 8, 16, 30, tzinfo=timezone.utc), lifecycle.session_deadline(plan))
        plan["begin"] = (instants[1] - timedelta(days=1)).isoformat()
        with self.assertRaisesRegex(ValueError, "dates or ordering"):
            lifecycle.session_deadline(plan)


def wait_until(check, timeout=15):
    end = time.monotonic() + timeout
    while not check():
        if time.monotonic() >= end:
            raise TimeoutError("Synthetic lifecycle marker was not observed")
        time.sleep(0.025)


def rows(path):
    if not path.is_file():
        return []
    return [json.loads(line) for line in path.read_bytes().splitlines(keepends=True) if line.endswith(b"\n")]


def record(path, row):
    with path.open("a", encoding="utf-8") as handle:
        handle.write(json.dumps(row) + "\n")


def worker_case(root, dotnet, worker, stop_early=False, seconds=4, interval_ms=60000):
    source = root / "synthetic source"
    state = root / "synthetic state"
    source.mkdir()
    state.mkdir()
    output = root / "worker.ndjson"
    args = [str(dotnet), str(worker), "mt5-receipt", "observe", "--source", str(source),
            "--checkpoint", str(state / "receipt.json"), "--max-passes", "10000", "--interval-ms", str(interval_ms)]
    # An intentionally empty source exercises the real Worker read path with a diagnostic
    # nonzero pass result. Deadline/cancellation must still finish and cannot acknowledge it.
    with output.open("xb") as stdout, (root / "worker.stderr.txt").open("xb") as stderr:
        with_job = lifecycle.ScheduledObservationWorker(args, future_plan(seconds), stdout, stderr, root,
                                                       lambda row: record(root / "lifecycle.ndjson", row))
    try:
        wait_until(lambda: any(row["type"] == "observation" for row in rows(output)))
        if not stop_early:
            # Observe exit before sending EOF or closing the Job. Only the Worker enforced this cutoff.
            wait_until(lambda: with_job.poll() is not None, timeout=seconds + 30)
    finally:
        code = with_job.stop("synthetic_operator_stop" if stop_early else "synthetic_cutoff")
    observed = rows(output)
    final = observed[-1]
    expected_reason = "cancelled" if stop_early else "deadline_reached"
    expected_code = 130 if stop_early else 3
    assert code == expected_code, (code, observed)
    assert len(observed) >= 2 and final["type"] == "session_end" and final["reason"] == expected_reason
    assert final["completedPasses"] == len(observed) - 1
    if interval_ms > seconds * 1000:
        assert len(observed) == 2
    cutoff = lifecycle._instant(final["deadlineUtc"])
    assert all(lifecycle._instant(row["passCompletedAtHostUtcCandidate"]) < cutoff for row in observed[:-1])
    assert all(final[name] is False for name in ("canonicalReady", "canonicalAdmissionPermitted", "operationalSignal"))
    assert not (state / "receipt.json").exists()
    assert not (root / "worker.stderr.txt").stat().st_size
    assert rows(root / "lifecycle.ndjson")[-1]["event"] == "worker_exit_observed"
    return final


def start_owner(root):
    with (root / "partial.txt").open("xb") as output, (root / "stderr.txt").open("xb") as error:
        job = lifecycle._new_job()
        try:
            worker = lifecycle._launch(
                job, [sys.executable, "-B", __file__, "--child", str(root)], output, error, str(root))
        except BaseException:
            lifecycle._close_handle(job)
            raise
    (root / "worker.pid").write_text(str(worker.pid))
    time.sleep(60)


def start_child(root):
    grandchild = subprocess.Popen([sys.executable, "-B", "-c", "import time; time.sleep(60)"])
    print("partial evidence flushed", flush=True)
    (root / "grandchild.pid").write_text(str(grandchild.pid))
    time.sleep(60)


def hold_before_resume(root):
    original_create = lifecycle._create_process

    def capture_process(*args):
        created = original_create(*args)
        if created:
            info = ctypes.cast(args[-1], ctypes.POINTER(lifecycle._ProcessInfo)).contents
            (root / "suspended.pid").write_text(str(info.pid))
        return created

    with patch.object(lifecycle, "_create_process", capture_process), patch.object(lifecycle, "_resume", lambda _: time.sleep(60)):
        start_owner(root)


def open_process_for_wait(path):
    wait_until(lambda: path.is_file() and path.read_text().strip().isdigit())
    open_process = lifecycle._api("OpenProcess", w.HANDLE, w.DWORD, w.BOOL, w.DWORD)
    handle = open_process(0x00100000, False, int(path.read_text()))
    lifecycle._require(handle)
    return handle


class WindowsLifecycleTests(unittest.TestCase):
    def setUp(self):
        self.scratch = TemporaryDirectory(prefix="moneyway-observation-lifecycle-")
        self.addCleanup(self.scratch.cleanup)
        self.root = Path(self.scratch.name)
        self.dotnet = Path(shutil.which("dotnet")).resolve()
        self.worker = REPO / "src/backend/MoneyWay.Worker/bin/Debug/net10.0/MoneyWay.Worker.dll"

    def test_real_worker_independent_deadline(self):
        worker_case(self.root, self.dotnet, self.worker)

    def test_real_worker_normal_supervisor_shutdown(self):
        worker_case(self.root, self.dotnet, self.worker, stop_early=True)

    def test_plan_resolves_offset_without_using_machine_timezone(self):
        plan = future_plan()
        cutoff = lifecycle.session_deadline(plan)
        plan["cutoff"] = cutoff.astimezone(timezone(timedelta(hours=-5))).isoformat()
        self.assertEqual(cutoff, lifecycle.session_deadline(plan))
        for invalid in ("2026-11-30T11:30:00", plan["begin"]):
            with self.subTest(invalid=invalid), self.assertRaises(ValueError):
                lifecycle.session_deadline(dict(plan, cutoff=invalid))

    def test_actual_job_initialization_failure_closes_and_never_launches(self):
        evidence = []
        set_job = lifecycle._set_job
        with (self.root / "stdout").open("xb") as output, (self.root / "stderr").open("xb") as error:
            with patch.object(lifecycle, "_set_job", lambda handle, _, data, size: set_job(handle, -1, data, size)):
                with self.assertRaises(OSError):
                    lifecycle.ScheduledObservationWorker(
                        [str(self.dotnet), str(self.worker), "mt5-receipt", "observe"], future_plan(),
                        output, error, self.root, evidence.append)
        self.assertEqual("containment_initialization_failed", evidence[0]["event"])
        self.assertEqual("job_initialization", evidence[0]["stage"])
        self.assertEqual(b"", (self.root / "stdout").read_bytes())

    def test_actual_failed_job_assignment_never_executes_worker(self):
        # A real Job Object handle with only query access cannot assign a process.
        duplicate = lifecycle._api("DuplicateHandle", w.BOOL, w.HANDLE, w.HANDLE, w.HANDLE,
                                   ctypes.POINTER(w.HANDLE), w.DWORD, w.BOOL, w.DWORD)
        current = lifecycle._api("GetCurrentProcess", w.HANDLE)()
        job = lifecycle._new_job()
        readonly = w.HANDLE()
        try:
            lifecycle._require(duplicate(current, job, current, ctypes.byref(readonly), 0x0004, False, 0))
            evidence = []
            with (self.root / "stdout").open("xb") as output, (self.root / "stderr").open("xb") as error:
                with patch.object(lifecycle, "_new_job", return_value=readonly.value):
                    with self.assertRaises(OSError):
                        lifecycle.ScheduledObservationWorker(
                            [str(self.dotnet), str(self.worker), "mt5-receipt", "observe"], future_plan(),
                            output, error, self.root, evidence.append)
            self.assertEqual("contained_process_creation", evidence[0]["stage"])
            self.assertEqual(b"", (self.root / "stdout").read_bytes())
        finally:
            lifecycle._close_handle(job)

    def test_job_membership_precedes_first_worker_instruction(self):
        stdout = self.root / "stdout"
        original_resume = lifecycle._resume
        resumes = []

        def check_before_resume(thread):
            self.assertEqual(b"", stdout.read_bytes())
            resumes.append(thread)
            return original_resume(thread)

        with stdout.open("xb") as output, (self.root / "stderr").open("xb") as error:
            job = lifecycle._new_job()
            try:
                with patch.object(lifecycle, "_resume", check_before_resume):
                    worker = lifecycle._launch(
                        job, [sys.executable, "-I", "-c", 'print("started", flush=True)'], output, error, str(self.root))
            except BaseException:
                lifecycle._close_handle(job)
                raise
            try:
                self.assertEqual(0, worker.wait(10))
                self.assertEqual(1, len(resumes))
                self.assertEqual("started", stdout.read_text().strip())
            finally:
                worker.close()

    def test_uncooperative_worker_is_forced_without_claiming_finalization(self):
        evidence = []
        script = 'import time; print("partial", flush=True); time.sleep(60)'
        launch = lifecycle._launch

        def uncooperative(job, _, output, error, cwd):
            return launch(job, [sys.executable, "-I", "-c", script], output, error, cwd)

        stdout = self.root / "stdout"
        with stdout.open("xb") as output, (self.root / "stderr").open("xb") as error:
            with patch.object(lifecycle, "_launch", uncooperative):
                worker = lifecycle.ScheduledObservationWorker(
                    [str(self.dotnet), str(self.worker), "mt5-receipt", "observe"], future_plan(),
                    output, error, self.root, evidence.append)
        try:
            wait_until(lambda: stdout.read_bytes().strip() == b"partial")
        finally:
            self.assertEqual(1, worker.stop("synthetic_operator_stop"))
        self.assertEqual("worker_forced_exit_observed", evidence[-1]["event"])
        self.assertEqual("incomplete_or_unverified", evidence[-1]["finalization"])
        self.assertEqual(b"partial", stdout.read_bytes().strip())

    def test_unexpected_exit_without_final_row_remains_incomplete(self):
        evidence = []
        launch = lifecycle._launch

        def exits_without_summary(job, _, output, error, cwd):
            return launch(job, [sys.executable, "-I", "-c", "raise SystemExit(17)"], output, error, cwd)

        with (self.root / "stdout").open("xb") as output, (self.root / "stderr").open("xb") as error:
            with patch.object(lifecycle, "_launch", exits_without_summary):
                worker = lifecycle.ScheduledObservationWorker(
                    [str(self.dotnet), str(self.worker), "mt5-receipt", "observe"], future_plan(),
                    output, error, self.root, evidence.append)
        try:
            wait_until(lambda: worker.poll() is not None)
        finally:
            self.assertEqual(17, worker.stop("observer_ended_early"))
        self.assertEqual("worker_abnormal_or_incomplete_exit", evidence[-1]["event"])
        self.assertEqual("incomplete_or_unverified", evidence[-1]["finalization"])

    def test_abrupt_owner_exit_kills_descendants_preserves_partial_and_isolates_sibling(self):
        other = subprocess.Popen([sys.executable, "-I", "-c", "import time; time.sleep(60)"])
        owner = subprocess.Popen([sys.executable, "-B", __file__, "--owner", str(self.root)])
        handles = []
        try:
            for name in ("worker.pid", "grandchild.pid"):
                handle = open_process_for_wait(self.root / name)
                handles.append(handle)
                self.assertEqual(lifecycle._WAIT_TIMEOUT, lifecycle._wait(handle, 0))
            partial_path = self.root / "partial.txt"
            before = hashlib.sha256(partial_path.read_bytes()).hexdigest()
            owner.kill()
            owner.wait(timeout=10)
            self.assertNotEqual(0, owner.returncode)
            for handle in handles:
                self.assertEqual(lifecycle._WAIT_OBJECT, lifecycle._wait(handle, 10000))
            self.assertIsNone(other.poll())
            self.assertIn(b"partial evidence flushed", partial_path.read_bytes())
            self.assertEqual(before, hashlib.sha256(partial_path.read_bytes()).hexdigest())
        finally:
            for process in (owner, other):
                if process.poll() is None:
                    process.kill()
                process.wait(timeout=10)
            for handle in handles:
                lifecycle._close_handle(handle)

    def test_owner_death_before_resume_kills_suspended_worker_without_execution(self):
        owner = subprocess.Popen([sys.executable, "-B", __file__, "--owner-before-resume", str(self.root)])
        handle = None
        try:
            handle = open_process_for_wait(self.root / "suspended.pid")
            self.assertEqual(lifecycle._WAIT_TIMEOUT, lifecycle._wait(handle, 0))
            owner.kill()
            owner.wait(timeout=10)
            self.assertEqual(lifecycle._WAIT_OBJECT, lifecycle._wait(handle, 10000))
            self.assertEqual(b"", (self.root / "partial.txt").read_bytes())
            self.assertFalse((self.root / "grandchild.pid").exists())
        finally:
            if owner.poll() is None:
                owner.kill()
            owner.wait(timeout=10)
            if handle is not None:
                lifecycle._close_handle(handle)


if __name__ == "__main__":
    if sys.argv[1:2] == ["--owner"]:
        start_owner(Path(sys.argv[2]))
    elif sys.argv[1:2] == ["--child"]:
        start_child(Path(sys.argv[2]))
    elif sys.argv[1:2] == ["--owner-before-resume"]:
        hold_before_resume(Path(sys.argv[2]))
    elif sys.argv[1:2] == ["--scheduler-case"]:
        root, dotnet, worker = map(Path, sys.argv[2:5])
        seconds, interval_ms = map(int, sys.argv[5:7]) if len(sys.argv) == 7 else (4, 60000)
        result = root / "result.ndjson"
        host_in_job = w.BOOL()
        current = lifecycle._api("GetCurrentProcess", w.HANDLE)()
        lifecycle._require(lifecycle._is_in_job(current, None, ctypes.byref(host_in_job)))
        record(result, {"event": "fixture_started", "pid": os.getpid(), "hostInJob": bool(host_in_job.value)})
        try:
            final = worker_case(root, dotnet, worker, seconds=seconds, interval_ms=interval_ms)
        except BaseException as exc:
            record(result, {"event": "fixture_failed", "error": repr(exc)})
            raise SystemExit(1) from exc
        record(result, {"event": "fixture_completed", "workerReason": final["reason"], "workerExit": final["exitCode"],
                        "completedPasses": final["completedPasses"]})
    else:
        unittest.main()
