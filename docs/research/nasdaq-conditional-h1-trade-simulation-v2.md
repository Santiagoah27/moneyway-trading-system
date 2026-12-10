# Conditional Nasdaq H1 integrated retrospective simulation V2

`EXP-NQ-CONDITIONAL-H1-TRADE-SIMULATION-V2` version `2.0.0` is an isolated
research candidate under [ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md)
and [ADR 0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md).
It composes [Lifecycle V2](nasdaq-conditional-h1-lifecycle-v2.md) with
[Bracket Eligibility V1](nasdaq-conditional-h1-bracket-eligibility-v1.md).
[Trade Simulation V1](nasdaq-conditional-h1-trade-simulation-v1.md) remains the
frozen control.

At the retained first realignment T, replay the market and bracket through
that exact close. Reserve once at T only for a structurally eligible
bracket, freezing its ActiveStop pivot and matched lifecycle target. The
reserved attempt survives rejection, uncertainty or incomplete evidence.
At the waiting minute close T+1, recheck the same lifecycle lineage,
realignment and target, and revalidate the frozen stop. An invalidated or
unresolved lifecycle prevents entry. Close evidence at T+1 participates in
that check. The entry minute's range does not participate in pre-entry
validation.

Reuse the delayed OHLC entry at T+1 open, waiting-minute touch and
modeled-open feasibility checks, and report any entry only once its minute
closes. Evaluate exits with the existing OHLC contract through the
11:30 America/Bogota observation cut. An entry and a settled outcome are
separate from the reservation. Net R remains unavailable. This is nominal
bar-close Development evidence. Prospective executable Bid/Ask and broker
feasibility are unavailable in this contract.

## Reproduction

```text
nasdaq-retrospective-development --packet <absolute-json> --sha256 6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b --output <new-directory-outside-packet> --simulate-conditional-h1-trades-v2
```

## Sealed October Development result

October 21 under UTC+3 retained the 08:45 Asia Low take, 08:50 SC and
08:57 reclaim in America/Bogota. It reserved the BUY bracket at 08:57
with SL 29654.5 and TP 29762.0. The waiting minute closed with the
same eligible lineage and protection. The modeled 08:58 open was
29727.5, observable under the contract at 08:59. Initial risk was
73.0 points and reward distance was 34.5 points. The 09:02–09:03
minute reached only TP, settling at 29762.0 for +0.4726027397 R gross.
The causal replay had no reservation at 08:56, no reported entry
through 08:58, and no resolved exit through 09:02. Removing candles
after each tested cut left its entire report unchanged.

Of 22 sessions, 21 stopped before realignment. Six had unresolved
same-side anchor replacement, six had an already reached target, four
had unresolved take/trigger ordering, three had ambiguous first triggers,
one had simultaneous material events and one had an opposite-side first
take. One session realigned, passed the bracket, reserved and entered.
There was one TP, zero SL, and zero ambiguous or incomplete outcomes
after entry. Gross R and expectancy were both +0.4726027397 R with
one settled trade, a 1/1 win rate and zero modeled drawdown. Profit
factor and Net R were unavailable. The UTC and UTC+2 arms each
abstained in all 22 sessions for missing required H1 inventory.

Reproduced V2 report SHA-256
`68fec9d4a79de7f427d6d5cc14e450feff8af47d8aecd3e4971bfabf95e0070d`.
