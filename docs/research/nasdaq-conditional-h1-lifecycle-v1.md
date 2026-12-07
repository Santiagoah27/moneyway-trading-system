# Conditional Nasdaq H1 lifecycle projector V1

The owner approved Alternative A as the isolated research hypothesis
`EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V1` version `1.0.0`. The projector derives a
market-sequence state from explicit closed-candle prefixes. It stops at
`EligibleForProtectionAndReservationEvaluation`. It creates no reservation,
entry, exit, canonical fact or operational signal.

## Inputs and causal boundaries

Use America/Bogota, nominal preparation at 08:00, the original Asia
[17:00, 02:00) and London [02:00, 08:00) H1 sessions, and the experimental
[08:30, 11:30) window. Require all 15 H1 slots at preparation and contiguous
exact M1/M5 coverage from London through each consumed cut. Closed M5 OHLC
must agree with its five closed M1 rows. A forming interval supplies no
evidence. H4 is diagnostic and is not an input to this projector.

The market-data scope is the sealed October Development packet
`6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b` for
OANDA_Global-Demo-1 / US100. The caller verifies and projects the original
packet. The projector accepts only its authorized weekdays and declared
UTC+3 hypothesis; UTC and UTC+2 retain abstention. Synthetic fixtures have
a separate input path. UTC+3 is not verified provider time. Studies use
nominal candle close as modeled availability.

Preserve the four exact H1 reference identities and all extreme source
candles. The existing contextual tracking producer supplies event identity
and closed observations. Deduplicate the same identity only; equal prices
do not merge distinct initiating references. The sequence identity is the
initiating take identity. Trace source identifiers, native opening
coordinates for the take, modeled cuts and material conflicts. Preserve
earlier states as later observations become visible.

## Take, target and confirmation

Use E2 observations. The first M5 opening within the window whose close is
strictly before its exclusive end and that penetrates exactly one reference
fixes the direction and lineage at its close. High requires strict greater
than and produces provisional SELL; Low requires strict less than and
produces provisional BUY. Several distinct references in the first M5
cause abstention even if finer bars suggest an order. Pre-window
penetrations remain history and may concern the initiating reference.

The take close fixes the nearest strictly favorable opposite session
extreme. BUY uses the lowest High above the close. SELL uses the highest
Low below it. Equal-price target references support one price and retain
every identity. Require closed M1 history for every selected reference
from the end of its source session through the take close. This excludes
its formation session. An already reached or exceeded threshold, missing
coverage or absent favorable level blocks selection, without promoting a
second target or fallback. Formation, modeled reference availability,
selection and subsequent contact remain distinct. Once active, the
threshold is reached on M1 High >= target for BUY or Low <= target for
SELL; this is modeled range evidence, not exact quote order.

Keep compatible same-side repetitions in the same lineage. Before M5
confirmation, a strictly farther wick or penetration of a different
same-side reference requires an unresolved anchor replacement and causes
abstention. After Step 4, same-side observations cannot replace the trigger.
Use closed M1 for observed opposite-side strict penetration after the take
and for target contact. This finer evidence cannot select the initial M5
take. An ordered opposite take or active target reach invalidates the
sequence. When material outcomes at a shared cutoff compete and order
cannot be established, abstain. The initial same-M5 take/trigger coincidence
is unresolved.

Reuse `StrictAfterSweep`, `WindowEventOnly`,
`FormationSequenceAfterConfirmation`, `MiddleCloseConfirmation` and
`PullbackRangeReclaim`. Consume the first unique material SC or IFVG of
the exact E2 take. Continuation FVG is optional. Equivalent SC hypothesis
observations can share one market event. Distinct tied events abstain.
Handle causal IFVG invalidation and source limits from the existing
evaluator. After that trigger, use the first eligible realignment of the
existing M1 scan and its exact pullback.

## Transitions

| Prior state | Observable condition | Result |
| --- | --- | --- |
| Uninitialized | Preparation cutoff and complete inventory and prefix | Prepared. Missing evidence at preparation produces InsufficientEvidence. |
| Prepared | Window opening with continuous evidence through that boundary | WaitingForLiquidityTake. Earlier interactions remain history. |
| WaitingForLiquidityTake | First eligible closed M5 with unique strict penetration; favorable target passes prior history | WaitingForM5Confirmation, binding take, line and target. Multiple references, unavailable history or previously reached target produce InsufficientEvidence. |
| WaitingForM5Confirmation | Compatible repeat | Keep the same anchor and lineage. An unresolved extension produces InsufficientEvidence. |
| WaitingForM5Confirmation | Unique later eligible SC or IFVG for the selected lineage | WaitingForM1Realignment. |
| WaitingForM1Realignment | First eligible closed reclaim and exact pullback | EligibleForProtectionAndReservationEvaluation. |
| Any active pre-entry state | Ordered opposite take, active target reach or trigger invalidation | Invalidated. If ordering could change the result and remains ambiguous, InsufficientEvidence. |
| Any nonterminal state | First missing or inconsistent required interval | InsufficientEvidence at its first observable cutoff. |
| Any nonterminal state | Exclusive window end | SessionTerminated. A transition at the exclusive boundary cannot create eligibility. |
| Invalidated, InsufficientEvidence or SessionTerminated | Any later observation | Keep the terminal state and its reason; never revive or replace the sequence. |

The final positive state only supplies market-sequence evidence. In a
separately approved integration, the existing TP selector must agree on
the exact target price and source identities, and ActiveStop must pass
independently. Preserve the existing single attempt consumed on
reservation and the separate one-trade/no-reentry restriction. This
projector does not use reservations to derive sequence eligibility.

## Explicit deviations

The audited mentor path uses reviewed H4 direction and relevant takes,
supports a same-side lineage update where the anchor is established, and
uses its own operational cutoff. This hypothesis instead uses an M5
first-unique rule over the H1 session extrema, abstains where an anchor
replacement would be required, uses the experimental 11:30 cutoff and
applies the closed-range target policy above. The TP identity requirement
is a proposed research composition. These choices do not change the
published strategy, Conditional Decision V1, Trade Simulation V1 or V2.

## Acceptance evidence

The literal synthetic recipe from the proposal produces both an SC and an
IFVG at 08:40 with the existing evaluators. It is retained as an ambiguity
regression. For the positive and target-cancellation fixtures, form the
same synthetic IFVG one M5 earlier and keep an intervening high above the
inversion close to avoid the incidental SC. M5 is aggregated from the M1
fixture. The take and target stay at 08:35, the unique IFVG is at 08:40,
and the M1 reclaim is at 08:42. In the cancellation case the active target
is reached at 08:41 and the subsequent reclaim cannot revive the sequence.

Read-only October checks verified the original packet projection and used
the existing evaluator-produced events. October 20 binds the BUY take at
08:35 and abstains on the same-side extension at 08:40. October 21 binds
the BUY take at 08:45, records the SC at 08:50 and the reclaim at 08:57 as
market-sequence evidence. October 27 abstains on the two references
penetrated in the first M5. No bracket or reservation was evaluated.

[ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md) ·
[Conditional H1 decision](nasdaq-conditional-h1-decision-v1.md) ·
[Audited lifecycle](../strategies/nasdaq/strategy-specification.md#62-pre-entry-lifecycle-and-cutoff)
