"""One-shot Windows supervisor for an explicitly pinned, diagnostic MT5 capture plan."""

import argparse
from concurrent.futures import ThreadPoolExecutor
import ctypes
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import time

from scheduled_observation_worker import ScheduledObservationWorker, session_deadline


SOURCE_ID = {"company": "OANDA Global Markets Limited", "server": "OANDA_Global-Demo-1",
             "demo": True, "symbol": "US100"}
SAFETY = {"canonicalReady": False, "canonicalAdmissionPermitted": False, "operationalSignal": False}
FRAMES = {"H4": 14400, "H1": 3600, "M5": 300, "M1": 60}
MILESTONES = ("preparation-start", "after-preparation", "final")
SCRIPT = "prospective_capture_supervisor.py"
ADAPTER = "scheduled_observation_worker.py"
PLAN = "capture-plan.json"
DLL = "MoneyWay.Worker.dll"
RECEIPT_NAME = re.compile(r"record-([0-9]{12})\.json")
SHA256 = re.compile(r"[0-9a-f]{64}")
NATURAL_EXIT_SECONDS = 5
NATURAL_EXIT_POLL_SECONDS = 0.1
BATTERY_RESILIENT = "BatteryResilientV1"
ES_CONTINUOUS = 0x80000000
ES_SYSTEM_REQUIRED = 0x00000001


def now():
    return datetime.now(timezone.utc)


def instant(value):
    return datetime.fromisoformat(value).astimezone(timezone.utc)


def digest(data):
    return hashlib.sha256(data).hexdigest()


def write_once(path, data):
    with path.open("x", encoding="utf-8") as handle:
        json.dump(data, handle, indent=2)


def append(path, data):
    with path.open("ab") as handle:
        handle.write((json.dumps(data) + "\n").encode())


def host_source():
    return Path(os.environ["APPDATA"]) / "MetaQuotes/Terminal/Common/Files/MoneyWayAutomaticReadOnly"


def verify_hash(path, expected):
    if not isinstance(expected, str) or not SHA256.fullmatch(expected):
        raise ValueError(f"Missing or invalid SHA-256 for {path.name}")
    if digest(path.read_bytes()) != expected:
        raise ValueError(f"Deployment digest mismatch for {path.name}")


