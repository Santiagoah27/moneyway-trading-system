# Nasdaq Consolidated Research V1

`EXP-NQ-CONSOLIDATED-RESEARCH-V1` / `1.0.0` composes the frozen
Development research components at `1477f37aef98ee69706305007cf1b33e9debb611`.
The executable manifest in each report exposes the component IDs, exact
Development packet pins, clock hypotheses, profiles, timing policies and
all 16 named configurations.

- H1 control, persistent H4 direction and H4 scenarios remain separate.
  Breakout and Wickfill keep their existing precedence within the
  experimental scenario comparison. Retained Fakeout can add an assessment
  only where that comparison permits it. The composite always abstains
  from a unified decision because cross-arm arbitration is unresolved.
- Each arm crosses optional and required continuation FVG with both
  existing M1 entry timing models and four bracket families. These are
  frozen SL/TP, active SL with frozen targets, active SL with structural
  target sources, and active SL with untouched structural targets.
  Strict 1/1, 2/2 and 3/3 profiles remain distinct. SC or IFVG supplies
  the trigger. M1 evidence remains trigger-anchored.
- The required FVG filter reuses the published branch predicate and
  runs after reservation of the first geometry-eligible setup for each
  arm and lane. A failed FVG gate does not release the slot. A simultaneous
  first setup tie remains unresolved. This reservation behavior is a
  simulation assumption.
- Strategy timezone is Bogotá, preparation is 08:00 and the executed
  research entry window is [08:30, 11:30). The published [08:30, 11:00)
  timing is carried as documentary window evidence. The session
  candidate uses Asia [D−1 17:00, D 02:00), London [D 02:00, D 08:00);
  published versions retain their existing settings. Exact original H1
  coverage is required for an eligible audited session endpoint.
  [ADR 0028](../decisions/0028-define-candidate-nasdaq-session-windows.md).
- UTC, UTC+3 and UTC+2 are independent timestamp hypotheses. Nominal
  close supplies modeled availability under
  [ADR 0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md)
  and [ADR 0030](../decisions/0030-authorize-retrospective-development-datasets.md).
  Raw time, source and metadata pins are retained. Gross simulated R
  represents neither executable prices nor authenticated availability.

The owner-confirmed concept uses SC or IFVG and optional continuation
FVG. The mandatory arm is an experimental comparator. Exact autonomous H4
arbitration, active stop relevance, structural target ranking and execution
assumptions remain experimental or unresolved. See the
[audited Nasdaq specification](../strategies/nasdaq/strategy-specification.md).

Run the pinned July, August and October packets with
`nasdaq-retrospective-development --packet <absolute-json> --sha256 <digest> --output <fresh-dir> --consolidated-research`.
The command rejects any other digest before reading the input and then
applies the existing source and dataset checks. Each report includes
decision paths, FVG evidence, individual outcomes and per-arm/per-profile
financial metrics. Two matching trades in different lanes are still
overlapping simulated outcomes.

See the [independent validation protocol](nasdaq-consolidated-validation-protocol-v1.md)
for the approval boundary.

## Development reconciliation

All three packets reproduced byte for byte. All 192 date/clock cuts
matched the published persistent/control and final scenario simulations
where the configurations overlap. For the frozen bracket, H1 complete
references with optional/required continuation FVG were 27/5 with UTC,
71/15 with UTC+3 and 59/9 with UTC+2, matching the published FVG
comparison. Every required-FVG entry in the extended matrix also appears
as an identical entry in its matching optional lane. The older FVG
experiment used the 40-hour H4 baseline, which produced different H4
coverage from the persistent and retained-context arms here.

| Clock | Arm | H4 directions | References | Sweeps | M5 triggers | M1 realignments | SL / TP geometry | Both | Both with required FVG evidence |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| UTC | H1 control | — | 128 | 66 | 33 | 50 | 27 / 50 | 27 | 5 |
| UTC+2 | H1 control | — | 128 | 125 | 66 | 97 | 61 / 95 | 59 | 9 |
| UTC+3 | H1 control | — | 256 | 210 | 77 | 119 | 73 / 117 | 71 | 15 |
| UTC+3 | Persistent H4 direction | 27 | 54 | 45 | 17 | 25 | 17 / 21 | 13 | 2 |
| UTC+3 | H4 scenario | 19 | 38 | 3 | 1 | 2 | 2 / 2 | 2 | 0 |

Counts are per arm and profile/date where applicable. UTC and UTC+2
produced no H4 directions or downstream H4 progression. The scenario
arm at UTC+3 retains 16 Breakout, zero Wickfill and three Fakeout
decisions. Under that clock, 77 scenario/profile cuts had insufficient
confirmed pivots, 42 lacked a qualifying scenario, 39 had unclassified
H4 gaps, eight had ambiguous structure and seven showed immediate
rejection without subsequent return. Persistent-direction abstentions
were 77 unconfirmed structure, 39 ambiguous preparation, 39 unavailable
preparation source and ten protective pivot breaches.

| UTC+3 arm and bracket | Optional immediate / delayed | Required immediate / delayed |
| --- | --- | --- |
| H1 control, frozen bracket | 43 / 38 | 7 / 6 |
| H1 control, active SL | 34 / 32 | 6 / 5 |
| H1 control, structural sources | 34 / 31 | 6 / 5 |
| H1 control, untouched targets | 32 / 31 | 6 / 5 |
| Persistent H4 direction, frozen bracket | 7 / 4 | 1 / 0 |
| Persistent H4 direction, active SL or structural sources | 5 / 3 | 1 / 0 |
| Persistent H4 direction, untouched targets | 4 / 3 | 1 / 0 |
| H4 scenario, any of the four bracket families | 1 / 1 | 0 / 0 |

The entry table deduplicates by market realignment identity across the
profiles within a cell. It must not be summed across cells. Raw reports
and their `profileMetrics` sections separate clocks, variants, arm and
SL/TP profiles. They include gross R, expectancy, win rate, profit
factor, drawdown, and rejected, resolved, incomplete and ambiguous
outcomes. Where a denominator is missing, the corresponding metric is
unavailable.

Reports are at
`C:/MoneyWay/session/nasdaq-consolidated-research-v1/<month>/nasdaq-retrospective-development.json`.
The embedded manifest digest is
`ca3f6236fa3956564cf16a59a547b6358a017de91f70392e43d3f93d0c9d1ccd`
(UTF-8 JSON, keys sorted, compact separators, no trailing newline).

| Month | Report SHA-256 |
| --- | --- |
| 2026-07 | `432c71533e8ebf5b36fd2c2cc6ef42579330f5f8c904a5e4c67deae62dd057d5` |
| 2026-08 | `0ab81975e44c4c93bdb679245ea39cfa6f5d754171427c0b5c6af1dbe1202a89` |
| 2026-10 | `d5b86a436f39ae664bd15b5afd6530329661d36b9a8c8035758a4c14ac12665b` |
