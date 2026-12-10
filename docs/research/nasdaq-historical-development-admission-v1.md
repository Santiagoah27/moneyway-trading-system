# Nasdaq historical Development admission V1

`EXP-NQ-HISTORICAL-DEVELOPMENT-ADMISSION-V1` is a research execution
envelope under [ADR 0027](../decisions/0027-permit-isolated-experimental-strategy-hypotheses.md)
and [ADR 0030](../decisions/0030-authorize-retrospective-development-datasets.md).
It requires a named, hash-pinned Development scope from the reviewed
registry, explicit clock hypotheses and the registered ADR 0030 provenance.
The Worker validates the packet bytes, original and metadata pins, scope
dates, provider, instrument, raw bounds and protected-date exclusions before
projection. Native coordinates remain recoverable by adding back only the
explicit modeled offset. Availability is nominal bar close.

The opt-in report supplies the same exact H1/M5/M1 prefix to Lifecycle V2
and V3, with the same Bracket Eligibility V1, ActiveStop M5 1/1 and delayed
OHLC reservation and exit rules. The lifecycle and entry cut remains 11:30
America/Bogota. An already modeled entry that is still open at that cut may
be followed with the existing OHLC exit evaluator through the contiguous
M1 prefix, bounded by the first gap, the same operating date and the
authorized raw interval. The original 11:30 outcome remains in the report.
October keeps its existing input path and outputs. This envelope provides
neither authenticated temporal availability nor prospective eligibility.

## Prespecified July comparison

Use `development-2026-07`, the 21 dates registered for July 3–31,
and compare UTC, UTC+2 and UTC+3 separately under ADR 0030. These are
modeled projections of the raw MT5 coordinates. July is previously
exposed Development. Net R remains unavailable without costs.

## Reproduction and observed July results

```text
nasdaq-retrospective-development --packet <absolute-json> --sha256 1dbe9031fbb500957ed6b6e213be5f66f0f2159096ebdad81d855490a5ce9811 --output <directory-outside-packet> --compare-conditional-h1-lifecycles --dataset development-2026-07 --hypotheses 0,2,3 --temporal-provenance ADR0030
```

UTC and UTC+2 each abstained on all 21 sessions in both arms because
required H1 inventory was incomplete. Under the UTC+3 sensitivity
hypothesis, Lifecycle V2 produced one realignment, eligible bracket,
reservation and modeled entry. V3 produced five realignments and two
eligible brackets, reservations and modeled entries. The shared July 3
entry remains incomplete at 11:59 America/Bogota, the first missing M1
opening after the entry window. Six revisions on July 29 led to the
only additional entry. Its SL was confirmed by the minute ending at
10:21 for −1 R. Neither arm had a TP or an ambiguous exit.

| First blocker under UTC+3 | V2 | V3 |
| --- | ---: | ---: |
| Required anchor replacement unresolved | 11 | 0 |
| Target reached before selection | 4 | 4 |
| Take and trigger order unresolved | 4 | 4 |
| Opposing first takes | 1 | 1 |
| First trigger ambiguous | 0 | 3 |
| Frozen stop breached with no eligible replacement | 0 | 3 |
| Material events at the same cut | 0 | 2 |
| Trigger context invalidated | 0 | 2 |
| Open at the evidence boundary | 1 | 1 |

V3 accepted 39 revisions across the 11 V2 anchor cases. Four of those
sessions realigned and one produced an eligible bracket. V2 had no
resolved R sample. V3 had one resolved trade, gross cumulative R and
expectancy of −1 R, and Profit Factor of 0. These are Development
sensitivity results under a modeled clock. The report preserves the
original and follow-up outcomes separately.

Reproduced July report SHA-256
`2fa2e64d9635d8e0c796fe32063ceefe5d4dbe9568bf8207821ae703f310a004`.