class Deployment:
    def __init__(self, root, expected_plan_hash):
        self.root = root.resolve(strict=True)
        path = self.root / PLAN
        payload = path.read_bytes()
        if not isinstance(expected_plan_hash, str) or not SHA256.fullmatch(expected_plan_hash) \
                or digest(payload) != expected_plan_hash:
            raise ValueError("Missing or mismatched approved capture plan digest")
        self.plan = plan = json.loads(payload)
        self.cutoff = session_deadline(plan)
        self.preflight, self.begin, self.prep, self.evaluation = (
            instant(plan[key]) for key in ("preflight", "begin", "preparation", "evaluationCheckpoint"))
        if (plan["schema"] != "moneyway.prospective-capture-plan.v1"
                or plan["exposure"] != "Prospective Development" or plan["state"] != "Prepared_NotStarted"
                or plan["source"] != SOURCE_ID or plan["source"]["demo"] is not True
                or any(plan.get(key) is not False for key in SAFETY)):
            raise ValueError("Invalid diagnostic source or plan contract")
        self.source = self.absolute(plan["sourceDirectory"])
        self.dotnet = self.absolute(plan["dotnet"])
        self.worker = self.root / "worker-runtime" / DLL
        self.synthetic = plan["environment"] == "synthetic-qualification"
        power_profile = plan.get("powerProfile")
        if power_profile != BATTERY_RESILIENT and not (self.synthetic and power_profile is None):
            raise ValueError("Expected the BatteryResilientV1 capture power profile")
        self.battery_resilient = power_profile == BATTERY_RESILIENT
        if self.battery_resilient:
            policy = plan.get("taskPolicy", {})
            if (policy.get("disallowStartIfOnBatteries") is not False
                    or policy.get("stopIfGoingOnBatteries") is not False
                    or type(policy.get("restartCount")) is not int or policy["restartCount"] != 0
                    or policy.get("startWhenAvailable") is not False
                    or policy.get("multipleInstances") != "IgnoreNew"):
                raise ValueError("Battery-resilient capture requires the matching one-shot task policy")
        production_source = host_source().resolve()
        if (self.root.is_relative_to(self.source) or self.source.is_relative_to(self.root)
                or not self.source.is_dir() or self.dotnet.name.lower() != "dotnet.exe"):
            raise ValueError("Source, runtime and writable session paths must be isolated")
        if self.synthetic:
            if (self.source.is_relative_to(production_source) or production_source.is_relative_to(self.source)
                    or not self.source.is_relative_to(self.root.parent)
                    or not re.fullmatch(r"moneyway-supervisor-test-[0-9a-f]{32}", self.root.parent.name)):
                raise ValueError("Synthetic qualification requires a separate, explicitly scoped test root")
        elif plan["environment"] != "development" or self.source != production_source:
            raise ValueError("Expected the approved continuous Demo source path")
        self.interval = plan["observerIntervalMs"]
        if type(self.interval) is not int or not 1 <= self.interval <= 60000 or (
                not self.synthetic and self.interval != 60000):
            raise ValueError("Invalid observation interval")
        verify_hash(self.dotnet, plan["dotnetSha256"])
        self.verify_artifacts()

    @staticmethod
    def absolute(value):
        path = Path(value)
        if not path.is_absolute() or str(path).startswith("\\\\"):
            raise ValueError("Deployment paths must be absolute local paths")
        return path.resolve(strict=True)

    def verify_artifacts(self):
        artifacts = self.plan["artifacts"]
        allowed = {SCRIPT, ADAPTER}
        runtime = self.root / "worker-runtime"
        if not runtime.is_dir() or not self.worker.is_file():
            raise ValueError("Missing Worker runtime")
        for item in runtime.rglob("*"):
            if item.is_symlink() or not item.resolve().is_relative_to(runtime):
                raise ValueError("Unexpected runtime redirection")
            if item.is_file():
                allowed.add(item.relative_to(self.root).as_posix())
        if set(artifacts) != allowed:
            raise ValueError("Deployment hash inventory differs from files")
        for name in sorted(allowed):
            path = self.root / name
            if not path.resolve().is_relative_to(self.root):
                raise ValueError("Deployment file redirected outside the session")
            verify_hash(path, artifacts[name])

    def require_unused(self):
        allowed = {PLAN, SCRIPT, ADAPTER, "worker-runtime", "deployment-verification.json", "operator-runbook.md"}
        if any(path.name not in allowed for path in self.root.iterdir()):
            raise ValueError("Session directory has already been used or contains unexpected files")


def system_power():
    status = (ctypes.c_ubyte * 12)()
    if not ctypes.windll.kernel32.GetSystemPowerStatus(ctypes.byref(status)):
        return "Unknown", None
    source = {0: "DC", 1: "AC"}.get(status[0], "Unknown")
    return source, None if status[1] == 255 else bool(status[1] & 4)


def clock_snapshot(path):
    before = time.monotonic_ns()
    sample = subprocess.run(["w32tm", "/query", "/status"], capture_output=True, text=True,
                            errors="replace", timeout=10, check=False, creationflags=subprocess.CREATE_NO_WINDOW)
    write_once(path, {"hostUtcCandidate": now().isoformat(), "monotonicBeforeNs": before,
                      "monotonicAfterNs": time.monotonic_ns(), "exitCode": sample.returncode,
                      "stdout": sample.stdout, "stderr": sample.stderr, "authenticatedMarketUtc": False})


