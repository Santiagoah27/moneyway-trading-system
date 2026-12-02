# Nasdaq H4 Fakeout Return V1

`EXP-NQ-H4-FAKEOUT-RETURN-V1` / `1.0.0` compares an independent Fakeout
hypothesis with frozen persistent H4 and Scenario Context V1. The human
review confirms a failed breakout with a **new** candle closing back inside
the relevant zone. A wick return alone is insufficient. Zone boundaries,
elapsed time, tolerance, invalidation, directional bias and precedence
remain unresolved for NQ-H4-004.
[Audited evidence](../strategies/nasdaq/strategy-specification.md#95-fakeout).
IG describes the conceptual breach and return on either side, including
candle-close evidence.
[IG explanation](https://www.ig.com/en/trading-strategies/what-is-a-false-breakout-and-how-can-you-avoid-it--230130).

The candidate reuses the strict, previously confirmed scalar pivot and
closed-break predicates from EXP-NQ-H4-CONTEXT-V1. A strict close above a
confirmed high or below a confirmed low starts the existing track against
that same reference. The first strict close back to the other side within
the next two contiguous H4 candles records the research event at that
return candle's close. Equality and wick-only returns do not qualify.
A breach and rejection within one candle remains visible as immediate
rejection evidence. Two closes is the existing alternate Context V1
horizon. Scenario Context V1 uses one close.

An upper failure supplies a Sell hypothesis and a lower failure supplies
a Buy hypothesis. A competing event at preparation or strict penetration
of the opposing confirmed reference anywhere in the sequence blocks a
directional assignment. The candidate observes OHLC endpoints and ranges.
It makes no inference about a quote path inside a candle or the time of a
crossing between bars. A time gap blocks the sequence, even when the gap
is a documented closure. A strict close back inside the scalar reference
is a research proxy for the audited zone return.

The fixed preparation cut, 40-hour prefix, source gap gates, pivot profiles
and H1 through M1/SL/TP pipeline are those of Scenario Context V1. A return
earlier than the preparation close stays documentary. Continuation FVG is
optional. Both existing simulated-entry models run independently with
their six SL/TP lanes.

Run the Worker `nasdaq-retrospective-development` command with each approved
packet and digest using a fresh output directory and
`--compare-h4-fakeout`. The report includes the per-date comparisons,
original breakout and return evidence, downstream projections and
simulation outcomes. It inherits the [ADR 0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md)
availability model and [ADR 0030](../decisions/0030-authorize-retrospective-development-datasets.md)
dataset authorization. All clock interpretations remain hypotheses.
Canonical admission and operational signal flags remain false.

## Development comparison

The 64 approved dates yield 192 date/clock cuts. On October 14, profile
1/1 observes one additional bearish Fakeout at the second subsequent close.
Its modeled return is 12:00Z with direct UTC, 09:00Z with UTC+3 and 10:00Z
with UTC+2. These are three projections of the same event. All occur before
13:00Z preparation, so this event adds documentary coverage only.

At preparation, the new arm and Scenario Context V1 each select six
Breakouts under UTC+3 (one in July, two in August, three in October).
Their 12 eligible H1 references produce no sweeps, triggers, realignments,
complete setups or simulated executions. The persistent H4 baseline under
UTC+3 produces 12 references, nine sweeps, five triggers, five
realignments and three complete setups. The delayed model executes zero
of them, and the boundary model executes two distinct setups across its
six profiles. No other clock yields eligible H4 scenario directions.
