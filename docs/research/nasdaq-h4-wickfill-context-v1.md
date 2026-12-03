# Nasdaq H4 Wickfill Context V1

`EXP-NQ-H4-WICKFILL-CONTEXT-V1` / `1.0.0` compares a variable-duration
Wickfill sequence against the frozen persistent H4 scenario comparison.

The [audited specification](../strategies/nasdaq/strategy-specification.md#94-wickfill)
records a structural breakout, extension wick, movement away and renewed
impulse. The audited examples leave the exact wick selector, depth,
completion threshold and scenario precedence unresolved. Human-reviewed
decision texts S1, S3 and S9 were matched to their SHA-256 pins in
[ADR 0026](../decisions/0026-define-nasdaq-wickfill-scenario-2-applicability.md).
S9 establishes pre-open context for a specific historical SELL. Its
original video and screenshots were unavailable for direct inspection.
This experiment uses the existing Standard research chain. The audited
Scenario 2 SELL has separate London sweep and human-reviewed reversal
requirements.

[CME Group](https://www.cmegroup.com/education/courses/technical-analysis/chart-types-candlestick-line-bar)
documents body and wick coordinates.
[Fidelity](https://www.fidelity.com/bin-public/060_www_fidelity_com/documents/learning-center/Transcript_Chart%20patterns_v2.pdf#page=18)
discusses pullbacks after a breakout. These sources inform terminology and
do not establish this strategy's sequence or parameters.

## Frozen assumptions

- Use the same persistent H4 history, structural profiles and strict
  Breakout events. The breakout candle supplies the wick body edge and
  price extreme. An exact 08:00 Bogotá H4 close and the existing preparation
  coverage and structure checks still apply.
- Allow the same three stages to span more than three adjacent candles.
  The first distinct closed retracement must close away from the wick base
  and remain strictly on the breakout side. An exact base touch does not
  constitute retracement. A tip test before that distinct close consumes
  the opportunity. A later candle can confirm at an exact tip touch if
  it covers the wick from its base and closes strictly beyond the base
  in the original direction. Partial reach and gap ambiguity are evidence
  only. A full test without the required close terminates that sequence.
- End the sequence at the first gap, loss of the breakout side, opposing
  structural penetration or subsequent structural event. No sequence state
  crosses an unclassified gap. Earlier full renewals are documentary
  evidence. A unique renewal must be confirmed at the preparation close
  to add a directional decision. Frozen decisions take precedence and
  competing origins abstain.
- Reuse directional H1 liquidity eligibility, the M5/M1 confirmation
  chain, optional FVG, both entry models and the existing stop and target
  variants. Use the pinned Development inputs and all three modeled clock
  hypotheses. Both safety flags remain false.

Run `nasdaq-retrospective-development --packet <absolute-json> --sha256 <digest> --output <fresh-absolute-directory> --compare-h4-wickfill-context`
for each July, August and October packet.

## Development results

The 192 cuts reproduced frozen scenarios and all eight combinations of
bracket policy and entry model. The extended sequence detected 88, 94
and 88 distinct breakout origins per H4 profile under UTC, UTC+3 and
UTC+2 respectively. The frozen sequence detected 85, 86 and 85.
An origin can appear as pending at one cut and terminal at another.
The table deduplicates by profile, origin, observation close and status.

| Sequence state | UTC | UTC+3 | UTC+2 |
| --- | ---: | ---: | ---: |
| Tip reached before distinct retracement | 57 | 59 | 57 |
| Breakout side lost | 19 | 19 | 19 |
| Superseded by structural event | 7 | 7 | 7 |
| Opposing structure penetrated | 3 | 3 | 3 |
| Awaiting retracement | 8 | 27 | 8 |
| Awaiting renewal | 2 | 1 | 2 |
| Selected Wickfill | 0 | 0 | 0 |

Under UTC+3, the frozen detector reported 79 short sequences without the
required adjacent retracement, four that failed to reach the wick, two
partial reaches and one historical full reach. The latter was at 01:00
UTC on July 15 under the modeled clock, twelve hours before preparation.
At that same close the new sequence recorded that a structural event
superseded it. At preparation there were 77 insufficient-pivot cuts, 45
without renewal, 39 with unclassified H4 gaps, 23 with a frozen or
competing scenario, and eight with ambiguous structure. These are
profile/day observations. UTC and UTC+2 lacked the exact preparation
close on all 192 profile/day cuts per clock.

The UTC+3 scenario arm retained 16 directions, all Breakout, 32 liquidity
references, three sweeps, one M5 trigger, two M1 realignments and two
complete setup references. Each entry model and bracket policy retained
one unique event across all profiles. UTC and UTC+2 had zero scenario
progression or entries. There were no new Wickfill entries.

### Gross outcome of the surviving scenario event

Values are for immediate / delayed entry under UTC+3. Rows and profiles
share the same underlying event. The 3/3 profile produced zero entries
for every policy. Both comparison branches produced identical rows.

| Stop / target policy | 1/1 | 2/2 |
| --- | --- | --- |
| Frozen or active stop / nearest M5 swing | TP +0.333 R / +0.604 R | TP +0.262 R / +0.456 R |
| Frozen or active stop / nearest session extreme | SL −1 R / −1 R | SL −1 R / −1 R |
| Active stop / structural sources | SL −1 R / −1 R | SL −1 R / −1 R |
| Active stop / untouched structural target | SL −1 R / −1 R | SL −1 R / −1 R |

The local reports are under `C:/MoneyWay/session/nasdaq-h4-wickfill-context-v1`.
Each month directory contains `nasdaq-retrospective-development.json`.

| Month | Report SHA-256 |
| --- | --- |
| 2026-07 | `135b6729fbb1dd2353133f19e23bd120ce0529cf29e943544c72c31999d79619` |
| 2026-08 | `8e82d95ec844e411aeee99eaff6e535fdfd0bab9b22506cc166b37733eb08d8e` |
| 2026-10 | `6836df16356e836ec76b73a97c41b8bd798cc684d8c0b90987db6a6b44d1f3c2` |
