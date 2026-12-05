# ADR 0032: Causal prospective research clock estimate

## Status

Research-only implementation under the explicit owner request for causal
prospective evaluation. ADR 0031 remains the bracketed interval check.

## Decision

An opt-in, hash-pinned clock request binds a separate `causal_policy` to
one receipt-pinned preparation decision. It must name the evidence and
rationale for its host-deviation budget (existing request field), maximum
validity in milliseconds and drift in parts per million. The tool verifies
the basis bytes and exposes the supplied bounds. The request declares
when the policy was fixed and must put that label before calibration.
Retain the original declaration independently. The local label and hash
do not authenticate publication or establish the scientific adequacy
of the operator's basis. There are no default values or inherited
authorization from a prior session.

- Use two or more distinct, same-source CorrelatedTick points bound to
  exact observed M1 receipts strictly before preparation, including the
  host margin. Point imports reuse the existing time-reference and
  monotonic checks, receipt links and discrete offset hypotheses. A
  point from a later cut is excluded. No later improvement reopens an
  earlier decision.
- Use the agreed discrete offset as a research estimate. Start support
  at the first calibration bracket's end, bounded by the declared
  request. Require successive calibration and acquisition gaps shorter
  than the declared validity. Expire at the last point's capture end
  plus validity, with an exclusive end. A delayed binding cannot extend
  that end. Detected clock, collector or native-series discontinuities
  block use. Monotonic comparisons can detect observed jumps but cannot
  rule out unsampled changes.
- Model uncertainty as the declared host budget plus the widest observed
  point bracket plus outward-rounded drift from the start of calibration
  to the decision. This is a conditional research envelope with no
  authenticated UTC accuracy claim. Even a slight boundary overlap blocks
  the affected bar. Equality is usable only when the modeled radius is
  exactly zero, as in an ideal synthetic clock with exact test evidence.
- Project only first usable historical samples with verified discovery
  receipts whose upper local observation labels are visible at the
  applicable decision. Freeze H4 at 08:00 Bogota. Evaluate H1 sessions at
  the pinned preparation decision. Reuse the frozen synchronized replay
  and independent H4 and H1 research arms. The opt-in consumer supports
  preparation decisions in [08:00,08:30) Bogota. It passes empty M5/M1
  streams to this preparation replay. A decision at or after the trading
  window opening requires an event consumer that advances each downstream
  candidate on receipt time. Nominal-close strategy paths and fill
  simulations are outside this contract.
- Permit prior Development discoveries in the same pinned prefix from
  [D-2,D] for this mode, with protected dates rejected and all clock
  point dates bound to their own local evidence. Ordinary Shadow and ADR
  0031 retain their existing acquisition scope. The fixed H4 geometry
  requires ten contiguous H4 bars from D-2 16:00 to D 08:00 Bogota.
  H1 requires fifteen contiguous hours from D-1 17:00 through D 08:00.
  A current-day snapshot of older bars does not establish earlier clock
  coverage or earlier receipt availability.

## Consequences

The approach separates decision-time estimation from later verification.
Its bounds must be justified for each application. The original clock and
receipt evidence remain pinned. No canonical admission, operational
signals or provider finality are inferred. The independently bounded
reader still limits a single receipt prefix. Longer high-rate history
may need previously retained, scoped warm-up prefixes before authentic
full preparation can be demonstrated.

## Research extension — EXP-NQ-QUALIFIED-WARMUP-SNAPSHOT-V1

The opt-in `effective_preparation` request accepts `qualified_warmup` with
`version` set to `EXP-NQ-QUALIFIED-WARMUP-SNAPSHOT-V1` and a `snapshot`
receipt boundary (sequence and record SHA-256). The pinned native-grid review
must name the same receipt under `qualified_snapshot`. Its separately pinned
provenance must support the discrete native grid over the required historical
slots of that snapshot, including the Asia, London and preparation boundaries.
The contemporaneous calibration checks agreement with that grid hypothesis.
Matching the live offset alone does not establish historical grid membership.
With entry research enabled, the entry policy basis also names this version
as `qualified_warmup_version`.

The existing receipt reader resolves the exact snapshot and probe inside the
validated prefix. Both H1 and H4 retain their original native coordinates,
historical series positions, and probe-relative `CopyRates` intervals. The
probe counters describe the individual reads and are not converted into UTC.
Only synchronized closed-position bars belonging to the nominal 08:00
context are eligible. A disagreement with the first usable prices already
visible at the snapshot receipt blocks the snapshot. Subsequent revisions
cannot replace the selected snapshot. Missing required slots still cause
the affected arm to abstain under its existing coverage checks.

