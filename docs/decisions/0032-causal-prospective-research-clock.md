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
