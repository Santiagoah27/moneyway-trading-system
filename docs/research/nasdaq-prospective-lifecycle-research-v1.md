# Nasdaq prospective lifecycle research V1

`EXP-NQ-PROSPECTIVE-LIFECYCLE-RESEARCH-V1` is a conditional research
composition of frozen Conditional H1 Lifecycle V2 (2.0.0), V3 (3.0.0),
and Bracket Eligibility V1 (1.0.0). It carries no execution authority.

Use `mt5-causal-availability --view shadow` with the existing receipt and
observer journal pins, `--clock-request`, `--clock-request-sha256` and
`--replay-decision-utc`. In the hash-pinned clock request, set
`decision_consumer.version` to `nasdaq-causal-receipt-decision-v1`,
`decision_consumer.lifecycle_research_version` to the candidate ID above,
and `require_continuation_fvg` to false. Omit `quote` and `entry`.
The ADR 0032 causal policy must provide session-scoped temporal provenance
and pass the existing receipt, publication continuity and clock checks.
The ADR 0031 interval and hypothesis-decision reports alone do not admit a
lifecycle run. October Development clock assumptions are never carried over.

Both candidates receive the same closed H1, M5 and M1 candles. Complete
Asia/London H1 inventory is mandatory, including in a closure-aware
request. Preparation imports can supply context and prior interactions.
The take, pre-confirmation anchor revisions, M5 confirmation, M1 pullback
and realignment require live source candles from the effective preparation
cut onward. The supporting H1/M5/M1 prefix must be observable strictly
before the earliest plausible close of the next tracked step. Shared
publication or a delayed recovery can therefore leave a path unresolved.
Each reported candle retains its native open, first usable discovery
label, receipt/probe hashes and conservative availability upper bound.
Recovered candles inherit their first usable discovery, even when their
native opening is much earlier.

The report separates nominal transition coordinates from receipt-bound
availability. Paired diagnostics include accepted anchor revisions,
directional displacement and elapsed nominal durations. Bracket geometry
is calculated on the exact realignment prefix only when that prefix was
observable by the signal's availability bound. The existing structural
stop check and current lifecycle state guard later cuts. Reports remain
conditional on the declared clock and evidence provenance. Independent
temporal qualification, canonical admission and execution are outside
the composition.
