# Conditional Nasdaq H1 retrospective trade simulation V1

## Contract

`EXP-NQ-CONDITIONAL-H1-TRADE-SIMULATION-V1` version `1.0.0` consumes the
existing `EXP-NQ-CONDITIONAL-H1-DECISION-V1` version `1.0.0` result in the
isolated Worker. The October Development packet and reproduced decision
report are pinned to SHA-256
`6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b` and
`a636483d6386ebfbc3278e277fbf77abc3423aba4a2452a1dcadd396326e22ae`.
The only tested execution hypothesis is UTC+3 on that packet for
OANDA_Global-Demo-1 / US100. UTC and UTC+2 retain their input abstentions
and the three-way agreement retains its original status. October is
research-exposed Development. Nominal close models observability and
does not authenticate provider UTC, publication, acquisition or finality.

Preparation at 08:00, Asia [17:00, 02:00), London [02:00, 08:00) and the
entry window [08:30, 11:30) use America/Bogota. Complete H1 inventory and
M5/M1 coverage remain mandatory. Keep upstream take, SC or IFVG, optional
continuation FVG, pullback and realignment policies. Preserve the first
upstream blocker on every branch, including `SessionLifecycleUnresolved`.
The older retrospective bracket model does not establish session lifecycle
and its ability to fill a bracket does not resolve that blocker. The
canonical human-observation lifecycle and qualified prospective consumer
have different inputs and cannot close it for this packet. No October
branch can proceed without upstream lifecycle evidence. Positive simulation
fixtures can exercise the downstream contract with explicit synthetic
eligibility, without turning the October observations into eligible setups.

For an otherwise eligible realignment, use the existing M5 1/1 confirmed
structural stop with ActiveStop, BUY HL and SELL LH, and
`NearestAuditedSessionExtreme` from the existing target evaluator. These
are a single prespecified lane. Preserve upstream missing geometry and
require positive, directionally valid levels. Freeze stop and target at
the signal close. At modeled entry reuse the existing stop provenance,
continuity and adverse-close checks. Later structure can disqualify the
frozen stop but cannot replace it. An unavailable target abstains.

Merge support for the same exact market realignment. Reuse the delayed
OHLC model's earliest observable eligible bracket reservation. Ties
between distinct signals at the same cut abstain. The first reservation
consumes the one attempt even if its entry is rejected or uncertain.
No second entry or re-entry is permitted. At signal close T, require the
closed waiting minute beginning at T and the closed entry minute
beginning at T+1 minute. The modeled entry at the latter open must be
strictly within both the bracket and the entry window. A bracket touch
during the waiting minute rejects entry. Report entry only after its
minute closes. No finalized range of an unfinished minute is consulted.

Reuse the existing OHLC exit model and October 11:30 observation cut.
From the modeled entry onward, use contiguous closed M1 evidence.
An adverse stop gap uses its opening price and a marketable target
opening uses the target price. For an opening between the levels, use a
single contacted level. Two contacts in the same minute leave order
unresolved. A missing minute or an open position at the observation cut
is incomplete. The entry window never triggers liquidation. There is no
cross-session carry in this research model.

Retain branch, signal, reservation and outcome reasons and their cuts.
R is gross directional gain divided by modeled initial risk. Gross sum,
expectancy, profit factor, win rate and maximum drawdown use resolved
trades in entry order, with drawdown from an initial zero. Win rate uses
resolved TP plus SL as its denominator. An unresolved or incomplete
entry contributes no R, is counted separately and breaks the observable
losing streak. No settled metrics are available with an empty resolved
sample. Profit factor is unavailable with zero gross losses. Sensitivity
to the largest winning trade compares gross R and expectancy with and
without that trade. Net R and execution costs are unavailable.

The modeled open is a price proxy. Qualified Bid/Ask, broker constraints,
costs, sizing and actual executability require separate evidence. This
report cannot grant canonical admission, qualified temporal status,
operational signals or prospective execution. No ACTIVE or frozen V2
contract is changed.

## Reproduction

```text
nasdaq-retrospective-development --packet <absolute-json> --sha256 <packet-sha256> --output <new-directory> --simulate-conditional-h1-trades
```

## October Development result

UTC+3 had 4,224 branch associations and 38 distinct realignments across
19 of 22 sessions. The 816 associations reaching realignment were blocked
by unavailable structural SL (416) or unresolved session lifecycle (400).
There were no reservations or modeled entries. Settled and net performance
are unavailable. All UTC and UTC+2 observations abstained for incomplete
H1 inventory. The three-interpretation result remained `InsufficientEvidence`
for every session.

Result SHA-256
`dcec4fb57b5bfa77e281740fd0a11d2669616a1e40bcdf5798ce85708f53143c`.

[Conditional H1 decision](nasdaq-conditional-h1-decision-v1.md) ·
[Retrospective bracket](nasdaq-trade-outcome-simulation-v1.md) ·
[ActiveStop](nasdaq-active-structural-stop-v1.md) ·
[Structural protection](nasdaq-executable-structural-protection-v1.md) ·
[ADR 0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md) ·
[ADR 0032](../decisions/0032-causal-prospective-research-clock.md)
