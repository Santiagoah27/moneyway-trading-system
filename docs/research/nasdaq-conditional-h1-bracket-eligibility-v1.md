# Conditional Nasdaq H1 bracket eligibility V1

`EXP-NQ-CONDITIONAL-H1-BRACKET-ELIGIBILITY-V1` version `1.0.0` is an isolated
research candidate under [ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md).
It consumes [Lifecycle V2](nasdaq-conditional-h1-lifecycle-v2.md) at
`EligibleForProtectionAndReservationEvaluation` and requires the cutoff to
equal the confirmed M1 realignment close. The lifecycle supplies the direction
and active target. The October Development scope and clock assumptions come
from Lifecycle V2.

- Evaluate the existing M5 structural pivot profile 1/1 and ActiveStop selection
  at the realignment close. Preserve the observation, selected pivot identity
  and any observed close that invalidated the baseline pivot when no active
  replacement qualifies.
- Evaluate `NearestAuditedSessionExtreme` independently using exact H1 sessions
  at the same cutoff. Keep the target diagnostics when protection fails and
  keep the protection diagnostics when the target fails.
- Require the same exact target price and complete set of source-reference
  identities, including ties. Compare the TP endpoints in the lifecycle
  identity namespace using session, side, date, provider, instrument, source
  provenance and exact H1 extreme candles. Preserve the two original identity
  namespaces in the report. Missing or mismatched evidence rejects eligibility.
- Closed candles alone contribute at the cutoff. The signal close remains a
  structural observation. A positive result establishes structural bracket
  eligibility. It confers no admission, reservation or entry authorization.

## Sealed October Development replay

With the existing UTC+3 hypothesis, October 21, 2026 retains the 08:45
Asia Low take, 08:50 SC and 08:57 reclaim in America/Bogota. At
`2026-10-21T13:57:00Z`, ActiveStop selected 29654.5, the M5 low from
10:55Z confirmed at 11:05Z. Its source ID is
`oanda-global-markets-mt5-demo/US100/EXP-NQ-M5-SL-STRICT-1-1-V1/Low/2026-10-21T10:55:00.0000000+00:00`.
The TP selected London High 29762.0, from the H1 candle opened at 07:00Z.
The TP endpoint ID is
`oanda-global-markets-mt5-demo/US100/nasdaq-0.3.0-session-candidate/2026-10-21/London/High`.
It agrees exactly with the active target ID
`EXP-NQ-LIQ-CONTEXT-V1/1913cabaf0a2b926af139d455964c4b12ed0e2e82e7a42a95e56afbab4b85693`
when using the verified October Development provenance label
`Verified original October Development`.

The bracket was structurally eligible at 08:57. At 08:56 Lifecycle V2
was still waiting for M1 realignment, so neither bracket leg was assessed.
At 08:57 the result was identical with and without later candles from
the same evidence slice.
