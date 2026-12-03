# Nasdaq H4 Fakeout Context V1

`EXP-NQ-H4-FAKEOUT-CONTEXT-V1` / `1.0.0` tests whether an earlier
confirmed Fakeout remains usable at preparation. The frozen comparison
includes persistent H4, Fakeout Return V1 and Wickfill Context V1.

The [audited specification §9.5](../strategies/nasdaq/strategy-specification.md#95-fakeout)
records the mentor's failed break of relevant structure and a new candle
closing back inside. Wick-only return is insufficient. The allowable
duration, relevant zone bounds, exact invalidation and directional bias
remain unresolved. [ADR 0026](../decisions/0026-define-nasdaq-wickfill-scenario-2-applicability.md)
records a reviewed correction of the older Replay #2 Fakeout label to
Wickfill for that session. The work uses the audited human-reviewed
records. Original audiovisual files and screenshots were unavailable.

[IG](https://www.ig.com/en/trading-strategies/what-is-a-false-breakout-and-how-can-you-avoid-it--230130)
explains the breach-and-return concept.
[Fidelity](https://www.fidelity.com/bin-public/060_www_fidelity_com/documents/learning-center/Transcript_Chart%20patterns_v2.pdf#page=12)
distinguishes an initial return from a later opposite breakout. These
sources motivate keeping the observations separate. They do not define
the mentor's zone or this candidate's parameters.

## Research contract

- Keep the existing strict pre-observable H4 scalar pivot, closed breakout
  attempt and first strict return within two subsequent contiguous H4
  closes. A same-candle rejection, exact equality at return and a wick-only
  return cannot start a retained context. An upper failure supplies SELL
  and its mirror supplies BUY under the frozen hypothesis.
- Trace the confirmed return forward through contiguous closed H4 bars
  up to the exact 08:00 Bogotá preparation close. Equality or a close back
  outside the original scalar ends retention. Opposing structural
  penetration or another context event also ends it. A gap ends the trace.
  Keep the original breakout ID and return time. The return stays historical
  evidence until a valid preparation decision consumes it.
- Apply the frozen preparation coverage and pivot gates. Keep any frozen
  directional decision and abstain from adding a Fakeout when preparation
  has competing event evidence or more than one retained origin. The
  frozen immediate-rejection, Breakout and Wickfill algorithms are unchanged.
- Use the existing scenario-direction liquidity filter, subsequent
  sweep/M5/M1 chain, optional FVG, all existing bracket policies and both
  entry models. Development availability and clock hypotheses remain
  modeled. Both safety flags are false.

Run `nasdaq-retrospective-development --packet <absolute-json> --sha256 <digest> --output <fresh-absolute-directory> --compare-h4-fakeout-context`
on the pinned July, August and October packets.

## Development results

All 192 date/clock cuts reproduced the frozen scenario rows and all
eight bracket/model simulations. The Breakout and Wickfill assessment
rows retained their frozen values when selected.

| Reason or observed state | UTC | UTC+3 | UTC+2 |
| --- | ---: | ---: | ---: |
| Same-candle rejection without separate return | 73 | 76 | 73 |
| Strict interior lost after return | 13 | 13 | 13 |
| Retention lacks exact preparation coverage | 9 | 0 | 9 |
| Opposing structure penetrated | 6 | 7 | 6 |
| Superseded by structural event | 5 | 5 | 5 |
| Competing event at the return close | 2 | 2 | 2 |
| Retained through preparation before profile gates | 0 | 4 | 0 |

Counts deduplicate by clock, profile, side, event close and reason.
An event can appear under more than one reason at different preparation
cuts. Before retention, the frozen two-bar detector recorded 30 return
tracks and 56 horizons exhausted without return for each clock, counted
by profile, side and breakout origin per status. The three clock
hypotheses can describe the same underlying price events.

UTC and UTC+2 lacked the exact H4 preparation close at every profile/date
cut. UTC+3 had 77 cuts blocked by insufficient confirmed pivots, 42
without retained Fakeout, 39 with unclassified gaps, 23 with a frozen or
competing event and eight with ambiguous structure. The remaining three
cuts produced retained directions.

| UTC+3 stage | Frozen | Fakeout Context |
| --- | ---: | ---: |
| Breakout decisions | 16 | 16 |
| Wickfill decisions | 0 | 0 |
| Fakeout decisions | 0 | 3 |
| BUY / SELL decisions | 6 / 10 | 8 / 11 |
| Eligible H1 references | 32 | 38 |
| Sweeps | 3 | 3 |
| M5 triggers / M1 realignments | 1 / 2 | 1 / 2 |
| Complete setup references | 2 | 2 |
| Unique entries per model and bracket policy | 1 | 1 |

The July 10 BUY appeared on H4 2/2 and 3/3, both using the July 8
17:00Z return. Both had opposite sweeps at the same close and an
outside-window sweep among their path diagnostics. The October 16 SELL
used the 09:00Z return and had no qualifying take. The two return events
had closed strictly before the relevant preparation, which excluded them
under the frozen same-close gate. None of the three profile decisions
advanced to M5.

Financial results below are gross R for immediate / delayed entry, under
UTC+3. All outcomes match the frozen result. They share one scenario
event and the 3/3 SL profile produced zero entries.

| SL / TP | 1/1 | 2/2 |
| --- | --- | --- |
| Frozen or active SL / M5 swing | TP +0.333 / +0.604 | TP +0.262 / +0.456 |
| Frozen or active SL / session extreme | SL −1 / −1 | SL −1 / −1 |
| Active SL / structural sources | SL −1 / −1 | SL −1 / −1 |
| Active SL / untouched structural target | SL −1 / −1 | SL −1 / −1 |

Reports at `C:/MoneyWay/session/nasdaq-h4-fakeout-context-v1/<month>/nasdaq-retrospective-development.json`:

| Month | SHA-256 |
| --- | --- |
| 2026-07 | `a99d397e655df78074ef6b350cafa810498352bfa8017817620342e43a317ac3` |
| 2026-08 | `0ba9ce1c6a4a4b0d0b80cf5a254f2263daaedd7d1641c45e8d2b` |
| 2026-10 | `ba3b1619943ba9ed0536d029133c5e2636abebc9970ec80344baf4ec1d7c7efb` |
