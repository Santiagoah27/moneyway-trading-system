# Nasdaq H4 Wickfill Renewal V1

`EXP-NQ-H4-WICKFILL-RENEWAL-V1` / `1.0.0` adds a preparation-time
continuation hypothesis to the frozen Fakeout Return V1 scenario arm. It
uses the existing Development replay, pivots, H4 wick geometry, H1
direction filter and downstream M5/M1/SL/TP research.

## Audited scope

The human review confirms the concept of a breakout with an extension
wick, a retracement away from that extreme, and renewed travel through its
price space. Wick selection, the retracement threshold, touching versus
exceeding the tip, required close, and scenario precedence remain open
for NQ-H4-003.
[Nasdaq specification](../strategies/nasdaq/strategy-specification.md#94-wickfill).

ADR 0026 documents a pre-open bearish context with a completed macro
correction for the reviewed Scenario 2 SELL branch. That branch still
requires the selected London endpoint sweep and subsequently reviewed
bearish turn. The symmetric H4 hypotheses below describe generic
Wickfill price geometry. Their downstream comparison uses the standard
experimental H1-to-M1 pipeline. It neither automates that distinct
Scenario 2 branch nor treats the research geometry as its required
pre-open context, opening sweep or post-sweep reversal.
[ADR 0026](../decisions/0026-define-nasdaq-wickfill-scenario-2-applicability.md).

## Frozen research hypothesis

1. A strictly closed Context V1 Breakout on a previously confirmed
   structural pivot selects the breakout candle itself as the extension.
   For an upper wick its base is the greater of Open and Close and its
   tip is High. The lower wick mirrors these comparisons.
2. The immediately subsequent H4 candle closes strictly away from that
   base while remaining strictly on the breakout side of the structural
   reference. Its range has not yet touched the tip.
3. The third adjacent H4 candle tests renewal against the original wick
   using the Context V1 geometry. Exact touch of the base has zero reach.
   Partial reach remains evidence only. Full reach includes exact touch
   of the tip. Opening past the base into the wick is gap-ambiguous.
   A directional hypothesis requires full reach and a strict renewal
   close beyond the base toward the tip. Closed OHLC shows the range
   and endpoints, with no assertion of a tick path through the wick.

Only the renewal candle's modeled close confirms the sequence. Missing
intervals, opposing structural penetration or competing same-close
scenario evidence block its use. Selection requires that the confirming
close coincide with the existing preparation cut, with the same
40-hour history and structural gates. An earlier confirmation remains
historical evidence. Direction follows the original breakout for this
continuation hypothesis. If no unique Wickfill qualifies, the separate
baseline Breakout/Fakeout evidence remains available. A full candidate
competing at preparation with another scenario yields abstention.

## Reproduction

Run `nasdaq-retrospective-development` with each approved packet, digest,
a fresh output directory and `--compare-h4-wickfill`. The report retains
all three baselines and the independent Wickfill arm, geometric sequence
evidence and simulation under both frozen entry models. The six SL/TP
profiles and optional continuation FVG retain their existing definitions.
The three clock interpretations and nominal closing availability remain
research hypotheses.
[ADR 0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md) ·
[ADR 0030](../decisions/0030-authorize-retrospective-development-datasets.md).

## Development comparison

All 192 date/clock cuts reproduce the frozen persistent, Scenario Context
and Fakeout Return results. The counts below are sequence/profile
observations deduplicated within each clock. Counts across clocks do not
represent independent market events.

| Clock hypothesis | Sequences | Partial geometric reach | Full geometric reach | Wickfill at preparation |
|---|---:|---:|---:|---:|
| Direct UTC | 18 | 1 | 1 | 0 |
| UTC+3 | 29 | 1 | 2 | 0 |
| UTC+2 | 18 | 1 | 1 | 0 |

Under UTC+3, 28 sequences lack the prescribed separate retracement.
The single sequence that satisfies it fails to reach the original wick.
All 11 sequence/profile observations closing exactly at preparation
lack the prescribed retracement. The two alternate clock hypotheses
have no exact H4 preparation close.

The new comparison retains six qualifying baseline Breakouts under
UTC+3, with three Buy and three Sell hypotheses and 12 H1 references.
Those references produce zero sweeps, M5 triggers, M1 realignments,
complete setups or simulated entries. The independent persistent arm
produces 12 references, nine sweeps, five triggers, five realignments,
and three complete setups. Its two unique boundary-open simulated
entries and zero delayed entries remain baseline results.
