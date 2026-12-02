# Nasdaq H4 scenario context research V1

`EXP-NQ-H4-SCENARIO-CONTEXT-V1` / `1.0.0` pairs the existing H4
liquidity baseline with a directional hypothesis derived from preparation
scenario evidence. It uses the ADR 0029 October Development packet and each
of its three clock hypotheses independently.

## Evidence and comparison

The audited source distinguishes a relevant structural level, larger
structure, the current Breakout/Wickfill/Fakeout scenario, and permitted
direction. The fixed geometric pivot widths, the persistent paired trend
as a gate for H1, the 40-hour window, exact modeled preparation close and
one-close Fakeout horizon are research choices. The audit does not make
the sign of a global geometric trend a necessary test for classifying a
close across a relevant level. The frozen arm checks a persistent pair
and protective close, so it can pass with no current scenario and abstain
on mixed structure even with a qualified reference event.
[Audited H4 specification](../strategies/nasdaq/strategy-specification.md#93-breakout) ·
[Frozen H4 liquidity research](nasdaq-h4-liquidity-chain-v1.md)

The scenario arm retains the baseline exact preparation close, the same
bounded history and profiles 1/1, 2/2 and 3/3, and the baseline one-close
horizon. It reuses V1 classifications through the existing causal H4
projection. A usable directional hypothesis needs a continuous source
prefix, sufficient confirmed pivots, a non-indeterminate structural
pair and exactly one event at preparation on a pivot confirmed by the
event candle's open. A mixed pair can meet those conditions. The parent
classification and event direction remain separate evidence.

- Strict Breakout supplies its observed side as a directional hypothesis.
- Delayed Fakeout retains the original breakout and the subsequent
  return close. Reversal against the failed breakout is a research
  hypothesis. The audited effect on bias remains unresolved.
- A same-bar V1 immediate rejection remains documentary evidence. The
  audited Fakeout example requires a subsequent inside close.
- Wick penetration and full geometric reach remain visible. Neither
  provides the full Breakout, retracement and renewed impulse sequence or
  resolves the audited Wickfill boundaries. Wickfill remains unresolved.
- Two-sided penetration or competing events at preparation cause
  abstention. Earlier events remain documentary without an inferred
  expiry or carry-forward policy.

The scenario arm uses the existing direction-to-H1 filter and downstream
sweep, M5 SC/IFVG, optional FVG and M1/SL/TP projections. This compares
research candidates with nominal closed-bar availability. Published
versions, temporal admission and operational authorization retain their
existing contracts.
[Context V1](nasdaq-h4-context-candidate-v1.md) ·
[Causal context V2](nasdaq-h4-causal-context-research-v2.md) ·
[Context continuity V3](nasdaq-h4-context-continuity-research-v3.md) ·
[ADR 0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md)

Use the ADR 0029 command with the frozen packet, a fresh output directory
and the Worker flag `--compare-h4-scenarios`. The report retains the
unchanged baseline, observed scenario evidence, selected hypothesis,
progression and first blockers for each profile and date.

## October Development result

All 66 baseline date/clock cuts match the frozen October report. Direct
UTC and UTC+2 lack an exact preparation close on all 22 dates. Each has
one Breakout and two delayed-Fakeout observations on the latest available
candle for profile 1/1. They remain earlier documentary evidence.

At the exact preparation close under UTC+3, profile 1/1 identifies six
geometric Breakout observations and three immediate rejections, with no
delayed Fakeout. Three Breakouts supply a directional hypothesis after
the preparation gates. October 14 is Sell with mixed structure, October
27 is Buy with bullish structure, and October 30 is Sell with bearish
structure. The mixed date adds two eligible H1 highs. The six eligible
references across those dates produce no qualifying sweep. One reference
also has an out-of-window take under a different policy. Progression to
M5, M1 and complete reference geometry remains zero in all arms.

The 19 remaining UTC+3 profile 1/1 dates first abstain for insufficient
confirmed pivots (11), unclassified gaps (four), indeterminate structure
(two), immediate rejection without a subsequent return (one), or no
qualified event at preparation (one). Profiles 2/2 and 3/3 each abstain
for insufficient pivots on 18 dates and gaps on four. No Wickfill
classification is established by the observed wick reaches.
