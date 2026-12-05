# Unattended Temporal Correlation V1

This read-only mode reuses the one-shot CorrelatedTick offer, readiness,
request, response, import and temporal-sidecar contract. Attach the EA once
per approved window. The EA remains attached between attempts. Each attempt
has a fresh nonce and obtains its own post-request callback, advancing native
tick timestamp, raw before/after time-reference queries and host receipt
brackets. Timestamp progress distinguishes the observation from a cached
lookup. It cannot establish the market event's generation time or exclusive
identity with a queued callback.

## Approval and deployment

1. Compile `MoneyWayCorrelatedTick.mq5` and its decision header in an isolated
   directory outside the terminal. Record the build log and EX5 SHA-256. With
   separate deployment approval, copy the EX5 into a new diagnostic Experts
   folder and verify the installed hash. Keep the original collector, charts
   and binaries in place. Use a separate Demo US100 chart with Algo Trading
   disabled.
2. Stage an inactive deployment via `prepare_prospective_capture.py`, then
   verify the sealed deployment using `python -B "$fresh/prospective_capture_supervisor.py" --verify-config --plan-sha256 $approvedPlanSha256`.
   Place `preflight` and `begin` before 02:00 Bogotá on the operating
   date, with `begin` before the first correlation. For example, a same-day
   plan may use 01:30 and 01:40, retaining 08:00, 08:30 and the exclusive
   11:30 cutoff. These are example milestones. The existing supervisor and
   Worker accept this chronology and retain their own cutoff and containment.
   Under separate session authorization, use `--start --plan-sha256 <digest>`
   in the preflight window with the approved Interactive/Limited one-shot
   policy. Keep the terminal and observer available throughout the approved
   period. See the [supervisor deployment procedure](mt5-prospective-capture-supervisor.md).
3. Write an external JSON correlation plan. Specify every authorized slot
   and its exclusive end, with time for the two reference queries, the callback
   and the first usable M1 receipt before preparation. Plan enough points to
   bridge the interval within the evidence-backed maximum validity. The first
   usable capture bracket must end early enough to cover the London boundary
   after uncertainty is applied. Keep the causal request and its externally
   justified host budget, drift and validity declaration fixed before the
   first calibration. The JSON clock policy basis is required for provenance.
   The coordinator uses the declared host-deviation budget to detect clock
   steps and the validity bound to stop on an expired candidate interval.

The correlation plan accepts the following fields. Placeholders are required
operator inputs. Generate the window nonce once with `New-Mt5TickNonce` from
`Mt5CorrelatedTickEvidence.ps1` or an equivalent 256-bit random generator.

```text
schema                       moneyway.mt5-unattended-correlation-plan/v1
window_nonce                 <64 lowercase hexadecimal characters>
server                       OANDA_Global-Demo-1
symbol                       US100
operating_date               <YYYY-MM-DD Bogotá>
starts_utc, expires_utc       <whole-second UTC timestamps ending in Z>
reference_host               <explicitly approved reference hostname>
query_timeout_ms             <approved provider-query budget, integer>
host_deviation_budget_ms     <documented host clock budget, integer>
maximum_validity_ms          <documented calibration lifetime, integer>
clock_policy_basis           {"path": "<absolute evidence path>", "sha256": "<hash>"}
attempts                     [{"starts_utc": "<UTC>", "expires_utc": "<UTC>"}, ...]
canonical_admission_permitted false
operational_signal           false
```

The window and its ordered, disjoint attempt slots stay within a single
Bogotá date. The resource bounds are 32 slots, 1–900 seconds per slot and
1,000–30,000 ms per query. These are execution limits. They establish no
clock accuracy. An authorized capture attempts at most two external queries
to the named host. Missed slots, interrupted windows and reused authorizations
fail closed, without automatic retries.

After the owner approves the exact plan SHA-256 and its external-query scope,
prepare the window before it opens and attach the EA once with
`UnattendedWindowNonce=<window_nonce>` and a blank `SessionNonce`.

```powershell
$tool = '.\tools\market-data\mt5\Invoke-Mt5UnattendedCorrelation.ps1'
$pins = @{ PlanPath = '<absolute JSON path>'; PlanSha256 = '<approved digest>' }
& $tool @pins -PrepareOnly
# Attach once, then verify window-ready.txt matches the SHA-256 of window.txt.
& $tool @pins -AllowExternalClockQueries
```

