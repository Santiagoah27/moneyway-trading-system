# Nasdaq continuation FVG confirmation comparison V1

`EXP-NQ-M5-CONTINUATION-BEFORE-REALIGNMENT-V1` / `1.0.0` compares two
research policies at the exact same trigger-anchored realignment. The
audited 2026-10-13 clarification makes the continuation FVG optional
support and supersedes earlier mandatory wording. SC or IFVG remains
the Step-4 trigger. An IFVG origin is not a separate continuation FVG.
The research predicate supplies no human quality approval.
[Audited FVG correction](../strategies/nasdaq/strategy-specification.md#13-fvg-confirmation)

For the required arm, keep a trigger's existing eligible directional
continuation zones with a modeled close strictly after its confirmation
and strictly before that branch's M1 realignment. Require the original
zone to remain present without inversion, invalidation or a source
limitation at that realignment. A tied close does not establish ordering.
Later formations and transitions cannot qualify or rewrite the decision.
Each evidence row carries episode, configuration, M1 profile, exact
trigger observation, market trigger, realignment and eligible zone IDs
and timings. Different branches sharing one market realignment do not
lend evidence to one another. The simulation may use a deduplicated
realignment if a complete branch supporting that event qualifies.

This is a timing gate on an existing realignment. The experiment retains
its trigger-anchored pullback and does not rerun the FVG-anchored M1
path. The optional arm and required arm use the same exposures, SL/TP
geometries, clocks and both entry models. Each profile reserves the same
first setup under both policies, and the failed required gate cannot
free that slot for a later setup. Existing overlaps and incomplete
execution remain distinct. Required simulation counters retain the
original candidate pool including rejected rows. Coverage behind the
gate is reported separately for realignments and complete geometry.

Run the existing retrospective Worker command with each authorized
October, July and August packet, a fresh output directory and
`--compare-fvg-confirmation`. The four sets of arm metrics use resolved
outcomes for gross R, expectancy, win rate and profit factor. A zero
loss denominator leaves profit factor unavailable. No grouping pools
clocks or SL/TP profiles. Original availability remains nominal and the
simulations remain non-operational.
[ADR 0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md) ·
[ADR 0030](../decisions/0030-authorize-retrospective-development-datasets.md) ·
[Entry timing comparison](nasdaq-causal-entry-timing-v1.md)

## Development result

Both optional timing models reproduce all 192 frozen date/clock cuts.
The H1 control retains 5 of 27, 15 of 71 and 9 of 59 complete reference
setups under direct UTC, UTC+3 and UTC+2. Unique delayed-open entries
across the six profiles decrease from 18 to 4, 38 to 6 and 36 to 4.
Unique boundary-open entries decrease from 21 to 4, 43 to 7 and 37 to 4.
These are counts within each clock and timing model.

The three complete persistent H4 setups under UTC+3 have no eligible
pre-realignment continuation FVG. Its two optional boundary-open events
therefore become zero under the required policy. The H4 scenario arm
has zero complete setups under both policies.
