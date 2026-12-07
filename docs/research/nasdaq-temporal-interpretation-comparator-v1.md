# Nasdaq temporal interpretation comparator V1

This offline research view compares an explicitly enumerated finite
interpretation set over one verified, anchored Development receipt prefix.
It produces a diagnostic report with no replay-input or admission interface.
ADR 0031 and ADR 0032 still govern temporal research qualification.

Pin the source prefix by anchor and boundary sequence and SHA-256. Pin the
original discovery journal and a JSON request with schema
`moneyway.nasdaq-temporal-interpretation-request.v1`. Supply `as_of_utc`,
`required_hypothesis_ids`, `hypotheses` and `windows`. Each hypothesis
contains `id`, `offset_seconds` (native minus modeled UTC), `from_utc`,
`through_utc`, `assumption`, and an absolute `provenance_path` with its
`provenance_sha256`. Each window declares a unique `rule`, a supported
`timeframe`, and exact whole-second UTC edges `from_utc` and `to_utc`.
The caller defines the required hypothesis set before comparing outcomes.
The report carries the original native candle labels, the modeled coordinates,
first usable historical observations, receipt links and actual host labels.

Use the existing Worker command with `--view temporal-comparison`,
`--source`, `--through-sequence`, `--through-sha256`, `--anchor-sequence`,
`--anchor-sha256`, `--observer-journal`, `--observer-journal-sha256`,
`--research-date`, `--comparison-request`, `--comparison-request-sha256`
and `--report` pointing to a new local file outside the repository and source.

Each interpretation models which native openings belong to each half-open
window. A member contributes to coverage only if closed by its first usable
host label and fully contained in the window. Coverage requires exact
contiguous slots with usable prices. Interrupted samples, gaps, duplicates,
boundary conflicts and unavailable receipts leave coverage unresolved. H1
windows expose their observed extremes when complete. H4 windows expose
their modeled candle selection. M5 and M1 windows expose closed inputs and
modeled close ordering, with simultaneous closes retained as groups.
This is candle ordering. Intrabar events and quote execution remain unknown.

`Invariant` describes equality of causal observations for the supplied set
and windows. `Divergent` identifies rule-level differences with sufficient
coverage. `InsufficientEvidence` takes precedence when scope or coverage is
unresolved, retaining any observed differences. Absolute modeled coordinates
remain in the output even when membership, availability and ordering agree.
No strategy evaluator is admitted through this view. Historical grid,
SC/IFVG, pullback, realignment and executable outcomes still require their
existing inputs and guards. Matching absence of a strategy result cannot hide
a difference in the observed inputs.

UTC+2 and UTC+3 are discrete research hypotheses where separately justified
for the requested interval. Host receipt labels establish local order and
first verified observation. Observed offsets, RTT and clock residuals supply
diagnostic comparisons. They supply neither a guaranteed error envelope nor
a historical broker grid, provider finality or an earlier availability label.
The December 7 recovery's observed pins at 08:40 and 09:00 Bogotá retain
those labels. Pre-anchor coverage and the original preparation remain
unresolved. Independent review must approve the finite set, scope, causal
inputs and reproduction before any separate supervised evaluation.