The runtime can start before its first slot and wait without querying. Host
and EA enforce the exclusive window and slot deadlines and a monotonic
limit. The EA computes its lease from the upper edge of the initial whole
second reported by `TimeGMT`. A successful
host stop is independent of the availability of `terminal-end.txt`. The report
records the EA acknowledgement when observed. `run.lock`, the window nonce,
the EA lock and readiness marker, write-once ordered dispatch and per-attempt
locks prevent restart and duplicate processing. This mode grants no authority
over the original collector. The default one-shot workflow still accepts
`SessionNonce` and detaches after its attempt.
The plan digest preserves the approved bytes. It is not an operator signature
or authentication of a clock source.

## Evidence consumption and limits

Use the per-attempt `attempt-NN-observed.json` record for the host-observed
availability and hash. `window-report.json` preserves the attempt inventory,
dispatch and evidence hashes, termination evidence and any detected clock
step, native regression, disjoint clock hypotheses or expiration. Preserve
failed attempts. For each usable point, use the existing read-only
`mt5-causal-availability --view receipt-cut` at an actually observed cut that
includes the matching historical M1 and follows both reference queries.
Then run `New-Mt5TemporalBasisSessionArtifact.ps1` with that cut and its hash,
the attempt directory, and the original evidence and response SHA-256 pins.
Use the actual observer journal and cut label. A record produced or qualified
later cannot authorize an earlier research decision. See the
[existing sidecar commands](nasdaq-prospective-temporal-basis-artifact-v1.md).

The two external observations bracket the host capture for review and retain
the reference's reported offset and round trip. A repeated fit provides a
conditional research hypothesis under [ADR 0032](../decisions/0032-causal-prospective-research-clock.md).
Neither repetition, NTP/Windows Time status, `TimeTradeServer`, nor assumed
network delay establishes authenticated broker UTC, a provider timestamp
error bound, feed continuity between samples or provider candle finality.
The causal replay still requires an independently justified validity, drift
and host-deviation policy, exact M1 receipt bindings, source and clock
continuity, and sufficient data coverage. Any required independent native-grid
or provider-closure evidence remains subject to its existing gate. Canonical
admission and operational signals remain false.

## Unqualified diagnostic research

The one-shot diagnostic requires a manual attachment for every nonce. The
existing unattended plan requires policy settings and consumes fit results as
calibration state. For acquisition before those settings can be justified,
use schema `moneyway.mt5-unattended-diagnostic-plan/v1` with the same source,
window, slots, nonce, reference host and query timeout. Set
`maximum_external_queries` to exactly twice the slot count. Omit
`clock_policy_basis`, `host_deviation_budget_ms`, `maximum_validity_ms` and
`maximum_drift_ppm`. The schema is part of the owner-approved digest. The same
two commands and one EA attachment apply. The owner separately authorizes
the observation, EA deployment and exact diagnostic plan with its query scope.
Local Windows Time status queries do not consume the external query budget.

Each slot has at most one nonce and two single-sample reference queries, with
no retries or catch-up. Both wall and elapsed monotonic time must reach the
slot opening. Either clock can close a slot, and a detected regression of
either clock ends the window. Terminal disconnection during the window,
readiness loss at dispatch, a missed slot or an integrity failure stops further
attempts. The final window and independent EA deadline continue to apply.
The report retains wall-minus-monotonic extrema and the largest sampled step
residual, plus the residual and host observation time at each attempt. A
forward difference without a regression is recorded, with no inferred bound
or threshold-based classification. Native tick repeats or regressions across
attempts and point fit results are evidence for review. They grant no
calibration support. The same request-time freshness test applies to each tick.

Diagnostic captures use `moneyway.mt5-unqualified-diagnostic-tick-evidence`.
Its raw reference samples, RTT, native observations and monotonic intervals
are retained with the original terminal response and observation labels.
The normal importer and decision quote reader reject this schema, and the
temporal sidecar cannot derive a calibration point from it. Pair the diagnostic
records with the separately preserved observer journal during offline review
without assigning earlier availability to either artifact. The diagnostic
report and observation records explicitly remain `unqualified_diagnostic_only`.
Do not transform the captured records into ordinary capture inputs.

For December 8, the proposed acquisition window is 01:43–11:30 Bogotá.
Sample 01:45 through 11:25 every 20 minutes with an extra point at 07:55, for
31 slots of three minutes. This samples before London, before preparation,
and across the remaining session, with a closer pair around preparation.
It can reveal changes between the sampled points and misses excursions in
unsampled intervals. At most 62 external samples to `time.windows.com` are
authorized by this proposed scope, with at most five seconds per query.
These are sampling and execution limits. They make no claim about drift,
latency, timestamp precision or the lifetime of a clock estimate.