class Capture:
    def __init__(self, deployment):
        self.d = deployment
        self.root = deployment.root
        self.journal = self.root / "receipt-discoveries.ndjson"
        self.cancel = self.root / "stop.request"
        self.baseline_path = self.root / "diagnostic-integrity-baseline.json"
        self.checkpoint = self.root / "diagnostic-only-checkpoint.json"
        self.discovered = {}
        self.problems = {}
        self.pins = {}
        self.live = {}
        self.started = None
        self.last_power = None

    def record_power(self, phase):
        if not getattr(self.d, "battery_resilient", False):
            return
        source, critical = system_power()
        state = (source, critical)
        if self.last_power != state:
            append(self.root / "power-events.ndjson",
                   {"event": "power_state_observed", "phase": phase, "source": source,
                    "criticalBattery": critical, "hostUtcCandidate": now().isoformat(),
                    "monotonicNs": time.monotonic_ns()})
            self.last_power = state

    def execution_state(self, flags, event):
        applied = bool(ctypes.windll.kernel32.SetThreadExecutionState(flags))
        if self.d.battery_resilient:
            append(self.root / "power-events.ndjson",
                   {"event": event, "applied": applied, "pid": os.getpid(),
                    "hostUtcCandidate": now().isoformat(), "monotonicNs": time.monotonic_ns()})
        return applied

    def record_path(self, sequence):
        return self.d.source / f"record-{sequence:012d}.json"

    def record_paths(self):
        return sorted(path for path in self.d.source.glob("record-*.json") if RECEIPT_NAME.fullmatch(path.name))

    def load_receipt(self, path):
        if path.resolve(strict=True).parent != self.d.source:
            raise ValueError("Receipt resolves outside the capture source")
        data = path.read_bytes()
        record = json.loads(data)
        if (record["schema"] != "moneyway.mt5-read-only-collector" or record["version"] != 1
                or record["diagnostic_only"] is not True or record["canonical_ready"] is not False
                or record["utc_conversion_authenticated"] is not False
                or record["source"] != SOURCE_ID or record["source"]["demo"] is not True
                or type(record["sequence"]) is not int or self.record_path(record["sequence"]) != path):
            raise ValueError("Receipt source or sequence mismatch")
        return record, digest(data)

    def read_probe(self, record):
        name = record["probe_file"]
        if name is None and record["event"] == "shutdown" and record["probe_sha256"] is None:
            return None
        if name != f"probe-{record['sequence']:012d}.json":
            raise ValueError("Probe identity mismatch")
        path = self.d.source / name
        if path.resolve(strict=True).parent != self.d.source:
            raise ValueError("Probe resolves outside the capture source")
        data = path.read_bytes()
        if digest(data) != record["probe_sha256"]:
            raise ValueError("Probe digest mismatch")
        probe = json.loads(data)
        source, symbol = probe["source"], probe["symbol"]
        if (probe["schema"] != "moneyway.mt5-read-only-probe" or probe["version"] != 1
                or probe["diagnostic_only"] is not True or probe["canonical_ready"] is not False
                or probe["utc_conversion_authenticated"] is not False):
            raise ValueError("Unexpected probe contract")
        if (source["company"], source["server"], source["demo_verified"] is True,
                symbol["native"], symbol["custom"] is False) != (
                SOURCE_ID["company"], SOURCE_ID["server"], True, SOURCE_ID["symbol"], True):
            raise ValueError("Probe source mismatch")
        return probe

    def healthy(self, path):
        record, sha = self.load_receipt(path)
        probe = self.read_probe(record)
        if (record["sample_complete"] is True and record["source_stable"] is True and probe
                and probe["gate"] == "passed" and probe["source"]["connected_before"] is True
                and probe["connected_after"] is True):
            return {"sequence": record["sequence"], "sha256": sha, "event": record["event"],
                    "probeSha256": record["probe_sha256"]}
        return None

    def preflight_source(self):
        paths = self.record_paths()
        first = paths[-1] if paths else None
        while now() < self.d.begin and not self.cancel.exists():
            self.record_power("preflight")
            paths = self.record_paths()
            if paths and (first is None or paths[-1] > first):
                health = self.healthy(paths[-1])
                if health and health["event"] == "new_native_m1" and now() < self.d.begin:
                    return health | {"hostUtcCandidate": now().isoformat(), "monotonicNs": time.monotonic_ns()}
            self.pause(self.d.begin)
        raise RuntimeError("No verified fresh M1 receipt before observation start")

    def discover(self, floor, elapsed_limit):
        for path in self.record_paths():
            sequence = int(RECEIPT_NAME.fullmatch(path.name)[1])
            if now() >= self.d.cutoff or time.monotonic() >= elapsed_limit:
                break
            if sequence <= floor or sequence in self.discovered:
                continue
            try:
                record, sha = self.load_receipt(path)
            except (OSError, ValueError, KeyError, TypeError) as error:
                self.problems[sequence] = type(error).__name__
                continue
            observed = now()
            if observed >= self.d.cutoff or time.monotonic() >= elapsed_limit:
                break
            row = {"sequence": sequence, "sha256": sha, "event": record["event"],
                   "observedAtHostUtcCandidate": observed.isoformat(), "monotonicNs": time.monotonic_ns()}
            append(self.journal, row)
            self.discovered[sequence] = row
            self.problems.pop(sequence, None)

    def pin(self, name, target, row):
        write_once(self.root / f"{name}-pin.json",
                   {"sequence": row["sequence"], "sha256": row["sha256"], "targetHostUtcCandidate": target.isoformat(),
                    "firstRead": row["observedAtHostUtcCandidate"], "pinHostUtcCandidate": now().isoformat(),
                    "pinMonotonicNs": time.monotonic_ns()})
        self.pins[name] = row

    def report(self, name, row, prefix, baseline, phase):
        snapshot = self.root / f"{name}-receipt-discoveries.ndjson"
        payload = b"".join((json.dumps(entry) + "\n").encode() for entry in prefix)
        if phase == "post" and snapshot.is_file():
            if snapshot.read_bytes() != payload:
                raise RuntimeError(f"Frozen receipt journal changed at {name}")
        else:
            with snapshot.open("xb") as handle:
                handle.write(payload)
        destination = self.root / f"{name}-receipt-cut-{phase}.json"
        args = [str(self.d.dotnet), str(self.d.worker), "mt5-causal-availability", "--view", "receipt-cut",
                "--source", str(self.d.source), "--anchor-sequence", str(baseline["sequence"]),
                "--anchor-sha256", baseline["sha256"], "--through-sequence", str(row["sequence"]),
                "--through-sha256", row["sha256"], "--observer-journal", str(snapshot),
                "--observer-journal-sha256", digest(payload), "--report", str(destination)]
        timeout = 120 if phase == "post" else min(120, (self.d.cutoff - now()).total_seconds())
        if timeout <= 0:
            raise RuntimeError("Live report started after the cutoff")
        with (self.root / f"{name}-diagnostic-{phase}.log").open("xb") as output:
            subprocess.run(args, stdout=output, stderr=subprocess.STDOUT, timeout=timeout, check=True,
                           creationflags=subprocess.CREATE_NO_WINDOW)
        if phase == "live" and now() >= self.d.cutoff:
            raise RuntimeError("Live report completed after the cutoff")
        return digest(destination.read_bytes())

    def prefix(self, row):
        return tuple(entry for number, entry in self.discovered.items() if number <= row["sequence"])

    def milestones(self, pool, baseline):
        if now() >= self.d.cutoff:
            return
        for name, lower, upper in ((MILESTONES[0], self.d.prep, self.d.evaluation),
                                   (MILESTONES[1], self.d.evaluation, self.d.cutoff)):
            if name in self.pins:
                continue
            row = next((entry for entry in self.discovered.values()
                        if lower <= instant(entry["observedAtHostUtcCandidate"]) < upper), None)
            if row:
                self.pin(name, lower, row)
                self.live[name] = pool.submit(self.report, name, row, self.prefix(row), baseline, "live")

    def audit_chain(self, baseline):
        previous, previous_hash = baseline["sequence"], baseline["sha256"]
        verified, gaps, errors, source_diagnostics = [], [], [], []
        bars = {frame: {} for frame in FRAMES}
        try:
            if self.healthy(self.record_path(previous)) != baseline:
                raise ValueError("Anchor changed")
        except (OSError, ValueError, KeyError, TypeError) as error:
            errors.append({"sequence": previous, "error": str(error)})
        for row in self.discovered.values():
            sequence = row["sequence"]
            try:
                record, sha = self.load_receipt(self.record_path(sequence))
                if sha != row["sha256"]:
                    raise ValueError("Receipt changed after first discovery")
                if (sequence != previous + 1 or record["previous_record_sha256"] != previous_hash
                        or record["previous_record"] != self.record_path(previous).name):
                    gaps.append({"previousSequence": previous, "nextSequence": sequence})
                previous, previous_hash = sequence, sha
                probe = self.read_probe(record)
                verified.append(row | {"probeSha256": record["probe_sha256"],
                                       "sampleComplete": record["sample_complete"], "condition": record["condition"]})
                if record["condition"] or not record["sample_complete"] or record["event"] != "new_native_m1":
                    source_diagnostics.append({"sequence": sequence, "event": record["event"], "condition": record["condition"]})
                if probe:
                    for block in probe["timeframes"]:
                        for bar in block["bars"]:
                            if (bar["role"] != "historical_preceding_bar" or not bar["ohlc_valid"]
                                    or block["copy_error_code"] != 0 or not block["head_consistent"]
                                    or block["synchronized_after"]["value"] != 1 or not record["sample_complete"]):
                                continue
                            native = bar["open_time_native"]
                            bars[block["timeframe"]].setdefault(native["raw"],
                                {"openTimeNative": native, "firstReceipt": row, "probeSha256": record["probe_sha256"],
                                 "historicalAvailabilityUtc": None, "providerConfirmedClosed": None})
            except (OSError, ValueError, KeyError, TypeError) as error:
                errors.append({"sequence": sequence, "error": str(error)})
        errors.extend({"sequence": key, "error": value} for key, value in self.problems.items())
        write_once(self.root / "verified-receipts.json", verified)
        write_once(self.root / "first-observations-native.json", bars)
        coverage = {}
        for frame, period in FRAMES.items():
            opens = sorted(bars[frame])
            coverage[frame] = {"uniqueHistoricalOpens": len(opens),
                               "firstNativeOpen": bars[frame][opens[0]]["openTimeNative"] if opens else None,
                               "lastNativeOpen": bars[frame][opens[-1]]["openTimeNative"] if opens else None,
                               "nativeOpenGapsUnclassified": [[a, b] for a, b in zip(opens, opens[1:]) if b - a > period]}
        return {"receiptCount": len(self.discovered), "verifiedReceiptCount": len(verified),
                "firstObservedReceipt": verified[0] if verified else None,
                "lastObservedReceipt": verified[-1] if verified else None,
                "sequenceOrLinkGaps": gaps, "receiptVerificationErrors": errors,
                "sourceDiagnostics": source_diagnostics, "frameCoverage": coverage}

    def event(self, row):
        append(self.root / "supervisor.ndjson", row)

    def pause(self, end, elapsed_limit=None):
        interval = 0.25 if self.d.synthetic else 2
        if elapsed_limit is not None:
            interval = min(interval, elapsed_limit - time.monotonic())
        time.sleep(max(0, min(interval, (end - now()).total_seconds())))

    def await_natural_exit(self, worker, elapsed_limit):
        # The journal is frozen. Keep stdin open while the independent Worker
        # deadline can still complete inside this monotonic shutdown budget.
        limit = min(time.monotonic(), elapsed_limit) + NATURAL_EXIT_SECONDS
        while True:
            if self.cancel.exists():
                return "operator_stop"
            remaining = limit - time.monotonic()
            wall_remaining = (self.d.cutoff - now()).total_seconds()
            if wall_remaining > max(0, remaining):
                return "monotonic_deadline"
            if remaining < 0:
                return "natural_exit_timeout"
            if worker.poll() is not None:
                return "scheduled_cutoff" if wall_remaining <= 0 else "observer_ended_early"
            if remaining <= 0:
                return "natural_exit_timeout"
            time.sleep(min(NATURAL_EXIT_POLL_SECONDS, remaining))

    def observe(self, baseline, pool):
        args = [str(self.d.dotnet), str(self.d.worker), "mt5-receipt", "observe", "--source", str(self.d.source),
                "--checkpoint", str(self.checkpoint), "--max-passes", "2147483647", "--interval-ms", str(self.d.interval),
                "--anchor-sequence", str(baseline["sequence"]), "--anchor-sha256", baseline["sha256"]]
        reason, worker = "scheduled_cutoff", None
        started = now()
        elapsed_limit = time.monotonic() + (self.d.cutoff - started).total_seconds()
        next_heartbeat = time.monotonic()
        try:
            with (self.root / "observer.ndjson").open("xb") as output, (self.root / "observer.stderr.txt").open("xb") as error:
                worker = ScheduledObservationWorker(args, self.d.plan, output, error, self.root, self.event)
            self.started = started.isoformat()
            write_once(self.root / "observer-launch.json", {"pid": worker.pid, "baseline": baseline,
                        "startedAtHostUtcCandidate": self.started, "deadlineUtc": worker.deadline.isoformat()})
            while True:
                if self.cancel.exists():
                    reason = "operator_stop"
                    break
                if now() >= self.d.cutoff or time.monotonic() >= elapsed_limit:
                    reason = self.await_natural_exit(worker, elapsed_limit)
                    break
                if worker.poll() is not None:
                    reason = "observer_ended_early"
                    break
                self.record_power("observation")
                self.discover(baseline["sequence"], elapsed_limit)
                if now() >= self.d.cutoff or time.monotonic() >= elapsed_limit:
                    continue
                self.milestones(pool, baseline)
                if time.monotonic() >= next_heartbeat:
                    self.event({"event": "heartbeat", "hostUtcCandidate": now().isoformat(),
                                "receiptsObserved": len(self.discovered)})
                    next_heartbeat = time.monotonic() + 60
                self.pause(self.d.cutoff, elapsed_limit)
        except Exception:
            reason = "supervisor_error"
            raise
        finally:
            if worker is not None:
                worker.stop(reason)
                write_once(self.root / "observer-end.json",
                           {"requestedReason": reason, "sessionEnd": worker.session_end, "exitCode": worker.returncode})
        return reason, worker.session_end

    def finish(self, baseline, initial_hash, reason, final):
        completed = complete_lines(self.root / "observer.ndjson")
        passes = [row for row in completed if row.get("type") == "observation"]
        failed = sum(row.get("exitCode") != 0 for row in passes)
        final_matches = (final is not None and completed and final.get("completedPasses") == len(passes)
                         and final.get("failedPasses") == failed and completed[-1] == final)
        late_passes = sum(instant(row["passCompletedAtHostUtcCandidate"]) >= self.d.cutoff for row in passes)
        natural = (final_matches and final["reason"] == "deadline_reached" and not late_passes
                   and reason in ("scheduled_cutoff", "observer_ended_early")
                   and instant(final["endedAtHostUtcCandidate"]) >= self.d.cutoff)
        if not final_matches:
            reason = "observer_incomplete_finalization"
        elif late_passes:
            reason = "observer_late_passes"
        elif natural:
            reason = "scheduled_cutoff"
        elif reason == "scheduled_cutoff":
            reason = "observer_ended_early"
        if self.discovered and natural:
            self.pin("final", self.d.cutoff, next(reversed(self.discovered.values())))
        results, report_errors = {}, {}
        for name in MILESTONES:
            if name not in self.pins:
                continue
            row = self.pins[name]
            try:
                live_hash = self.live[name].result() if name in self.live else None
                post_hash = self.report(name, row, self.prefix(row), baseline, "post")
                if live_hash and (live_hash != post_hash or
                        digest((self.root / f"{name}-receipt-cut-live.json").read_bytes()) != live_hash):
                    raise RuntimeError("Live and post-session receipt-cut reports diverged")
                results[name] = post_hash
            except (RuntimeError, OSError, ValueError, subprocess.SubprocessError) as error:
                report_errors[name] = str(error)
        audit = self.audit_chain(baseline)
        checkpoint_unchanged = (self.baseline_path.is_file() and digest(self.baseline_path.read_bytes()) == initial_hash
                                and not self.checkpoint.exists())
        readiness = audit | {"operatingDate": self.d.plan["operatingDate"], "zone": self.d.plan["zone"],
                 "source": SOURCE_ID, "exposure": self.d.plan["exposure"], "baseline": baseline,
                 "startedAtHostUtcCandidate": self.started, "workerSessionEnd": final,
                 "scheduledCutoffUtc": self.d.cutoff.isoformat(), "stopReason": reason,
                 "reachedScheduledCutoff": natural, "observerPasses": len(passes), "observerFailedPasses": failed,
                 "observerLatePasses": late_passes, "checkpointUnchanged": checkpoint_unchanged,
                 "reportErrors": report_errors,
                 "historicalAvailability": "unresolved", "providerClosure": "unresolved", **SAFETY}
        write_once(self.root / "final-readiness.json", readiness)
        accepted = (natural and passes and failed == 0 and len(results) == len(MILESTONES)
                    and all(name in self.live for name in MILESTONES[:2]) and checkpoint_unchanged
                    and audit["receiptCount"] == audit["verifiedReceiptCount"]
                    and not audit["sequenceOrLinkGaps"] and not audit["receiptVerificationErrors"])
        write_once(self.root / "diagnostic-status.json",
                   {"status": "CapturedForReview" if accepted else "PartialOrBlocked", "reportsSha256": results,
                    "standardEvaluation": "NotEvaluated", "humanPreparation": "HumanValidationRequired",
                    "environment": self.d.plan["environment"], **SAFETY})
        return 0 if accepted else 3

    def run(self):
        if now() >= self.d.cutoff:
            raise ValueError("Capture deadline already expired")
        if not self.d.preflight <= now() < self.d.begin:
            raise ValueError("Outside the plan preflight window")
        self.d.require_unused()
        write_once(self.root / "task-start.json", {"hostUtcCandidate": now().isoformat(), "monotonicNs": time.monotonic_ns()})
        request_active = False
        try:
            if self.d.battery_resilient:
                self.record_power("preflight")
                request_active = self.execution_state(ES_CONTINUOUS | ES_SYSTEM_REQUIRED, "sleep_request_acquired")
            clock_snapshot(self.root / "clock-preflight.json")
            fresh = self.preflight_source()
            write_once(self.root / "fresh-source-preflight.json", fresh)
            write_once(self.baseline_path, {"diagnosticOnly": True, "acknowledgment": False})
            initial_hash = digest(self.baseline_path.read_bytes())
            try:
                while now() < self.d.begin and not self.cancel.exists():
                    self.record_power("before_worker")
                    self.pause(self.d.begin)
                if now() >= self.d.cutoff or self.cancel.exists():
                    raise RuntimeError("Capture start blocked by deadline or cancellation")
                self.d.verify_artifacts()
                verified_fresh = self.healthy(self.record_path(fresh["sequence"]))
                if not verified_fresh or any(fresh[key] != value for key, value in verified_fresh.items()):
                    raise RuntimeError("Fresh preflight receipt changed before observation")
                paths = self.record_paths()
                baseline = self.healthy(paths[-1]) if paths else None
                if not baseline or baseline["sequence"] < fresh["sequence"] or not (self.d.source / "collector.lock").exists():
                    raise RuntimeError("Fresh healthy anchor or collector lock marker unavailable")
                self.record_power("worker_launch")
                with ThreadPoolExecutor(max_workers=2) as pool:
                    reason, final = self.observe(baseline, pool)
            finally:
                if request_active:
                    request_active = False
                    self.execution_state(ES_CONTINUOUS, "sleep_request_released")
            clock_snapshot(self.root / "clock-postflight.json")
            return self.finish(baseline, initial_hash, reason, final)
        except Exception as error:
            write_once(self.root / "task-error.json",
                       {"type": type(error).__name__, "detail": str(error), "hostUtcCandidate": now().isoformat(), **SAFETY})
            return 3
        finally:
            if request_active:
                self.execution_state(ES_CONTINUOUS, "sleep_request_released")


def complete_lines(path):
    return [json.loads(line) for line in path.read_bytes().splitlines(keepends=True) if line.endswith(b"\n")]


def main():
    parser = argparse.ArgumentParser()
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("--verify-config", action="store_true")
    mode.add_argument("--start", action="store_true")
    parser.add_argument("--plan-sha256", required=True)
    args = parser.parse_args()
    try:
        deployment = Deployment(Path(__file__).resolve().parent, args.plan_sha256)
        if args.verify_config:
            deployment.require_unused()
            print(json.dumps({"status": "Prepared_NotStarted", "operatingDate": deployment.plan["operatingDate"],
                              "deadlineUtc": deployment.cutoff.isoformat(), "planSha256": args.plan_sha256, **SAFETY}))
            return 0
        return Capture(deployment).run()
    except (OSError, ValueError, KeyError, TypeError) as error:
        print(f"Capture deployment rejected: {error}", file=sys.stderr)
        return 3


if __name__ == "__main__":
    raise SystemExit(main())
