# Conditional Nasdaq H1 lifecycle V3

`EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V3` version `3.0.0` tests an
experimental replacement rule under [ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md).
The audited concept permits a compatible extension to preserve the sequence
before Step 4. The deterministic replacement policy below is a research
hypothesis. [Lifecycle V2](nasdaq-conditional-h1-lifecycle-v2.md) remains
the experimental control.

- Keep the original initiating take, session, direction, sequence identity
  and cancellation target. Retain all observable compatible H1 reference
  penetrations and their source M5 observations.
- Before the first M5 confirmation, a closed and observable M5 with a
  strictly higher wick for SELL or strictly lower wick for BUY may replace
  the sweep anchor. An additional same-side reference without a stricter
  extreme does not replace it. Keep the initial anchor and every accepted
  revision with its exact source candle and member observations.
- Evaluate a replacement only from source-verified penetrations in its own
  candle. Reuse the existing SC producer's pre-event snapshot and IFVG
  sequence checks, with the replacement candle as the new sweep event.
  The producer can abstain on missing or unresolved structural evidence.
  Earlier confirmations retain their original anchor. A potential
  confirmation at the replacement close, against either anchor, leaves
  ordering unresolved and blocks that revision.
- Keep target cancellation, opposite takes, coverage, grouped-confirmation
  agreement and terminal safeguards. After Step 4, keep the confirmed
  trigger and its anchor under the existing rules.
- Any integrated replay is an opt-in comparison with the same bracket,
  reservation, entry and exit rules. October remains sealed Development
  evidence under the existing UTC+3 hypothesis. The replay grants no
  admission or operational authorization.

## Sealed October Development comparison

The offline comparison used the packet pinned to SHA-256
`6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b`.
For each session, it used H1 from 17:00 on the prior day through 08:00,
and M5 and M1 from 02:00 through 11:30 in America/Bogota. It calls
`NasdaqConditionalH1TradeSimulationV2.EvaluateWithLifecycleV3` under
`EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V3-SIMULATION-V2`. The default simulation
still uses Lifecycle V2. Both pass the signal through the same Bracket
Eligibility V1 and OHLC replay contracts.

| October | V2 anchor blocker | V3 after replacement |
| --- | --- | --- |
| 1 | 08:50 | SC at 09:35, realignment at 09:37. Frozen SL breached without eligible replacement before the signal. |
| 12 | 09:10 | SC at 10:45, realignment and reservation at 10:49, modeled entry at 10:50. Incomplete at the 11:30 cut. |
| 16 | 08:40 | SC at 09:35, realignment and reservation at 09:48, modeled entry at 09:49. SL observed at 10:05 for −1 R. |
| 20 | 08:40 | Revisions at 08:40 and 08:45. Unresolved replacement and confirmation order at 08:50. |
| 29 | 08:40 | IFVG at 09:05, realignment and reservation at 09:15, modeled entry at 09:16. Lifecycle context invalidated at 09:50 after entry. OHLC outcome incomplete at 11:30. |
| 30 | 08:40 | SC at 09:00, realignment at 09:32. Frozen SL breached without eligible replacement before the signal. |

Six of 22 sessions realigned. Four had an eligible bracket, reserved and
entered. There was one TP, one SL, zero ambiguous trade outcomes and two
incomplete outcomes without an exit before 11:30. Settled gross R was
−0.5273972603 across two resolved trades. Net R was unavailable. October 21
retained its 08:57 reservation, 08:58 entry and +0.4726027397 R TP. The
UTC and UTC+2 arms retained all 22 H1 inventory abstentions each.
