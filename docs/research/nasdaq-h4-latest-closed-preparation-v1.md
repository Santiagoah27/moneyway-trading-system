# Nasdaq H4 latest closed preparation V1

`EXP-NQ-H4-LATEST-CLOSED-PREPARATION-V1` / `1.0.0` compares a
preparation snapshot against the frozen H4 liquidity candidate.

The audited strategy describes reviewing the relevant formally closed H4 at
08:00 Bogotá and refers to the normally aligned 08:00 candle. It gives no
explicit rejection rule for differently aligned broker candles or clock
hypotheses. The frozen research candidate explicitly requires exact equality
between the modeled H4 close and the preparation clock. This experiment
varies that requirement with no change to `NQ-H4-001`.
[Strategy specification](../strategies/nasdaq/strategy-specification.md#60-preparation-completion-nq-time-003) ·
[Frozen candidate](nasdaq-h4-liquidity-chain-v1.md#comparación-versionada)

The decision timestamp remains 08:00 Bogotá. Use the latest closed H4
observable by that timestamp. Inside the same 40-hour history, align the
leading boundary forward to the first full slot on the projected H4 grid.
An off-grid partial leading or trailing slot contributes no candle. The
boundary is computed from the grid independently of whether the first
complete bar exists. Missing complete slots still trigger the existing
history/gap abstention. Pivots require the same timely right-side closes.
All three pivot profiles, direction filtering, 08:30–11:30 research window
and M5/M1/SL/TP evaluators are unchanged. The pair is frozen at preparation
for both arms, including if another H4 closes during the research window.

Only the explicit ADR 0029 Development mode exposes this comparison.
Modeled availability, experimental geometry, and no-admission/no-signal
flags retain their existing meanings. No clock is selected.
[ADR 0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md)

Reuse the hash-pinned October packet and the command in ADR 0029. Use a new
output directory and append `--compare-h4-preparation` to the Worker
arguments. The report includes the frozen result, the comparison by date and
profile, observed H4 close and age, unclassified gaps, confirmed pivot counts,
direction-based exclusions, and first downstream blocks. Its primary H4
reason prioritizes the exact boundary in the frozen arm; the gap list
separately exposes missing full slots that can coexist with that reason.
Sweep blockers retain both policy associations and distinct reference counts.

## October Development result

All 66 frozen date/clock cuts reproduce the original ADR 0029 results.
Under direct UTC and UTC+2 the frozen arm rejects all dates at the exact
close gate. For either hypothesis, the alternative rejects profile 1/1 on
14 dates for insufficient confirmed pivots, four for unclassified gaps,
three for mixed structure and one for indeterminate structure. Profiles
2/2 and 3/3 each reject 18 dates for insufficient confirmed pivots and four
for unclassified gaps. The alternative adds no direction or downstream
progression on those clocks.

UTC+3 agrees across preparation policies. For profile 1/1 the 22 dates split
into 11 with insufficient confirmed pivots, four with unclassified gaps,
three mixed, two indeterminate and two with direction. The four gaps land
on October 5, 12, 19 and 26 under all clocks. Profiles 2/2 and 3/3 each
abstain on four gap days and 18 insufficient-pivot days.

Only October 27 (Buy) and October 30 (Sell) yield H4 direction. Four H1
references are eligible and four are direction-excluded. Across the tested
sweep policies the eligible references produce no qualifying event or a
sweep outside the window. No H4 arm reaches an eligible sweep, M5 trigger,
M1 realignment or complete geometry.

For profile 1/1, the 19 distinct complete UTC+3 control geometries fall
on insufficient-pivot dates (six), gap dates (four), mixed dates (six),
and opposite-side references (three). For each of profiles 2/2 and 3/3
the same control events fall on insufficient-pivot dates (15) and gap
dates (four). These are event counts within each comparison arm, not
separate executions.
