# Nasdaq conditional provider closure research admission V1

`EXP-NQ-CONDITIONAL-PROVIDER-CLOSURE-RESEARCH-ADMISSION-V1` is a conditional
receipt-bound composition of the frozen Lifecycle V2/V3 and Bracket
Eligibility V1 algorithms. It tests whether OANDA's documented daily
trading pause on US100 could account for one missing H1 bar, pending
exact Demo quote-schedule confirmation.

Use the existing hash-pinned Shadow clock request and lifecycle consumer.
Add `decision_consumer.conditional_provider_closure` with the candidate
ID as `version`, `development_date`, `native_minus_utc_seconds: 7200`,
the date's native midnight and 01:00 as `closed_from_native` and
`closed_through_native` (integer native seconds), and a `provenance`
path/SHA-256 pin. Use a retained research basis describing the public
OANDA schedule and its limitations. Optional `quotes` pins supply
original CorrelatedTick `evidence` and `response` files. They can
contradict the assumption once observable, without qualifying a quote
for entry. The same-source receipt prefix and ADR 0032 clock bounds
remain mandatory. The causal estimate must agree with
UTC+2, which models this slot as the first hour of Asia in Bogotá.

The report marks the omitted slot `HypothesizedClosed` and every other
slot `StrictH1Required`. All other observations must still meet the
existing closed-candle and availability rules, including the first H1
after the assumed break. Observable conflicting H1/M5/M1 candles,
same-source ticks and receipt interruption evidence block the analysis.
Missing London warmup or live-prefix coverage still blocks lifecycle
progress. No candle is generated for the omitted hour.

The conditional inventory and target identities use their own research
provenance. The version is incompatible with verified closure, entry
feasibility and entry requests. It supplies neither a verified closure
schedule nor an authenticated timestamp mapping, and it cannot enter
qualified or canonical admission. Historical receipts cannot reopen a
prior cut when the causal evidence was unavailable.
