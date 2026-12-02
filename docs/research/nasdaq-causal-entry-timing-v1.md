# Nasdaq causal entry timing research V1

`EXP-NQ-M1-BOUNDARY-OPEN-BRACKET-V1` / `1.0.0` compares the
existing delayed-open simulator with an independently identified timing
hypothesis. It reuses the same frozen geometry, replay cursor, level
contacts, window, session reservation, cutoff and R calculations.

## Evidence and timing assumptions

The audited review of Video 3, approximately 09:45–10:35, establishes
the closed realignment candle as the final market confirmation for
bounded pre-entry eligibility. It permits equality of a separately
documented historical entry timestamp and eligibility. It does not
establish an execution price, next-open fill or the ordering of a
closing and opening observation with the same timestamp. The extra
minute in the frozen simulator is a research assumption.
[Audited entry timing](../strategies/nasdaq/strategy-specification.md#derived-same-close-pre-entry-eligibility) ·
[Delayed-open baseline](nasdaq-trade-outcome-simulation-v1.md)

On the nominal M1 grid, let T be the signal close and modeled availability
of the geometry. The signal candle opened before T. Its successor opens
at T, and the baseline considers entry at T plus one minute. The
alternative explicitly orders the signal close before the successor's
open at T. This is a modeled order at a shared timestamp. Use the
successor's open as the modeled price only after its bar closes at
T plus one minute. Keep entry evidence unavailable if that exact complete
minute is absent or unclosed. Do not skip to a later open or treat the
signal candle's own range as post-entry evidence.

The modeled opening price must be strictly inside the frozen SL/TP bracket.
Contacts in the successor's range can be post-entry in the alternative
and pre-entry in the baseline. A candle touching both levels with unknown
order remains unresolved and contributes no R. One setup reservation per
arm, profile and session remains in force, including after rejection or
ambiguity. Positions without an evidenced exit remain incomplete at the
observation cutoff. The existing experimental 11:30 entry window and
published 11:00 entry requirement remain separate. No execution latency,
fill availability, transaction cost or market timestamp is authenticated.

## Reproduction

Run each of the July, August and October authorized packets with the
existing ADR 0029/0030 Worker command, a fresh output directory and
`--compare-entry-timing`. The report pairs the baseline and alternative
by date, clock, arm, SL/TP profile and market realignment ID. It retains the
boundary candle, nominal time landmarks and each model's reported entry,
status, reason and settled R. Comparisons across profiles are sensitivity
analyses. They do not pool simulations or choose the best clock or profile.
[ADR 0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md) ·
[ADR 0030](../decisions/0030-authorize-retrospective-development-datasets.md)

## Development result

All 192 date/clock cuts match the frozen delayed-open rows. The two
alternative H4 entry events are confined to the persistent H4 1/1 arm
under UTC+3. The H4 scenario arm produces no complete setup.

- July 15, 09:07 Bogotá. The modeled long open is 29721.0, inside the
  bracket. The next-minute range reaches the 29720.4 stop. In the
  baseline this is pre-entry contact. In the alternative it is an SL
  of −1 R for the SL 3/3 combinations.
- August 14, 08:48 Bogotá. The modeled long open is 30178.1 and the
  minute spans 30168.8 to 30195.9. Both the SL 1/1 or 2/2 and the
  corresponding targets are reached, leaving the sequence unresolved.
  The 3/3 stop is below the observed low, so the existing TP model
  resolves at +0.65 R for the swing target and +0.69 R for the session
  target. These are alternatives for one entry event.
- August 14, 08:49 Bogotá. The second realignment remains rejected
  because the earlier setup already reserved the session.

Each shared modeled entry advances by one minute. The report retains
added and lost entries and the resolved-only metrics without selecting
a timing hypothesis for production.
