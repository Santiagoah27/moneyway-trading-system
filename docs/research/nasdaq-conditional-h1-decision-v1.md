# Conditional Nasdaq H1 decision V1

`EXP-NQ-CONDITIONAL-H1-DECISION-V1` version `1.0.0` is an isolated,
retrospective Development decision candidate. It reuses the frozen H1
inventory and downstream research evaluators. A decision is a set of observed
branches through liquidity take, SC or IFVG, optional continuation FVG,
pullback and realignment. No branch is selected for entry.

## Prespecified October comparison

Only the original, digest-pinned October 2026 Development packet for
OANDA Global Markets Limited / OANDA_Global-Demo-1 / US100 is admitted.
The ADR 0029 set of 0, +2 and +3 hours applies to that packet and only
its authorized dates and warmup. Interpret each original timestamp once,
as a native epoch coordinate minus the offset. Grid phase is the packet's
native opening phase for each period, projected by that offset. These are
the ADR's representation and server-clock sensitivity hypotheses, with
no extension to other dates or independent confirmation. The set is
fixed for this run. October outcomes were already research-exposed.

The retrospective packet and this specification are available to the
offline run. Neither establishes historical publication, verified UTC
acquisition, provider finality or availability at an earlier live decision.
There is no prospective mode in this candidate. Review status is pending
independent validation. The December 7 correlations are outside its scope.

## Rules and qualification differences

Use nominal preparation at 08:00 Bogota, Asia [17:00, 02:00), London
[02:00, 08:00), and the frozen [08:30, 11:30) experimental sequence
configurations. Use nominal close as modeled availability. All 15 H1
slots are required because the packet has no qualified dated quote/trade
schedule. A possible quote interval remains required even if trade is
closed. A partial interval still requires its real H1 candle. This V1
grants no closure waivers. It requires complete M5/M1 closed slots from
London through the analysis cut, with no missing candles or forming bars.
A complete packet supports modeled retrospective replay, with no live
handoff or claim of an observable prospective decision.

The H4 1/1 latest-closed experiment supplies an optional diagnostic,
including age and its own coverage/structure state. H4 is outside H1
agreement and does not block H1 when unavailable. Using a formally
closed candle reflects audited evidence. Exact-close equality, 40-hour
lookback, the pivot profiles and use of a last observable close on a
different phase are experimental rules.

One complete hypothesis is Conditional. Multiple complete hypotheses
must agree on H1 inputs, eligible references, lower-frame inputs and
the complete ordered branch observations to be Invariant. Differing
material observations yield Divergent and abstention. Unavailable
inputs yield InsufficientEvidence and abstention, with any observed
first divergence still reported. Identical counts, coincident events or
matching abstentions cannot establish invariance. An evaluated branch
may itself remain blocked by the existing rules, including ambiguous
event order. No canonical, execution, reservation, entry or exit
consumer accepts the report.

## Reproduction and review

Run the existing `nasdaq-retrospective-development` command with the
original October packet, its SHA-256, a new output directory and
`--conditional-h1-decision`. Recurring validation must independently
check packet identity, projection and complete closed prefixes, and
reproduce material divergence before examining trading outcomes.
Use October 13/20/27 to check that shared events, conflicting direction
and equal counts respectively preserve distinct material inputs.
Forward or independent evaluation requires separately approved evidence.
ADR 0032 and the frozen V2 consumer remain unchanged.
