# Nasdaq Active Structural Stop V1

`EXP-NQ-M5-ACTIVE-STRUCTURAL-STOP-V1` / `1.0.0` applies a
protective-level survival hypothesis at each observed M1 realignment.
The mentor evidence identifies the wick of the latest relevant M5 HL/LH
as the protective anchor. Deterministic relevance and pre-entry
invalidation remain open in the
[audited specification](../strategies/nasdaq/strategy-specification.md#15-stop-loss).
Broken support and resistance can change roles in technical analysis.
The strict-close test below is a MoneyWay research assumption.
[Fidelity](https://www.fidelity.com/learning-center/trading-investing/technical-analysis/support-and-resistance)
· [CME Group](https://www.cmegroup.com/education/courses/technical-analysis/support-and-resistance).

For BUY, a strictly lower M5 close excludes a confirmed HL. For SELL,
a strictly higher M5 close excludes a confirmed LH. The comparison uses
the pivot's wick price. Only candles opening at or after pivot
confirmation and closing by the setup decision can exclude it.
Equality and wick-only penetration leave the level eligible. A return
after a breach leaves that pivot excluded. The existing latest-by-confirmation
ordering, ambiguity handling and protective-side check apply to the survivors.
An unavailable stop leaves the bracket ineligible. The source is the existing
closed M5 episode used by the geometric detector.

The comparison freezes the H4 persistent episode, upstream path eligibility
and TP references. It substitutes the stop before the existing bracket
eligibility and session reservation rules. The delayed model retains its
waiting-minute checks. No selection is repeated at the simulated fill.
Both branches use modeled Development availability and gross OHLC outcomes.

Run the existing Worker command for the pinned July, August and October
packets using new output directories.

```text
nasdaq-retrospective-development --packet <absolute-json> --sha256 <digest> --output <fresh-absolute-directory> --compare-active-structural-stop
```

The comparison stores original and revised stop IDs, unchanged target IDs,
and the resulting reason, entry, exit and gross R for each dated arm, model
and SL/TP profile under each clock hypothesis.

## Development results

The run reproduced the frozen simulation and preserved target IDs and prices at all 192 cuts. Reports are located under `C:/MoneyWay/session/nasdaq-active-structural-stop-v1`, with one `nasdaq-retrospective-development.json` in each month directory.

Under UTC+3, unique directional events with entries changed from 7 to 5
at the boundary open and from 4 to 3 at the delayed open. Each scenario
model retained its single event. Under UTC and UTC+2 only the H1 control
had simulated entries. An independent check against the pinned M5 bars
verified post-confirmation close coverage and the absence of adverse
closes through the decision for all 410 reported active stop associations
in the boundary model.

- 2026-07: `9e98b1d7fe4adb281fb298811c964d19fcc3b8167da7a58723a72f85d5b7a3e4`
- 2026-08: `6e6d4297cda6ad0c96f04c82772c586724fbe2e81c039aff7d48bca639dc7238`
- 2026-10: `8dc9f7b54c89fcb916014bbe55e53f2fefd82dbf77c84a704779300ee6d8650d`

Odd profiles use the closest M5 swing and even profiles use the closest audited session extreme. Profiles 1-2, 3-4 and 5-6 use stop neighborhoods 1/1, 2/2 and 3/3 respectively. Each result cell lists unique entries; rejected/TP/SL/incomplete/unresolved rows; gross R/expectancy R/win %/profit factor/maximum drawdown R. R metrics use resolved outcomes. A dash means unavailable, including profit factor with zero gross losses. Identical outcome pairs across H4 profiles are counted once per clock, model and SL/TP profile. Distinct outcome pairs for one event remain separate diagnostic rows. Clock hypotheses with no bracket rows are omitted.

| Clock | Arm | Model | Profile | Replaced / lost / gained stop | Frozen | Active |
| --- | --- | --- | ---: | ---: | --- | --- |
| UTC+0 | H1 control | Boundary | 1 | 0/13/0 | 15; 12/7/7/1/0; -2.338/-0.167/50/0.666/3.01 | 7; 20/5/1/1/0; 1.051/0.175/83.333/2.051/1 |
| UTC+0 | H1 control | Boundary | 2 | 0/13/0 | 15; 12/1/10/4/0; -8.405/-0.764/9.091/0.16/8.405 | 7; 20/1/4/2/0; -2.405/-0.481/20/0.399/2.405 |
| UTC+0 | H1 control | Boundary | 3 | 0/12/0 | 11; 16/4/7/0/0; -6.201/-0.564/36.364/0.114/6.504 | 4; 23/2/2/0/0; -1.504/-0.376/50/0.248/2 |
| UTC+0 | H1 control | Boundary | 4 | 0/12/0 | 11; 16/1/8/2/0; -6.405/-0.712/11.111/0.199/6.405 | 4; 23/1/3/0/0; -1.405/-0.351/25/0.532/2 |
| UTC+0 | H1 control | Boundary | 5 | 0/14/0 | 11; 16/2/9/0/0; -8.184/-0.744/18.182/0.091/8.184 | 2; 25/1/1/0/0; -0.453/-0.226/50/0.547/1 |
| UTC+0 | H1 control | Boundary | 6 | 0/14/0 | 11; 16/0/10/1/0; -10/-1/0/0/10 | 2; 25/0/2/0/0; -2/-1/0/0/2 |
| UTC+0 | H1 control | Delayed | 1 | 0/13/0 | 13; 14/6/6/1/0; 1.054/0.088/50/1.176/2.334 | 6; 21/4/1/1/0; 1.125/0.225/80/2.125/1 |
| UTC+0 | H1 control | Delayed | 2 | 0/13/0 | 14; 13/1/9/4/0; -7.277/-0.728/10/0.191/7.277 | 7; 20/1/4/2/0; -2.277/-0.455/20/0.431/2.277 |
| UTC+0 | H1 control | Delayed | 3 | 0/12/0 | 9; 18/3/6/0/0; -4.86/-0.54/33.333/0.19/5.56 | 4; 23/2/2/0/0; -1.56/-0.39/50/0.22/2 |
| UTC+0 | H1 control | Delayed | 4 | 0/12/0 | 10; 17/1/7/2/0; -5.277/-0.66/12.5/0.246/5.277 | 4; 23/1/3/0/0; -1.277/-0.319/25/0.574/2 |
| UTC+0 | H1 control | Delayed | 5 | 0/14/0 | 8; 19/2/6/0/0; -4.714/-0.589/25/0.214/4.714 | 2; 25/1/1/0/0; -0.578/-0.289/50/0.422/1 |
| UTC+0 | H1 control | Delayed | 6 | 0/14/0 | 8; 19/0/7/1/0; -7/-1/0/0/7 | 2; 25/0/2/0/0; -2/-1/0/0/2 |
| UTC+2 | H1 control | Boundary | 1 | 6/18/0 | 27; 32/22/2/3/0; 4.522/0.188/91.667/3.261/1 | 18; 41/14/1/3/0; 2.827/0.188/93.333/3.827/1 |
| UTC+2 | H1 control | Boundary | 2 | 6/18/0 | 29; 30/7/16/6/0; -0.605/-0.026/30.435/0.962/7.908 | 20; 39/6/8/6/0; 0.965/0.069/42.857/1.121/5.837 |
| UTC+2 | H1 control | Boundary | 3 | 4/24/0 | 25; 34/20/4/1/0; 4.304/0.179/83.333/2.076/1 | 11; 48/8/2/1/0; 0.481/0.048/80/1.241/1 |
| UTC+2 | H1 control | Boundary | 4 | 4/24/0 | 25; 34/5/15/5/0; -0.539/-0.027/25/0.964/5.921 | 11; 48/1/6/4/0; -5.921/-0.846/14.286/0.013/5.921 |
| UTC+2 | H1 control | Boundary | 5 | 4/20/0 | 19; 40/12/5/2/0; -1.272/-0.075/70.588/0.746/3.308 | 8; 51/4/2/2/0; -1.369/-0.228/66.667/0.316/1.889 |
| UTC+2 | H1 control | Boundary | 6 | 4/20/0 | 20; 39/5/12/3/0; -0.21/-0.012/29.412/0.982/6.382 | 8; 51/1/4/3/0; -3.921/-0.784/20/0.02/3.921 |
| UTC+2 | H1 control | Delayed | 1 | 6/18/0 | 14; 45/10/1/3/0; 3.665/0.333/90.909/4.665/1 | 12; 47/9/0/3/0; 4.318/0.48/100/NA/0 |
| UTC+2 | H1 control | Delayed | 2 | 6/18/0 | 28; 31/7/15/6/0; -5.324/-0.242/31.818/0.645/9.062 | 19; 40/6/7/6/0; -0.571/-0.044/46.154/0.918/5.472 |
| UTC+2 | H1 control | Delayed | 3 | 4/24/0 | 14; 45/9/4/1/0; 1.001/0.077/69.231/1.25/1.231 | 9; 50/6/2/1/0; 1.597/0.2/75/1.798/1 |
| UTC+2 | H1 control | Delayed | 4 | 4/24/0 | 25; 34/5/15/5/0; -7.119/-0.356/25/0.525/7.119 | 11; 48/1/6/4/0; -5.893/-0.842/14.286/0.018/5.893 |
| UTC+2 | H1 control | Delayed | 5 | 4/20/0 | 12; 47/5/5/2/0; -1.419/-0.142/50/0.716/3.28 | 6; 53/2/2/2/0; -1.02/-0.255/50/0.49/1.907 |
| UTC+2 | H1 control | Delayed | 6 | 4/20/0 | 20; 39/5/12/3/0; -4.408/-0.259/29.412/0.633/7.369 | 8; 51/1/4/3/0; -3.893/-0.779/20/0.027/3.893 |
| UTC+3 | H1 control | Boundary | 1 | 10/19/0 | 33; 38/21/8/3/1; -1.397/-0.048/72.414/0.825/3.775 | 23; 48/17/3/3/0; 0.997/0.05/85/1.332/2 |
| UTC+3 | H1 control | Boundary | 2 | 10/19/0 | 33; 38/8/16/8/1; -4.86/-0.202/33.333/0.696/6.644 | 23; 48/9/7/7/0; 1.939/0.121/56.25/1.277/2 |
| UTC+3 | H1 control | Boundary | 3 | 4/22/0 | 25; 46/18/4/2/1; 2.273/0.103/81.818/1.568/2 | 13; 58/9/2/2/0; 1.975/0.18/81.818/1.988/1 |
| UTC+3 | H1 control | Boundary | 4 | 4/22/0 | 25; 46/6/12/6/1; -2.697/-0.15/33.333/0.775/4.213 | 13; 58/5/4/4/0; -0.368/-0.041/55.556/0.908/1.532 |
| UTC+3 | H1 control | Boundary | 5 | 2/25/0 | 21; 50/13/6/2/0; -1.59/-0.084/68.421/0.735/2.921 | 12; 59/7/3/2/0; -2.172/-0.217/70/0.276/2.52 |
| UTC+3 | H1 control | Boundary | 6 | 2/25/0 | 21; 50/5/12/4/0; -6.698/-0.394/29.412/0.442/6.698 | 12; 59/4/3/5/0; -1.902/-0.272/57.143/0.366/1.905 |
| UTC+3 | H1 control | Delayed | 1 | 10/19/0 | 17; 54/8/6/3/0; -2.418/-0.173/57.143/0.597/2.775 | 16; 55/10/3/3/0; 2.765/0.213/76.923/1.922/2 |
| UTC+3 | H1 control | Delayed | 2 | 10/19/0 | 30; 41/8/14/8/0; -5.675/-0.258/36.364/0.595/5.675 | 22; 49/8/7/7/0; 2.152/0.143/53.333/1.307/2.399 |
| UTC+3 | H1 control | Delayed | 3 | 4/22/0 | 15; 56/10/3/2/0; 2.268/0.174/76.923/1.756/2 | 10; 61/6/2/2/0; 1.485/0.186/75/1.743/1 |
| UTC+3 | H1 control | Delayed | 4 | 4/22/0 | 23; 48/6/11/6/0; -2.464/-0.145/35.294/0.776/3.568 | 11; 60/3/4/4/0; -0.854/-0.122/42.857/0.787/1.627 |
| UTC+3 | H1 control | Delayed | 5 | 2/25/0 | 13; 58/7/4/2/0; -0.492/-0.045/63.636/0.877/2 | 9; 62/4/3/2/0; -1.723/-0.246/57.143/0.426/2.67 |
| UTC+3 | H1 control | Delayed | 6 | 2/25/0 | 17; 54/3/10/4/0; -6.563/-0.505/23.077/0.344/6.894 | 10; 61/2/3/5/0; -2.307/-0.461/40/0.231/2.307 |
| UTC+3 | H4 direction | Boundary | 1 | 4/0/0 | 3; 6/2/0/0/1; 1.012/0.506/100/NA/0 | 3; 6/3/0/0/0; 1.102/0.367/100/NA/0 |
| UTC+3 | H4 direction | Boundary | 2 | 4/0/0 | 3; 6/1/0/1/1; 1.723/1.723/100/NA/0 | 3; 6/2/0/1/0; 2.031/1.015/100/NA/0 |
| UTC+3 | H4 direction | Boundary | 3 | 2/2/0 | 3; 6/2/0/0/1; 0.973/0.486/100/NA/0 | 2; 7/2/0/0/0; 0.988/0.494/100/NA/0 |
| UTC+3 | H4 direction | Boundary | 4 | 2/2/0 | 3; 6/1/0/1/1; 1.723/1.723/100/NA/0 | 2; 7/2/0/0/0; 2.031/1.015/100/NA/0 |
| UTC+3 | H4 direction | Boundary | 5 | 0/3/0 | 4; 5/3/1/0/0; -0.104/-0.026/75/0.896/1 | 2; 7/2/0/0/0; 0.241/0.121/100/NA/0 |
| UTC+3 | H4 direction | Boundary | 6 | 0/3/0 | 4; 5/2/1/1/0; -0.081/-0.027/66.667/0.919/1 | 2; 7/1/0/1/0; 0.228/0.228/100/NA/0 |
| UTC+3 | H4 direction | Delayed | 1 | 4/0/0 | 2; 7/2/0/0/0; 0.936/0.468/100/NA/0 | 2; 7/2/0/0/0; 0.936/0.468/100/NA/0 |
| UTC+3 | H4 direction | Delayed | 2 | 4/0/0 | 2; 7/1/0/1/0; 1.29/1.29/100/NA/0 | 2; 7/1/0/1/0; 1.29/1.29/100/NA/0 |
| UTC+3 | H4 direction | Delayed | 3 | 2/2/0 | 1; 8/1/0/0/0; 0.579/0.579/100/NA/0 | 1; 8/1/0/0/0; 0.579/0.579/100/NA/0 |
| UTC+3 | H4 direction | Delayed | 4 | 2/2/0 | 2; 7/1/0/1/0; 1.29/1.29/100/NA/0 | 1; 8/1/0/0/0; 1.29/1.29/100/NA/0 |
| UTC+3 | H4 direction | Delayed | 5 | 0/3/0 | 1; 8/1/0/0/0; 0.061/0.061/100/NA/0 | 1; 8/1/0/0/0; 0.061/0.061/100/NA/0 |
| UTC+3 | H4 direction | Delayed | 6 | 0/3/0 | 1; 8/0/0/1/0; NA/NA/NA/NA/NA | 1; 8/0/0/1/0; NA/NA/NA/NA/NA |
| UTC+3 | H4 scenario | Boundary | 1 | 0/0/0 | 1; 1/1/0/0/0; 0.333/0.333/100/NA/0 | 1; 1/1/0/0/0; 0.333/0.333/100/NA/0 |
| UTC+3 | H4 scenario | Boundary | 2 | 0/0/0 | 1; 1/0/1/0/0; -1/-1/0/0/1 | 1; 1/0/1/0/0; -1/-1/0/0/1 |
| UTC+3 | H4 scenario | Boundary | 3 | 0/0/0 | 1; 1/1/0/0/0; 0.262/0.262/100/NA/0 | 1; 1/1/0/0/0; 0.262/0.262/100/NA/0 |
| UTC+3 | H4 scenario | Boundary | 4 | 0/0/0 | 1; 1/0/1/0/0; -1/-1/0/0/1 | 1; 1/0/1/0/0; -1/-1/0/0/1 |
| UTC+3 | H4 scenario | Boundary | 5 | 0/0/0 | 0; 2/0/0/0/0; NA/NA/NA/NA/NA | 0; 2/0/0/0/0; NA/NA/NA/NA/NA |
| UTC+3 | H4 scenario | Boundary | 6 | 0/0/0 | 0; 2/0/0/0/0; NA/NA/NA/NA/NA | 0; 2/0/0/0/0; NA/NA/NA/NA/NA |
| UTC+3 | H4 scenario | Delayed | 1 | 0/0/0 | 1; 1/1/0/0/0; 0.604/0.604/100/NA/0 | 1; 1/1/0/0/0; 0.604/0.604/100/NA/0 |
| UTC+3 | H4 scenario | Delayed | 2 | 0/0/0 | 1; 1/0/1/0/0; -1/-1/0/0/1 | 1; 1/0/1/0/0; -1/-1/0/0/1 |
| UTC+3 | H4 scenario | Delayed | 3 | 0/0/0 | 1; 1/1/0/0/0; 0.456/0.456/100/NA/0 | 1; 1/1/0/0/0; 0.456/0.456/100/NA/0 |
| UTC+3 | H4 scenario | Delayed | 4 | 0/0/0 | 1; 1/0/1/0/0; -1/-1/0/0/1 | 1; 1/0/1/0/0; -1/-1/0/0/1 |
| UTC+3 | H4 scenario | Delayed | 5 | 0/0/0 | 0; 2/0/0/0/0; NA/NA/NA/NA/NA | 0; 2/0/0/0/0; NA/NA/NA/NA/NA |
| UTC+3 | H4 scenario | Delayed | 6 | 0/0/0 | 0; 2/0/0/0/0; NA/NA/NA/NA/NA | 0; 2/0/0/0/0; NA/NA/NA/NA/NA |
