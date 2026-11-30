# Scheduled MT5 receipt observation lifecycle

The November 30, 2026 supervisor launched the receipt observer as an independent
process. Windows recorded AC loss at 07:45:44.529 Bogotá. The scheduled task
allowed neither a battery start nor continued operation on battery. The exact
time and cause of supervisor termination remain unresolved. The observer
outlived the supervisor and carried on past 11:30 until forensic containment at
12:21:24.527. Modern Standby was also recorded. The preserved session contains
267 observation rows and no Worker final row.

## Worker contract

Scheduled deployments invoke `mt5-receipt observe` with
`--mode scheduled --deadline-utc <ISO-8601 UTC ending in Z>`. The launch
adapter reads the approved plan's `zone`, `operatingDate`, `preflight`,
`begin`, `preparation`, `evaluationCheckpoint` and `cutoff`. Timestamps
require an explicit offset. The adapter checks ordering and the operating date
using the approved contemporary Bogotá scheduling offset (UTC−05:00), then
passes the cutoff as UTC. The Worker treats it as an exclusive upper bound.
Both layers reject expiry at startup. An invalid or missing UTC argument
returns exit 2 before filesystem access.

The Worker checks the clock before launching each pass and before emitting its
result. It caps the inter-pass wait by time remaining and rechecks the absolute
clock at wake-up and during in-flight work. The scheduled CLI abandons a stuck
synchronous inspection on expiry or cancellation. That inspection runs on a
process background thread, owns no output writer, and cannot publish late
results. The CLI process exit ends the background inspection. A stuck
diagnostic output write can itself prevent graceful exit. The supervisor
enforces the separate forced-stop limit. While Windows is suspended, neither
layer executes. The first live scheduled checks after resume use the absolute
clock. Host timestamps are operational observations with no market UTC claim.

The existing bounded observation syntax is still supported for interactive
and diagnostic use. Scheduled deployments always use the adapter. The Worker
log includes `passCompletedAtHostUtcCandidate` in scheduled pass rows, and
`deadlineUtc` and `endedAtHostUtcCandidate` in the scheduled final row.
`pass_limit`, `deadline_reached`, `cancelled` and failure reasons describe
how observation ended. The exit code can preserve a nonzero diagnostic pass
result even when the deadline was enforced. A deadline exit with zero passes
provides no coverage. The diagnostic safety flags remain false.

## Windows deployment candidate

