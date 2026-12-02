# Nasdaq Research Trade Diagnostics V1

`EXP-NQ-TRADE-DIAGNOSTICS-V1` explains the October Development results
of Trade Outcome Simulation V1. It runs the same simulator and keeps
each of the six profiles, three clock hypotheses and seven arms
independent. H1 control outcomes do not establish H4 strategy performance.
Use the ADR 0029 command with the original hash-pinned October packet,
a fresh output directory and the Worker flag `--diagnose-trade-outcomes`.
The diagnostic envelope preserves the simulation rows and counts.
[Trade Outcome Simulation V1](nasdaq-trade-outcome-simulation-v1.md) ·
[ADR 0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md)

## Measurements

Planned SL and TP distances use the M1 realignment close. Modeled
distances use the simulated open. Reward-to-risk requires both distances
to be strictly positive. Distances are directional index points.

MFE and MAE use closed M1 price ranges from the modeled entry, with no
carry past the first source gap or observation cutoff. For a terminal
touch within a candle, the lower endpoint uses only complete earlier
candles and the terminal candle's open. The upper endpoint includes the
terminal range, which can include prices occurring after the modeled
exit. An exit modeled at the open uses only that open from the terminal
candle. Report the possible elapsed-time interval from entry to modeled
resolution. This interval is exact only for an opening-price outcome.
No time to resolution is reported when the simulation is incomplete or
when order is unknown.

Distributions group each distinct realignment result once per dimension,
profile, clock and arm. Retain all supporting trigger types and liquidity
sources as a single combined category if branches disagree. Distinguish
the operating date and the Asia/London reference category. Optional FVG
evidence comes from the exact supporting trigger and must be observable
by the M1 realignment. An IFVG trigger by itself is not an optional
continuation FVG. Retain conflicting branch statuses without inferring
confirmation from later evidence.

Attribution separates expected execution-model rejection, missing source
coverage, unresolved order, modeled stop and an open position at the
observation cutoff. A modeled stop stays `Inconclusive` for canonical
loss review because rule compliance and execution were not established.
The `ValidStrategyLoss` category requires evidence that the strategy
rules were respected. Model rejections and missing coverage are kept
distinct from actual execution errors, interpretation errors and rule
violations. A timing discrepancy is reported separately against the
published entry window.

## Audited cutoff

NQ-TIME-002 and the Video 3 review at approximately 04:15–04:30 establish
11:00 Bogotá as the exclusive end of new or unfinished entry acquisition.
NQ-Q-SC-002 leaves management of open positions after 11:00 unresolved.
The 11:30 Development observation cutoff of Simulation V1 does not create
a forced exit. Retain an incomplete outcome if the observed prefix ends
with an open position. No prices outside the existing cutoff are used.
[Rule catalog](../strategies/nasdaq/rule-catalog.md) ·
[Post-entry open question](../strategies/nasdaq/open-questions.md)

## October Development findings

The diagnostic output matches all 66 frozen simulation date/clock cuts.
There are seven, 19 and 20 complete H1 setups in direct UTC, UTC+3 and
UTC+2. All H4-conditioned arms remain at zero. The open-at-cutoff counts
range from zero to two across the six direct-UTC profiles, two to four
under UTC+3, and one to three under UTC+2. No stop is established as a
canonical valid strategy loss or as a canonical strategy failure.

For SL 1/1 and session-extreme TP under UTC+3, eight entries include
seven IFVG and one SC. Optional FVG evidence is absent within the
evaluated branch on seven and differs across branches on one. Four
positions are unresolved at the observation cutoff. Their MFE is 21.3
to 87.3 points against modeled targets 145.8 to 255.8 points away.
The remaining four outcomes are resolved within a 4-to-13-minute
evidence-close range. This sample distinguishes incomplete observation
from a demonstrated approach to TP.

UTC+2 contains three distinct entry events at or after 11:00 across
profiles. Keep them identifiable as entries under the experimental
window; the audited entry window does not admit them.
