"""Synthetic qualification for the full deployment supervisor; no access to the MT5 source."""

import argparse
from concurrent.futures import ThreadPoolExecutor
import ctypes
from ctypes import wintypes
from datetime import datetime, timedelta, timezone
import json
from pathlib import Path
import subprocess
import sys
import threading
import time
import traceback
from unittest.mock import patch
from uuid import uuid4

TOOLS = Path(__file__).resolve().parents[2] / "tools/market-data/mt5"
sys.path.insert(0, str(TOOLS))
import prospective_capture_supervisor as supervisor
from prepare_prospective_capture import stage
import scheduled_observation_worker as adapter

BOGOTA = timezone(timedelta(hours=-5))


def read(path):
    return json.loads(path.read_bytes())


def make_plan(preflight, begin, prep, evaluation, cutoff):
    return {"schema": "moneyway.prospective-capture-plan.v1", "environment": "synthetic-qualification",
            "operatingDate": begin.astimezone(BOGOTA).date().isoformat(), "zone": "America/Bogota",
            "exposure": "Prospective Development", "state": "Prepared_NotStarted", "source": supervisor.SOURCE_ID,
            "observerIntervalMs": 500, **supervisor.SAFETY,
            **{name: at.isoformat() for name, at in zip(
                ("preflight", "begin", "preparation", "evaluationCheckpoint", "cutoff"),
                (preflight, begin, prep, evaluation, cutoff), strict=True)}}


def make_root(evidence, scenario):
    case = evidence / scenario / f"moneyway-supervisor-test-{uuid4().hex}"
    source = case / "source"
    source.mkdir(parents=True)
    (source / "collector.lock").touch(exist_ok=False)
    return case / "session", source


def publish(fixture, source, sequence, scenario):
    for prefix in ("probe", "record"):
        name = f"{prefix}-{sequence:012d}.json"
        data = (fixture / name).read_bytes()
        if sequence == 3 and scenario == "corrupt_probe" and prefix == "probe":
            data += b" "
        if sequence == 3 and scenario == "invalid_predecessor" and prefix == "record":
            row = json.loads(data)
            row["previous_record_sha256"] = "a" * 64
            data = json.dumps(row).encode()
        temp = source / (name + ".pending")
        temp.write_bytes(data)
        temp.rename(source / name)


def wait_until(at):
    time.sleep(max(0, (at - supervisor.now()).total_seconds()))


def synthetic_child(original_launch, case, deadline):
    def launch(job, args, output, error, cwd):
        if case == "containment_failure":
            raise OSError("injected contained process creation failure")
        final = {"schema": "moneyway.mt5-receipt-observation", "version": 1, "type": "session_end",
                 "exitCode": 0, "reason": "pass_limit", "completedPasses": 0, "failedPasses": 0,
                 "deadlineUtc": (deadline + timedelta(seconds=1) if case == "invalid_session_end" else deadline).isoformat(),
                 "endedAtHostUtcCandidate": supervisor.now().isoformat(), **supervisor.SAFETY}
        code = ("import time; time.sleep(120)" if case in ("forced_termination", "cutoff_hang") else
                "raise SystemExit(7)" if case == "missing_session_end" else
                f"print({json.dumps(json.dumps(final))}, flush=True)")
        return original_launch(job, [sys.executable, "-I", "-c", code], output, error, cwd)
    return launch