Use the reviewed adapter from
[`tools/market-data/mt5/scheduled_observation_worker.py`](../../tools/market-data/mt5/scheduled_observation_worker.py)
in the existing Python supervisor process. The adapter creates an unnamed,
non-inheritable kill-on-close Job Object. It assigns the Worker during native
process creation, verifies membership while the primary thread is suspended,
then resumes the Worker. It passes only three dedicated standard stream
handles to the Worker. There is no uncontained fallback and no breakaway.
A Scheduler job can wrap this job when Windows permits the nesting.
[Process creation attributes](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-updateprocthreadattribute)
· [Nested jobs](https://learn.microsoft.com/en-us/windows/win32/procthread/nested-jobs)
· [Job Objects](https://learn.microsoft.com/en-us/windows/win32/procthread/job-objects)

Prepare the next *approved* deployment in a fresh session directory. Copy the
reviewed adapter beside the existing supervisor candidate. Include its digest
alongside the supervisor, Worker and plan in the deployment verification. Keep
the approved task principal, AC preflight, stop-on-battery and no-auto-retry
policy. The local November 30 files and task definition are forensic inputs.

1. Import `ScheduledObservationWorker` and `session_deadline` into the
   supervisor. Load the same `capture-plan.json` used by the outer
   `run_session.py` and verify `session_deadline(plan) == CUTOFF` before
   launch. Preserve the existing preflight, receipt anchor and observation arguments.
2. Open the new `observer.ndjson` and `observer.stderr.txt` with `xb`.
   Replace the observer's sole `subprocess.Popen` call with
   `ScheduledObservationWorker(args, plan, output, error, ROOT, lambda row: log(ROOT / "supervisor.ndjson", row))`.
   Keep the existing PID and launch record. A failed constructor propagates
   to the supervisor's failure handler. Abort the session on failure.
3. Keep the cutoff, process poll and operator stop checks. In `finally`,
   call `worker.stop(reason)` exactly once whenever launch succeeded, even
   if the Worker already exited. This closes the private stdin writer to
   request cancellation. The supervisor allows five seconds for graceful
   exit, then terminates the dedicated job and allows five more seconds to
   observe the process exit. Closing the job is the final cleanup.
4. Inspect `worker.session_end` before calling the existing session
   finalizer. If absent, report `observer_incomplete_finalization`. If the
   loop reported cutoff or early Worker exit, count cutoff as reached only
   when the Worker final reason is `deadline_reached`. For example, a pass
   limit reached just before cutoff remains an early exit. Preserve the
   existing receipt, integrity and readiness checks. An observer closing
   cleanly provides no evidence for a missing milestone, pin or report.
5. Run the isolated qualification below from the account used by the task.
   Keep MT5, its continuous collector, API, milestone report processes and
   unrelated Workers outside the observation Job Object. An abrupt supervisor
   exit can preclude a final log. Use task/process evidence to record the
   interruption and retain partial artifacts and hashes. Do not infer a
   graceful outcome from the absence of processes.

## Qualification matrix

The synthetic fixture creates a unique temporary source and checkpoint,
enrolls no existing processes and contacts no external service. The source is
empty intentionally. The real Worker reports diagnostic exit 3 at the
deadline, and the fixture reports exit 0 if that lifecycle is verified.
The Task Scheduler test runs on demand, retains separate output, and removes
only the synthetic task registration.

```powershell
dotnet build MoneyWay.sln
dotnet test MoneyWay.sln --no-build
python -B tests/tools/test_scheduled_observation_worker.py -v
& ./tests/tools/Invoke-SyntheticObservationSchedulerTest.ps1
```

| Scenario | Qualification | Evidence or exact physical procedure |
| --- | --- | --- |
| Normal supervisor shutdown | Automated Windows test | Send private pipe EOF after an observed pass. Require Worker exit 130, a matching `session_end` with `cancelled`, and a supervisor record that observed the final row. A separate uncooperative fixture requires forced closure and incomplete finalization. |
| Independent Worker cutoff | Automated Windows and controlled-clock tests | Keep the pipe and Job Object open and the pass limit unreached. Require exit at the absolute cutoff, no late pass, and `deadline_reached`. The controlled-clock tests cover delayed execution and a blocked inspection. |
| Abrupt supervisor termination | Automated Windows test | Abruptly terminate the synthetic owner. Require the Worker and its synthetic descendant to exit, an unrelated sibling to survive and the flushed artifact SHA-256 to match. |
| Actual scheduled task | On-demand synthetic Task Scheduler test | Run the script above in the interactive limited user context. Require `fixture_completed`, task exit 0, `worker_launched_contained`, matching Worker final row, and no registered synthetic task after cleanup. `hostInJob` records whether the task host actually ran inside a parent job. |
| Windows screen lock | Physical test pending | On AC run the script with `-DurationSeconds 120 -IntervalMs 1000`. After the first `observation` row appears, press Win+L. Wait at least 60 seconds, then unlock. Preserve available lock/unlock event records or operator markers. Require continued passes through the lock, one Worker, and a natural cutoff. Capture separate display-state evidence if a screen-off claim is needed. |
| AC-to-battery transition | Physical test pending | While the same two-minute fixture is running and has emitted a pass, unplug AC. Keep the clock time, Kernel-Power event and Scheduler result. Require the original Worker PID to exit with the task, no automatic relaunch after reconnecting, and unchanged SHA-256 of any already-flushed snapshot. An incomplete session is expected. |
| Suspension and resume | Physical test pending | On AC start the same two-minute fixture and wait for a pass. Use Windows **Sleep**, stay suspended until the fixture cutoff has passed, then wake it. Require Kernel-Power entry and exit evidence of an actual suspension state on this device, no new pass after cutoff and process exit after resume. A resume with missing final output must remain incomplete. |
| Network interruption and recovery | Physical source test pending | Use an isolated synthetic fixture and an independently controlled networked test source in a separate qualification. During the fixture gap disconnect its transport, leave it disconnected for a measured interval, then reconnect. Require explicit loss and recovery evidence and compare source sequence and first local visibility across the gap. The offline fixture alone can prove Worker process continuity when the host network changes, while source recovery needs a connected test source. |
| Continuous collector isolation | Automated sibling isolation, physical confirmation pending | Record MT5 PID and the latest existing collector run/sequence before and after the authorized physical checks. Verify that the fixture neither launches nor stops MT5 and that the collector's own records explain availability. Compare session and forensic hashes. Network backfill stays retrospective where first observation was after the interruption. |

Screen lock, display power changes, loss of AC, network loss and Modern Standby
have different evidence. A dark display supplies no proof that the process was
suspended. Loss of AC can cause the Scheduler to stop an otherwise awake task.
Modern Standby can suspend execution without the usual classic sleep event.
Use available Task Scheduler and Kernel-Power records. Where a channel or a
time bracket is missing, keep the timing or cause unresolved. An interrupted
official capture requires a new explicit human decision before any new run.

The [isolated network acquisition qualification](mt5-isolated-network-acquisition-qualification.md)
can exercise downstream receipt recovery and causal availability over real
loopback TCP. Provider reconnection and terminal acquisition require their own evidence.
