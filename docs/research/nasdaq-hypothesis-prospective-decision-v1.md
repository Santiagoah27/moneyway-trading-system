# Nasdaq hypothesis-based prospective decision adapter V1

`EXP-NQ-HYPOTHESIS-PROSPECTIVE-DECISION-V1` evaluates conditional preparation
observations for the existing H1 Closure-Aware V2 research profile. It keeps the
strategy identity distinct from the policy identity. Its output cannot enter a
strategy replay, qualify a grid or authorize a trade.

## Input and reproducibility

Use `mt5-causal-availability --view hypothesis-decision` with the existing
`--source`, boundary, anchor, observer journal, research date and new report
arguments. Supply the absolute manifest path and lowercase SHA-256 via
`--comparison-request` and `--comparison-request-sha256`. The report pins the
manifest, journal and receipt-prefix digests. The Worker checks referenced
evidence bytes using the existing bounded reader. Write the report outside the
source and repository.

The snake_case manifest fields are:

- `policy`, `version` (1), `hypothesis_id`, `source` (company, server,
  native_symbol, demo), `date` (Bogota), `from_utc`, `through_utc`,
  `native_minus_utc_seconds`, `assumptions`, `limitations`.
- `declared_utc`, `sealed_utc`, `as_of_utc`, `effective_preparation_utc`,
  and `support` (1–16 entries with path, sha256, available_by_utc).
- `strategy_profile` (`EXP-NQ-SUPERVISED-SIM-H1-CLOSURE-AWARE-V2`),
  `strategy_profile_version` (2), `independent_review_status` (`Pending`),
  `historical_grid_basis` (`AssumedConstantOffsetForDeclaredInterval`).
- `anchor`, `boundary` (sequence and record_sha256, exact command pins).

Run once per independently declared hypothesis. A constant offset must explicitly
cover the complete input interval, including H4 warmup. An unresolved transition
or missing scope must abstain. Multiple hypotheses are separate conditional
outputs. Use the existing comparator to examine divergence without selecting an
interpretation by coverage or trading outcomes.

Evidence must be recorded available by sealing and sealing by effective
preparation. File hashes verify integrity. Manifest timestamps are declaration
metadata and do not independently attest existence at those times. Reports
remain conditional even when the chronology is consistent. A future operational
review needs separately preserved proof of publication before the cut and review
of the evidence's scope. This view never labels a report a fully supported
prospective decision.

## Evaluation and limits

The adapter verifies the anchored Development prefix and original discovery
labels. It uses first usable historical-position candles observed no later
than the effective cut. It preserves native coordinates and receipt links,
keeps the nominal 08:00 boundaries and requires contiguous exact slots. H1 Asia
and London extremes and ties use the existing explicit session evaluator. Missing
slots never become closures in this view. The H4 diagnostic uses the existing
40-hour context and 1/1 evaluator when exact coverage exists. A forming bar,
off-grid overlapping bar or late candle cannot complete preparation.

The strict H1 result is a conditional preparation observation, not the V2
closure-aware inventory. The V2 consumer requires the schedule resolved against
a qualified grid, then verifies lower-timeframe membership, overlap and live
transition order. An assumed offset cannot supply those contracts. This view
does not construct that inventory or invoke liquidity take, SC/IFVG, M1
transitions or a decision. It creates no reservations, entries, exits or
orders. ADR 0032 and canonical admission are unchanged.

## Next session

Seal the hypothesis and its scoped sources before effective preparation and
preserve independent proof of publication. Retain a synchronized closed
H1/H4/M5/M1 snapshot with native identities, hashes, acquisition intervals and
first verified availability. Retain same-server quote/trade schedules and
dated exceptions, independent historical grid evidence, an overlap with the
verified live prefix and continuous observations through the cut. Only the
conditional H1/H4 view accepts an assumed grid. The existing qualified V2 path
requires independent evidence for schedule/grid and its existing live and
clock guards. Approval of the operational session remains separate.