def run_case(evidence, fixture, runtime, dotnet, case, staged_cli=False, interval_ms=500,
             battery_resilient=False, physical=False):
    root, source = make_root(evidence, case)
    publish(fixture, source, 1, case)
    base = supervisor.now()
    times = (-2, 90, 97, 112, 150) if physical else (-2, 25, 29, 37, 52)
    preflight, begin, prep, evaluation, cutoff = (base + timedelta(seconds=seconds) for seconds in times)
    plan = make_plan(preflight, begin, prep, evaluation, cutoff) | {"observerIntervalMs": interval_ms}
    if battery_resilient:
        plan |= {"powerProfile": supervisor.BATTERY_RESILIENT,
                 "taskPolicy": {"disallowStartIfOnBatteries": False, "stopIfGoingOnBatteries": False,
                                "restartCount": 0, "startWhenAvailable": False, "multipleInstances": "IgnoreNew"}}
    plan_hash = stage(root, source, dotnet, runtime, plan)
    deployment = supervisor.Deployment(root, plan_hash)
    source_log = root.parent / "publication.ndjson"
    stop = threading.Event()

    def feed():
        fresh_lead = 30 if physical else 8
        schedule = [(begin - timedelta(seconds=fresh_lead), 2), (prep + timedelta(seconds=1), 3),
                    (evaluation + timedelta(seconds=1), 4), (evaluation + timedelta(seconds=3), 5),
                    (evaluation + timedelta(seconds=5), 6), (evaluation + timedelta(seconds=7), 7),
                    (cutoff + timedelta(seconds=0.2), 8)]
        if case == "late_milestone":
            schedule[1] = (evaluation + timedelta(seconds=0.5), 3)
        for at, sequence in schedule:
            if stop.wait(max(0, (at - supervisor.now()).total_seconds())):
                return
            if case == "missing_sequence" and sequence == 4:
                continue
            publish(fixture, source, sequence, case)
            supervisor.append(source_log, {"sequence": sequence, "at": supervisor.now().isoformat()})
            if case == "fresh_changed" and sequence == 2:
                if stop.wait(max(0, (begin - timedelta(seconds=1) - supervisor.now()).total_seconds())):
                    return
                with (source / "record-000000000002.json").open("ab") as output:
                    output.write(b" ")

    def operator_cancel():
        while not stop.wait(0.1) and supervisor.now() < cutoff:
            if (root / "observer-launch.json").is_file() and (case == "forced_termination" or
                    (root / "observer.ndjson").stat().st_size > 0):
                (root / "stop.request").touch(exist_ok=False)
                return

    feed_thread = threading.Thread(target=feed)
    cancel_thread = threading.Thread(target=operator_cancel)
    original_report = supervisor.Capture.report

    def change_live_report(self, name, row, prefix, baseline, phase):
        sha = original_report(self, name, row, prefix, baseline, phase)
        if phase == "live" and name == "preparation-start" and self.root.parent.parent.name == "report_hash_mismatch":
            with (self.root / f"{name}-receipt-cut-live.json").open("ab") as output:
                output.write(b" ")
        return sha

    feed_thread.start()
    if case in ("interrupted", "forced_termination"):
        cancel_thread.start()
    try:
        if staged_cli:
            args = [str(Path(sys.executable).with_name("python.exe")), "-B", str(root / supervisor.SCRIPT),
                    "--start", "--plan-sha256", plan_hash]
            with (root.parent / "launcher.stdout").open("xb") as output, (root.parent / "launcher.stderr").open("xb") as error:
                code = subprocess.run(args, stdout=output, stderr=error, timeout=170 if physical else 90, check=False,
                                      creationflags=subprocess.CREATE_NO_WINDOW).returncode
        elif case in ("containment_failure", "forced_termination", "cutoff_hang", "early_exit",
                      "missing_session_end", "invalid_session_end"):
            with patch.object(adapter, "_launch", synthetic_child(adapter._launch, case, cutoff)):
                code = supervisor.Capture(deployment).run()
        elif case == "report_hash_mismatch":
            with patch.object(supervisor.Capture, "report", change_live_report):
                code = supervisor.Capture(deployment).run()
        else:
            code = supervisor.Capture(deployment).run()
        if case == "positive":
            feed_thread.join(timeout=3)
    finally:
        stop.set()
        feed_thread.join(timeout=3)
        if cancel_thread.ident:
            cancel_thread.join(timeout=3)

    if case == "fresh_changed":
        assert code == 3 and not (root / "observer-launch.json").exists()
        assert "preflight receipt changed" in read(root / "task-error.json")["detail"]
    elif case == "containment_failure":
        assert code == 3 and not (root / "observer-launch.json").exists()
        assert any(row["event"] == "containment_initialization_failed"
                   for row in supervisor.complete_lines(root / "supervisor.ndjson"))
    else:
        verdict = read(root / "diagnostic-status.json")
        readiness = read(root / "final-readiness.json")
        assert all(verdict[key] is False for key in supervisor.SAFETY)
        assert verdict["standardEvaluation"] == "NotEvaluated"
        assert code == (0 if case == "positive" else 3), (case, readiness)
        assert verdict["status"] == ("CapturedForReview" if case == "positive" else "PartialOrBlocked")
        if case == "positive":
            assert readiness["reachedScheduledCutoff"] and readiness["checkpointUnchanged"]
            assert readiness["observerPasses"] > 0 and readiness["observerFailedPasses"] == 0
            assert readiness["observerLatePasses"] == 0
            journal = (root / "receipt-discoveries.ndjson").read_bytes()
            assert (root / "final-receipt-discoveries.ndjson").read_bytes() == journal
            assert all(supervisor.instant(row["observedAtHostUtcCandidate"]) < cutoff
                       for row in supervisor.complete_lines(root / "receipt-discoveries.ndjson"))
            assert (root / "final-receipt-cut-post.json").is_file()
            if battery_resilient:
                power = supervisor.complete_lines(root / "power-events.ndjson")
                assert power[0]["source"] in ("AC", "DC")
                assert [row["event"] for row in power if row.get("applied") is True] == [
                    "sleep_request_acquired", "sleep_request_released"]
            assert read(root / "observer-launch.json")["baseline"]["sequence"] == 2
            assert read(root / "observer-end.json")["sessionEnd"]["reason"] == "deadline_reached"
            assert [read(root / f"{name}-pin.json")["sequence"] for name in supervisor.MILESTONES] == [3, 4, 7]
            assert (source / "record-000000000008.json").is_file()
            assert readiness["receiptCount"] == readiness["verifiedReceiptCount"] == 5
            assert any(row["sequence"] == 6 and row["event"] == "source_unavailable" for row in readiness["sourceDiagnostics"])
            assert all(entry["firstReceipt"]["sequence"] != 6
                       for frame in read(root / "first-observations-native.json").values() for entry in frame.values())
            for name in supervisor.MILESTONES[:2]:
                assert (root / f"{name}-receipt-cut-live.json").read_bytes() == (root / f"{name}-receipt-cut-post.json").read_bytes()
        elif case == "late_milestone":
            assert not (root / "preparation-start-pin.json").exists()
            assert (root / "after-preparation-receipt-cut-live.json").is_file()
        elif case in ("missing_sequence", "invalid_predecessor"):
            assert readiness["sequenceOrLinkGaps"]
        elif case == "corrupt_probe":
            assert readiness["receiptVerificationErrors"]
        elif case == "report_hash_mismatch":
            assert "diverged" in readiness["reportErrors"]["preparation-start"]
        elif case in ("forced_termination", "cutoff_hang", "missing_session_end", "invalid_session_end"):
            assert readiness["stopReason"] == "observer_incomplete_finalization"
            assert not readiness["reachedScheduledCutoff"]
            if case in ("forced_termination", "cutoff_hang"):
                forced = next(row for row in supervisor.complete_lines(root / "supervisor.ndjson")
                              if row["event"] == "worker_forced_exit_observed")
                assert forced["requestedReason"] == ("natural_exit_timeout" if case == "cutoff_hang" else "operator_stop")
        elif case == "early_exit":
            assert readiness["stopReason"] == "observer_ended_early"
        elif case == "interrupted":
            assert readiness["stopReason"] == "operator_stop"
            assert read(root / "observer-end.json")["sessionEnd"]["reason"] == "cancelled"
        assert not (root / "diagnostic-only-checkpoint.json").exists()

    try:
        deployment.require_unused()
    except ValueError:
        pass
    else:
        raise AssertionError("Used directory can rearm")
    supervisor.write_once(root.parent / "result.json", {"scenario": case, "passed": True,
                         "exercisedStagedCli": staged_cli, "exitCode": code, "capturePlanSha256": plan_hash})


