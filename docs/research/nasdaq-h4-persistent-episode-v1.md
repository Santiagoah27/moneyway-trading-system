# Nasdaq H4 Persistent Episode V1

`EXP-NQ-H4-PERSISTENT-EPISODE-V1` / `1.0.0` compares the frozen
40-hour window with the latest continuous H4 episode available to the
existing retrospective replay at preparation.

## Evidence and hypothesis

The audited mentor evidence describes visual initialization, a maintained
structural pair and a strict body break through a valid structural
reference. It leaves the deterministic initialization anchor undefined and
specifies no fixed initialization lookback.
[Nasdaq strategy specification](../strategies/nasdaq/strategy-specification.md).

For this experiment, initialize at the first closed H4 candle in the
latest continuous authorized episode. Rebuild from that prefix at each
preparation cut. A gap ends the episode, and the frozen minimum coverage
check still applies to the replacement episode. No pivot neighborhood
spans a gap. The strict 1/1, 2/2 and 3/3 detectors still confirm at the
close of the last required right-side candle. An early confirmed pivot
can remain in the episode's evidence. The existing selection of the last
two highs and lows determines the trend, and a strict close through the
protective pivot can suppress direction under the existing evaluator.
The initialization anchor and the evaluator's selection and invalidation
semantics are experimental.
[TradingView Zig Zag documentation](https://in.tradingview.com/support/solutions/43000591664-zigzag-indicator/)
describes delayed left/right pivot confirmation and provisional points.

The experiment retains exact preparation close, scenario precedence,
optional FVG and the frozen downstream and simulation models.
The reading of timestamps and availability follows
[ADR 0029](../decisions/0029-permit-modeled-nasdaq-retrospective-development.md)
and [ADR 0030](../decisions/0030-authorize-retrospective-development-datasets.md).

## Reproduction

Run the existing Worker command for each frozen July, August and October
packet with a fresh output directory and its lowercase SHA-256 pin.

```text
nasdaq-retrospective-development --packet <absolute-json> --sha256 <digest> --output <fresh-absolute-directory> --compare-h4-persistent-state
```

The report stores both episode starts, per-profile confirmed pivots with
their original confirmation times, direction and scenario progressions,
and both simulation models by date and clock hypothesis.

The run wrote `nasdaq-retrospective-development.json` under each month
in `C:\MoneyWay\session\nasdaq-h4-persistent-episode-v1`.

| Month | Report SHA-256 |
| --- | --- |
| 2026-07 | `05a0d36415d86c80665d93b703b2f27e831697f3590dc48a14e77614d72fe54d` |
| 2026-08 | `1e4ba400eb152ac95452830a3b7d8f1256a6ad4c84757f8577b4fbe65a039792` |
| 2026-10 | `d699de08e878e7d64ca8e35ac7dd337b003592813c048ee835157d6e0d3289fd` |

## Results

The frozen progression and scenario selections matched the published
Wickfill comparison at all 192 date/clock cuts. Its published scenario
simulation rows also matched. The H1-control simulations were identical
between the two new report arms at every cut.

Under UTC+3, pivot observations across profile/date cuts increased from
294 to 688. The counts for 1/1, 2/2 and 3/3 respectively were 173 → 370,
72 → 180 and 49 → 138. Distinct pivot IDs by profile were 142 → 149,
72 → 76 and 49 → 59. Under each alternate clock, pivot evidence increased
from 0 to 595 profile/date observations, while the exact preparation close
gate excluded every H4 direction and downstream result.

| UTC+3 stage | Direction arm, frozen → episode | Scenario arm, frozen → episode |
| --- | ---: | ---: |
| H4 direction | 6 → 27 | 6 → 16 |
| Breakout | — | 6 → 16 |
| Fakeout or Wickfill selected | — | 0 → 0 |
| Eligible H1 references | 12 → 54 | 12 → 32 |
| Sweeps | 9 → 45 | 0 → 3 |
| M5 triggers | 5 → 17 | 0 → 1 |
| M1 realignments | 5 → 25 | 0 → 2 |
| Complete reference setups | 3 → 13 | 0 → 2 |
| Unique delayed-open entries within each H4 profile | 0 → 5 | 0 → 1 |
| Unique boundary-open entries within each H4 profile | 2 → 10 | 0 → 1 |

Entry counts deduplicate the six SL/TP lanes within each H4 profile.
Each cell below counts lane outcomes. The same entry can appear in
multiple lanes. Transaction costs are unavailable.

| UTC+3 arm and model | TP | SL | Incomplete | Unresolved | Rejected |
| --- | ---: | ---: | ---: | ---: | ---: |
| Frozen direction, delayed open | 0 | 0 | 0 | 0 | 18 |
| Frozen direction, boundary open | 2 | 2 | 0 | 4 | 10 |
| Frozen scenarios, either model | 0 | 0 | 0 | 0 | 0 |
| Episode direction, delayed open | 10 | 0 | 3 | 0 | 65 |
| Episode direction, boundary open | 19 | 2 | 3 | 8 | 46 |
| Episode scenarios, delayed open | 2 | 2 | 0 | 0 | 8 |
| Episode scenarios, boundary open | 2 | 2 | 0 | 0 | 8 |

The 39 UTC+3 gap-related profile cuts (13 dates) remain blocked.
Insufficient scenario pivot evidence declined from 136 to 77 profile
cuts. There were 45 cuts with structure but no qualifying scenario and
seven with immediate rejection but no subsequent return.
The experiment preserves development-only modeled availability,
`CanonicalAdmissionPermitted=false` and `OperationalSignal=false`.
