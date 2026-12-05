# Nasdaq provider closure-aware coverage V1

The owner approved research implementation on December 4, 2026. The
coverage policy is `EXP-NQ-PROVIDER-CLOSURE-AWARE-COVERAGE-V1`. The separately
versioned proposal `EXP-NQ-SUPERVISED-SIM-H1-CLOSURE-AWARE-V2` inherits
H1 Control V1 verbatim except for this H1 coverage policy. It retains H4 1/1
as diagnostic only, M5 SL 1/1, SC or IFVG, optional continuation FVG,
ActiveStop and executable structural protection, NearestAuditedSessionExtreme,
Reservation V2 after execution feasibility, Causal Entry and Exit V1,
the Bogotá [08:30, 11:30) research window, one simulated entry, the hypothetical
USD 1 risk budget and 0.01 lot cap, and no forced liquidation. V2 is prepared
for research comparison. The owner separately approved it for supervised
prospective research simulation on December 4, 2026, subject to the evidence
gates. Published versions, the mentor baseline and H1 Control V1 retain
their current definitions and defaults.

## Evidence and decision

The effective preparation request pins one immutable manifest for the exact
OANDA Global Markets Demo server, US100, and Bogotá operating date. It binds
the qualified native-grid review by SHA-256 and has its own observer receipt
and availability label. Independently reviewed weekly quote and trade evidence
and each dated exception are separately hash-pinned. The manifest carries
the effective offsets and a pre-clipped schedule covering exactly Asia open
to preparation. An exception substitutes its quote and trade intervals only
inside its dated scope. All coordinates use explicit offsets from the named
schedule zone. Conflicting intervals, mismatched offsets, ambiguous or skipped
local times and unresolved DST transitions fail closed. Trade must be a subset
of quote coverage. A trade-only pause does not waive required quote data.
Public OANDA hours are planning evidence. A dated, independently reviewed
record of the exact server and symbol is required for this input.

The shadow request opts in through `effective_preparation.closure_aware_coverage`
with `version` and a `manifest` path/SHA-256 pin. The manifest pins the
preparation review in `native_grid_sha256`, binds `binding_receipt` and
`available_by_utc`, and carries `quote_provenance`, `trade_provenance`,
`scope`, `quote`, `trade` and `exceptions`. Intervals are half-open. An
exception includes `local_date`, a scoped replacement, and its provenance
pin. Prospective entry simulation requires the approved V2 arm, optional FVG,
M5 1/1 and the audited session extreme target, with qualified quote, monetary
and directional capacity evidence and an explicit margin cap. Sizing must
fit the USD 1 and 0.01 lot limits before any simulated reservation. The entry basis pins
the closure manifest and any lower-timeframe warmup manifest used.

Each nominal H1 slot is fully quoted, partially quoted, confirmed closed or
unresolved. A verified full quote closure waives only that exact slot. All
quoted slots require an actual usable H1 candle on the independent grid,
wholly inside Asia [17:00, 02:00) or London [02:00, 08:00) Bogotá, seen closed
and observable at effective preparation. A partial hour uses the original
H1 OHLC without prorating its range or filling its closed portion. This is H1
coverage, not a claim of complete tick history. Observable conflicting bars
and known gaps that intersect quoting time cause abstention. A missing
required slot or a session with no eligible candle has no usable extremes.
The manifest, basis, receipt and candle evidence must be available at the
effective cut. A later record cannot reopen that cut.

The replay consumes one immutable inventory for relative liquidity, London
context and session-extreme TP. Extrema are max high and min low of the
eligible candles, with all ties and the original candles preserved. Nominal
session timestamps still govern event ordering and documentary historical
context. The effective cut is the actual availability gate for the new
decision. H4 and M5/M1 keep their existing causal guards and requirements.
No market calendar service, active profile change or canonical admission is
introduced.

## December illustration

If independently verified for December 7–8, a complete 17:00–18:00 closure
and partial 18:00–19:00 reopen slot yields eight Asia and six London candles
with complete observed evidence. This example is synthetic. It does not
qualify the December 7 provider schedule or the Tuesday M5/M1 prefix. The
live clock estimate still has to cover London from its start and the lower
timeframe and snapshot qualifications must be observable at their cuts.