The first verified snapshot availability is the observer discovery upper
bound for that receipt. The separately recorded grid review, its evidence
hash, receipt binding and availability upper bound must be visible before
the effective decision consumes it. An older candle may precede the live
calibration support start because its historical slot is qualified separately.
Receipt and decision checks still use the live clock bounds. The report
distinguishes nominal candle boundaries, the capture intervals, snapshot
availability, review availability and the effective cutoff. It does not
backdate availability or authenticate market UTC or provider finality.

The downstream consumer uses the same admitted H1/H4 preparation rows.
The M5/M1 continuity and clock-boundary guards still apply. With positive
uncertainty an exact London opening can be excluded by those guards, which
prevents downstream evaluation even with complete H1 preparation. The reader
bound applies to the live receipt prefix. This mode adds neither pagination
nor closure-aware coverage and does not change the current session inventory,
market-data admission, or operational authorization.

## Research extension — EXP-NQ-CAUSAL-LOWER-TIMEFRAME-BOUNDARY-V1

The downstream `decision_consumer.lower_timeframe_boundary_version` can
select `EXP-NQ-CAUSAL-LOWER-TIMEFRAME-BOUNDARY-V1`. The pinned effective
preparation grid review then includes `lower_timeframe` with its own
binding receipt, availability label, and separately hash-pinned provenance.
The evidence must independently establish one common, uninterrupted M1/M5
native lattice for the session, including the two London opening slots,
preparation, and both entry-window edges. The version is also part of the
entry policy basis when that research path is requested.

The reviewer provides `m1_london_open_native`, `m5_london_open_native`,
`preparation_native`, `entry_start_native` and `entry_end_native`. The
values must agree with the inherited source, date, preparation grid and
live offset hypothesis. The lower-timeframe review may become available
after effective preparation, but the receipt and qualification upper bounds
must already be visible at the actual downstream `AsOfUtc`. OHLC from the
existing first usable historical receipts remains the input. Qualification
cannot make any row available before its own receipt, extend the live
clock support, or change nominal session or strategy boundaries.

Only exact contacts with the four independently qualified boundaries are
resolved. Request-defined boundaries still use their original guards.
Equal nominal close/open edges share a slot and have no inferred intrabar
order. Distinct edges in the combined M1/M5 grid must remain strictly ordered
at opposite uncertainty bounds (twice the radius must be smaller than the
shortest spacing, one minute). A conflicting slot, incomplete prefix, or
decision window crossed by the uncertainty envelope still causes abstention.
Both streams must cover every required closed slot through the upper decision
bound, with each admitted bar definitely closed before receipt and evaluation.
The same frozen strategy consumes that single, invariant nominal prefix.
The synthetic 1 ms case is a regression fixture.

## Research extension — EXP-NQ-QUALIFIED-LOWER-TIMEFRAME-WARMUP-V1

`effective_preparation.lower_timeframe_warmup` pins one bounded session
manifest and the original MT5 M1/M5 TSV files. The manifest binds the exact
server, symbol and date, a UTC-labelled acquisition bracket, snapshot and
review receipts, and independently supported native edges for [London,
08:00 Bogotá). The clock fit checks agreement at the handoff but never
establishes those historical edges. The acquisition, snapshot, live overlap
and reviews must be observable by effective preparation, before 08:30.
The last nominal 08:00 bars can be included only after their closes.
The separately pinned historical grid review binds the exact provider and
London-through-preparation interval. It links original dated provider
mapping evidence or independently UTC-labeled observations of the same
feed across that interval. A morning-only fit cannot serve as that review.
The separately pinned acquisition record repeats the source identity, observed bracket,
snapshot receipt, both export hashes, and synchronization before and after
the reads. The consumer compares all of these fields to the manifest.
Files use the existing MT5 native TSV date, time, OHLC and tick-volume
columns. M1 and M5 OHLC must agree over every five-minute group. The
qualification does not infer tick order or turn the exports into live probes.

Require all 360 M1 and 72 M5 slots, with synchronized source evidence and an
exact OHLC match against the last five M1 bars and last M5 bar observed by
the live collector. Compare every other observable overlap too. Deduplicate
by native slot. Scope V1 to contiguous quoted London coverage. A closure or
unexplained missing slot in that segment blocks this mode. Closure-aware H1
classification remains separate and unchanged.

Imported candles can supply descriptive market context and disqualifying
prior interactions, but never a tracked setup transition or an entry signal.
Reserve and enter only via the live decision and entry cuts. Require the
take, trigger, pullback and realignment to be receipt-observable live events
whose ordering is supported by the bounds and effective preparation. Do not
infer an intrabar sequence or teach the live clock earlier availability.

The owner's approval enables only the explicitly pinned Closure-Aware V2
research entry policy. Approval does not grant canonical or operational
authority. The existing H1 Control V1 and mentor reference are unaffected.
