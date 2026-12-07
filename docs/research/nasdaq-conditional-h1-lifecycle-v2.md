# Conditional Nasdaq H1 lifecycle projector V2

The owner corrected the experimental first-take rule. One decisive closed
M5 can penetrate Asia High and London High and initiate one provisional
SELL sequence, or penetrate Asia Low and London Low and initiate one
provisional BUY sequence. Multiple same-side references alone do not
cause abstention. This correction does not establish a relation between
reference count and performance, risk or entry authority.

`EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V2` version `2.0.0` is a distinct
research hypothesis. V1 remains the experimental control with its
single-reference rule and report. The V2 policy has no effect on the
published strategy or the qualified prospective V2 profile.

## Deterministic differences

- On the first eligible M5, deduplicate strict penetrations by reference
  identity. Distinct references at equal prices remain distinct. Mixed
  sides in that M5 remain unresolved, with no direction or initiating
  group assigned. M1 does not break the tie.
- A compatible same-side group preserves each exact H1 reference, price,
  extreme source candle and E2 observation. All members share the M5
  open, close and wick. No member is primary and reporting order does
  not assign intrabar order. The grouped lineage ID is derived from
  the sorted exact member event IDs. A singleton retains the V1
  initiating observation and lineage ID.
- Use the same common sweep M5 to select the target from its close and
  assess a strictly farther subsequent wick. The existing producers
  evaluate each E2 member with the same sweep candle and frozen profiles.
  Repetitions of any initiating member are compatible while no farther
  wick or new same-side reference requires an anchor replacement before
  Step 4. A later replacement remains explicitly unresolved.
- Compare the first eligible material confirmation sets at the earliest
  cut reported by any member. A member without a corresponding event
  at that cut, or a different set of event IDs, is an unresolved
  confirmation conflict. Equivalent paths preserve every producer
  confirmation ID and agree on market event, interval, direction,
  frozen structural anchor and IFVG origin where applicable. Distinct
  tied market events or a take and trigger sharing the first M5 close
  retain the existing abstention. A later confirmation cannot settle an
  earlier conflict. Optional continuation FVG evidence is deduplicated
  across compatible member paths and remains optional.

The V1 window, preparation, coverage, target ranking and history,
cancellation, terminal states, SC or IFVG, M1 reclaim and clock scopes
remain in force. The grouped result still stops at
`EligibleForProtectionAndReservationEvaluation`. It does not check
brackets, reserve, simulate a trade or authorize an operational signal.

## October Development verification

Under UTC+3, V1 abstains on the first M5 for October 12, 27, 29 and 30.
V2 retains both Low references on October 12, 29 and 30 and both High
references on October 27. The next blocker is an unresolved same-side
anchor replacement at 09:10, 08:40 and 08:40 on October 12, 29 and 30
respectively, or a target already reached before selection on October 27
at 08:35. On October 21 both projectors retain the 08:45 Asia Low take,
08:50 SC and 08:57 realignment. These are market-sequence observations.
The verification evaluates neither brackets nor simulated trades.

[Conditional H1 lifecycle V1](nasdaq-conditional-h1-lifecycle-v1.md) ·
[ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md)
