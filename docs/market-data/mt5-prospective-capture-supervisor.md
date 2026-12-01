# Prospective MT5 capture supervisor

`prospective_capture_supervisor.py` is the one-shot Development deployment.
The November 30 launcher, supervisor and artifacts remain forensic inputs.
This candidate uses the existing [scheduled Worker adapter](mt5-scheduled-observation-lifecycle.md)
and the [production receipt cut](nasdaq-prospective-receipt-cut-diagnostic-v1.md).

## Contract

- The plan pins the operating date, Bogotá milestones, exact approved source,
  local source directory, Worker interval, dotnet executable SHA-256, and the
  hashes of the supervisor, adapter and complete published Worker directory.
  Pass the approved plan SHA-256 separately. The adapter validates chronology
  and normalizes the exclusive deadline to UTC.
- Runtime takes an exclusive create-only session claim before preflight work.
  Any prior output blocks directory reuse. Development checks AC and standby
  policy, collects local Windows Time diagnostics, and waits for a verified
  new connected US100 M1 receipt before the observation start. A fresh healthy
  anchor and collector lock marker are checked before launching the Worker.
- The Job Object owns only the observer. The supervisor observes one Worker,
  closes it once through the adapter and requires a matching count and final
  record. Early, forced, incomplete or cancelled exits cannot satisfy cutoff.
- Receipt discovery stops at the first of the exclusive UTC cutoff and the
  projected monotonic cutoff. The Worker independently checks the UTC cutoff
  before inspecting and before publishing. Any observation pass timestamped
  at or after cutoff blocks acceptance. During natural finalization the
  supervisor never adds discoveries, even if the host clock moves backward.
- The supervisor leaves the control pipe open for at most five monotonic
  seconds from that boundary to observe the Worker's own deadline exit. This
  budget absorbs scheduling latency and a small disagreement between the
  two clocks. It is limited to finalization. Operator stop and a wall-clock
  lag that places the UTC cutoff beyond the remaining budget trigger normal
  controlled shutdown immediately. On timeout, the adapter keeps its
  existing five-second EOF cancellation and five-second forced-exit
  verification budgets. Timeout, clock disagreement and forced termination
  preserve the actual outcome and cannot satisfy natural cutoff.
- The first locally discovered receipt in each half-open milestone window is
  pinned by sequence and hash. Preparation uses `[preparation, evaluation)`;
  evaluation uses `[evaluation, cutoff)`. The last recorded receipt before
  cutoff provides the final pin. Live reports run during observation in
  bounded child calls. Their frozen journals and report hashes must reproduce
  after the session. Journal times are local candidates.
- `CapturedForReview` requires natural cutoff, at least one pass, zero
  failed passes, all three reports, both live milestones, checkpoint
  integrity, all observed receipts verified and no receipt/link errors.
  Valid unavailability events preserve chain evidence. They supply no
  usable candle. Receipt cuts retain production `FirstUsableHistorical`
  semantics. Partial evidence stays in the original session directory.
- Development always retains `StandardEvaluation=NotEvaluated`,
  `CanonicalReady=false`, `CanonicalAdmissionPermitted=false` and
  `OperationalSignal=false`. Tick correlation and time-reference queries
  require [separate authorization](nasdaq-prospective-temporal-basis-artifact-v1.md).

## Stage an inactive deployment

Use a fresh directory outside the repository and outside the collector source.
Supply an explicit plan template with schema
`moneyway.prospective-capture-plan.v1`, environment `development`, state
`Prepared_NotStarted`, exposure `Prospective Development`, zone
`America/Bogota`, operating date, all five offset-qualified times, exact
source identity, `observerIntervalMs=60000` and the three false safety flags.
Supply a locally published Worker directory and the approved local dotnet
executable. The staging tool copies files and writes their hashes plus the plan
digest. It never registers a task or chooses a fresh anchor.

```powershell
python -B tools/market-data/mt5/prepare_prospective_capture.py --plan $template --destination $fresh --source $source --dotnet $dotnet --runtime $publishedWorker
python -B "$fresh/prospective_capture_supervisor.py" --verify-config --plan-sha256 $approvedPlanSha256
```

The only start entry is `--start --plan-sha256 <approved digest>` in the
authorized preflight window. A separately approved one-shot task should use
the existing Interactive/Limited principal, disallow battery starts, stop on
battery, ignore overlapping instances, and have zero retries and no late
start or backup trigger. Leave the official task and prior sessions alone.

## Isolated qualification

Export the existing synthetic v1 receipt/probe fixture via
`Mt5ProspectiveSupervisorFixtureTests`, using
`MONEYWAY_SUPERVISOR_SYNTHETIC_FIXTURE` as the explicit output directory.
Publish the Worker and run `tests/tools/test_prospective_capture_supervisor.py`
with the evidence, fixture, runtime and dotnet locations. Modes are
`positive`, `negatives` and `windows-positive`. The last mode requires
a real Task Scheduler parent Job and executes the staged command.
`Invoke-SyntheticProspectiveCaptureTask.ps1` runs and removes the on-demand
synthetic Interactive/Limited task. Use a short evidence directory on Windows
so the nested publish paths fit hosts without extended path support.
Use a fresh evidence directory per run and vary `-IntervalMs` to exercise
different positions of the Worker poll at cutoff. Run the deterministic
ordering and boundary cases with
`python -B tests/tools/test_prospective_capture_deadline.py`.
The test source lives in a uniquely scoped fixture root. Qualification can
bypass the physical AC preflight for that synthetic source only. Preserve the
task XML and battery settings as part of the qualification evidence.

The provider recovery blocker, authenticated market UTC, provider finality,
and Standard eligibility remain independent.
