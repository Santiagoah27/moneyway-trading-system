# Quantitative Research Evaluation Engine V1

The Application statistics primitives consume explicitly supplied session
and outcome ledgers. They have no market-data reader, strategy evaluator,
partition registration or execution entry point. They were exercised with
synthetic fixtures only. The
[quantitative protocol V2](nasdaq-quantitative-validation-protocol-v2.md)
remains Prepared_PendingOwnerApproval.

## Ledger and metrics

- Evaluate one dataset, configuration, clock, arm and lane at a time.
  Supply the date ledger and dataset/outcome provenance. Use a stable
  market event identity including side within each Bogotá date. Exact
  duplicates collapse within a lane. Conflicting rows for the same
  identity fail closed. Lanes sharing events remain distinct.
- A complete observed session with no trade contributes zero. Market
  closures are excluded from market-date counts. Data-unavailable
  sessions and sessions with incomplete or ambiguous outcomes have
  no session return. Settled outcomes on a partially resolved date
  remain visible in conditional outcome statistics. Thus the total
  settled R and session-expectancy numerator can differ. Coverage is
  observed market dates divided by market dates. Abstention rate is
  abstentions divided by observed market dates. Counts preserve the
  rejected, resolved, incomplete and ambiguous states.
- Session expectancy is the arithmetic mean of available session R.
  Outcome expectancy and win rate use settled outcomes, including
  break-even in the denominator and only positive R as a win. Profit
  factor divides positive R by absolute negative R. Drawdown is the
  greatest realized peak-to-trough fall from equity starting at zero,
  in UTC exit order within each Bogotá session. Equal exit times settle
  atomically. Settlement must lie on its ledger date. This metric
  does not measure intratrade risk.
- Net metrics are absent if any settled outcome lacks a net R and cost
  provenance, or if there are no settled outcomes. The engine accepts
  supplied economic-model results and does not estimate broker costs.
  Legacy replay metrics retain their existing entry-order drawdown and
  outcome denominators. Sharing that legacy reducer would change those
  metrics or lose the separate session/settlement semantics.

## Inference

- A moving non-circular block plan fixes ordered market dates and each
  block start. Concatenate blocks and truncate to original length.
  Resample unavailable dates with their masks. The same date-bound plan
  may be reused across correlated alternatives, without treating them as
  independent samples. Bounds are basic (centered) with upper integer
  rank quantiles. Session expectancy, PF and drawdown expose two-sided
  intervals, separately interpreted one-sided limits, and undefined or
  degenerate-replicate diagnostics. The primary upper-tail test uses
  the centered distribution and the plus-one correction. No p-value
  is emitted for degenerate or partially undefined distributions.
  Complete-case inference is conditional. The engine does not impute
  a return or certify robustness to missing outcomes.
- For V2, generate starts with the sealed version of NumPy PCG64 and
  the registered seed, using 49,999 replicates and distinct plans
  for 5- and 10-session blocks. A caller supplies the ordered indices
  to `ResearchBlockPlan.FromStarts` and verifies generator provenance
  in the external registration. The engine checks dimensions and bounds,
  pins the supplied indices with SHA-256 of little-endian Int32 bytes,
  and binds them to the dates and settings in memory. The built-in
  SHA256-Counter-LE-v1 generator is deterministic for fixtures and separate
  research; it is not the PCG64 sequence.
- Holm consumes the entire prespecified family. A missing p-value is
  counted at 1 with no rejection; ordered adjusted p-values are the
  cumulative maxima of each p-value times its number of remaining tests,
  capped at 1. Equal p-values use ordinal IDs for stable ordering.
- Sample planning uses one-sided normal approximation with explicitly
  supplied effect, session variance, dependence factor, usable fraction,
  family size, alpha and target power. Required nominal dates are
  `ceil(((z(1-alpha/m)+z(power))*sd/effect)^2 * designEffect/usable)`.
  Observed-sample design power uses available return dates divided
  by the supplied dependence factor. It is computed at the design
  effect size, not the observed mean. Coverage, resolution, cost evidence
  and informative non-overlapping block floors emit separate insufficiency
  codes. No financial acceptance threshold is built into the engine.

Before controlled retrospective evaluation, approve the cohort and
opening, verify the isolated ledger adapter, freeze actual PCG64 index
plans and hashes, and establish clock and cost evidence for the claims
that depend on them. No acquired package or protected partition is
opened by this component. All three research safety flags are false.