def verify_rejections(evidence, fixture, runtime, dotnet):
    root, source = make_root(evidence, "preflight_rejections")
    publish(fixture, source, 1, "")
    base = supervisor.now() - timedelta(minutes=1)
    times = [base + timedelta(seconds=step) for step in range(5)]
    plan_hash = stage(root, source, dotnet, runtime, make_plan(*times))

    def rejected(call, expected):
        try:
            call()
        except ValueError as error:
            assert expected in str(error), str(error)
        else:
            raise AssertionError(f"Expected rejection: {expected}")

    rejected(lambda: supervisor.Deployment(root, ""), "plan digest")
    rejected(lambda: supervisor.Deployment(root, "0" * 64), "plan digest")
    plan_path = root / supervisor.PLAN
    plan_payload = plan_path.read_bytes()
    plan = json.loads(plan_payload)
    for name, value, expected in (("evaluationCheckpoint", plan["cutoff"], "ordering"),
                                  ("operatingDate", "2001-01-01", "dates"),
                                  ("source", {}, "source"),
                                  ("artifacts", {}, "inventory")):
        payload = json.dumps(plan | {name: value}).encode()
        plan_path.write_bytes(payload)
        rejected(lambda: supervisor.Deployment(root, supervisor.digest(payload)), expected)
    plan_path.write_bytes(plan_payload)
    rejected(lambda: supervisor.Capture(supervisor.Deployment(root, plan_hash)).run(), "expired")
    assert not (root / "task-start.json").exists()
    supervisor.write_once(root.parent / "result.json", {"scenario": "preflight_rejections", "passed": True})


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("mode", choices=("windows-positive", "negatives", "positive"))
    parser.add_argument("--interval-ms", type=int, default=500)
    parser.add_argument("--battery-resilient", action="store_true")
    parser.add_argument("--physical", action="store_true")
    for name in ("evidence", "fixture", "runtime", "dotnet"):
        parser.add_argument(name, type=Path)
    args = parser.parse_args()
    inputs = tuple(path.resolve(strict=True) for path in (args.evidence, args.fixture, args.runtime, args.dotnet))
    member = wintypes.BOOL()
    if args.mode == "windows-positive":
        kernel = ctypes.windll.kernel32
        kernel.GetCurrentProcess.restype = wintypes.HANDLE
        assert adapter._is_in_job(kernel.GetCurrentProcess(), None, ctypes.byref(member))
        assert member.value
    if args.mode != "negatives":
        run_case(*inputs, "positive", staged_cli=True, interval_ms=args.interval_ms,
                 battery_resilient=args.battery_resilient, physical=args.physical)
    else:
        verify_rejections(*inputs)
        parallel = ("late_milestone", "missing_sequence", "invalid_predecessor", "corrupt_probe", "report_hash_mismatch", "fresh_changed")
        with ThreadPoolExecutor(max_workers=2) as pool:
            for job in [pool.submit(run_case, *inputs, case) for case in parallel]:
                job.result()
        # These cases modify a test seam of the real Job adapter and run serially.
        for case in ("containment_failure", "forced_termination", "cutoff_hang", "early_exit", "missing_session_end",
                     "invalid_session_end", "interrupted"):
            run_case(*inputs, case)
    supervisor.write_once(args.evidence / f"{args.mode}-result.json", {"passed": True, "taskHostInJob": bool(member.value)})


if __name__ == "__main__":
    try:
        main()
    except Exception:
        if len(sys.argv) >= 3 and sys.argv[1] == "windows-positive":
            supervisor.write_once(Path(sys.argv[2]) / f"windows-positive-error-{uuid4().hex}.json",
                                  {"error": traceback.format_exc()})
        raise
