# Nasdaq Active Structural Take Profit V2

`EXP-NQ-ACTIVE-STRUCTURAL-TP-V2` compares the two frozen TP policies
with two variants on the same Development setups and active M5 stop.

The [audited TP specification](../strategies/nasdaq/strategy-specification.md#17-take-profit)
prioritizes relevant Asia/London extremes and permits a structural fallback.
Selection of a relevant structural target and the exact mitigation test
remain unresolved. [CME Group](https://www.cmegroup.com/education/courses/technical-analysis/support-and-resistance)
and [Fidelity](https://www.fidelity.com/learning-center/trading-investing/technical-analysis/support-and-resistance)
motivate testing how prior price interactions affect a level.

## Frozen research assumptions

- Reuse exact audited session endpoints, the existing confirmed-pivot detector
  and its 1/1, 2/2 and 3/3 neighborhoods on H1/H4. Pair neighborhood sizes with
  the existing stop profiles so the experiment introduces no new sizes.
- Use the latest continuous H1 block at decision and the persistent H4
  preparation episode. For a prospective target high, require a confirmed
  extreme followed by a strict close below the preceding confirmed opposite
  body's lower edge. Mirror this for a target low. The pivot and that
  break must both be observable. Use the target candle's directional body
  edge and retain its pivot confirmation, origin, reference and break time.
  This is a bounded substitute for identifying a validated turn.
- Select a favorable price, ordered by source tier (session, H1, H4), then
  first price encountered in the expected direction. Collapse equal prices
  and retain their eligible IDs in ordinal order. No M5 fallback.
- Observe contact after the origin candle or completed session using closed M5
  and the closed M1 tail at decision. Exact touch is reached, strict
  penetration is exceeded, and a gap without observed contact is unknown.
  The source-only arm retains otherwise eligible touched or unknown levels.
  The untouched arm uses the identical inventory and ordering, retaining
  only proven untouched levels.
- Use the frozen setup population from the active-stop comparison.
  The two new variants run one target policy per stop profile. Their lane
  key matches the frozen session lane for comparison. The candidate policy
  is identified by the report variant and detailed target evidence.
  Previous-day extrema remain outside this candidate.

Use `nasdaq-retrospective-development --packet <absolute-json> --sha256 <digest> --output <fresh-absolute-directory> --compare-active-structural-target`
for each pinned July, August and October packet.

## Development results

All 192 date/clock cuts reproduced the active-stop simulations. Stop identities and prices matched in the two new variants. Raw reports are under C:/MoneyWay/session/nasdaq-active-structural-target-v2.

At UTC+3, frozen, source-only and untouched directional entries were 5/5/4
at the boundary open and 3/3/3 at the delayed open. Each scenario variant
had one unique entry per model. The source-only arm kept all 27 directional
session targets. The untouched arm kept 21 session targets, including six
price replacements, and left six decisions without a TP. Selected
structural fallback prices appeared in the H1 control. The H4 directional
and scenario arms did not select a standalone H1/H4 fallback in this run.

- 2026-07: SHA-256 7dd1e08b408fb93173d42df9fd103d4ef7613b94742b21b140312b69f1c1262b
- 2026-08: SHA-256 e29f9f7f8f6d5d21c2791fa14333722d4e0a680c54fbcf728d79ab922891fedb
- 2026-10: SHA-256 5b4eeaa2b28d27fd09eef11893c1e2b89eee104a4dc6606096981301bfaad42c

### Target inventory

Counts use decision ID, stop profile and reference ID within each clock and arm, shared across the two entry models. Replacements compare selected price with the preceding policy (frozen session or source-only). Missing counts decisions without a selected TP, including those without a surviving stop.

| UTC offset | Arm | Variant | Eligible/rejected by source | Reached/exceeded/untouched/unknown | Replaced/new/missing TP |
| --- | --- | --- | --- | --- | --- |
| 0 | H1 | Sources | Session 81/81, H1 42/50, H4 26/101 | 0/52/93/236 | 0/0/0 |
| 0 | H1 | Untouched | Session 81/81, H1 12/80, H4 0/127 | 0/52/93/236 | 0/0/0 |
| 2 | H1 | Sources | Session 168/186, H1 123/172, H4 88/179 | 0/227/157/532 | 0/1/8 |
| 2 | H1 | Untouched | Session 132/222, H1 21/274, H4 4/263 | 0/227/157/532 | 6/0/39 |
| 3 | Directional | Sources | Session 45/9, H1 31/20, H4 2/84 | 0/64/34/93 | 0/0/0 |
| 3 | Directional | Untouched | Session 33/21, H1 1/50, H4 0/86 | 0/64/34/93 | 6/0/6 |
| 3 | H1 | Sources | Session 399/27, H1 160/185, H4 105/237 | 0/343/331/439 | 0/0/6 |
| 3 | H1 | Untouched | Session 294/132, H1 27/318, H4 10/332 | 0/343/331/439 | 62/0/28 |
| 3 | Scenario | Sources | Session 12/0, H1 2/6, H4 6/2 | 0/8/8/12 | 0/0/0 |
| 3 | Scenario | Untouched | Session 6/6, H1 2/6, H4 0/8 | 0/8/8/12 | 6/0/0 |

### Simulation by profile

Profiles 1, 2 and 3 use 1/1, 2/2 and 3/3. Each row deduplicates identical outcomes across H4 paths. Entry count uses distinct market realignment IDs. Counts are rejected/TP/SL/incomplete/ambiguous. Distances are absolute points calculated from the simulated entry, and distance and planned reward/risk distributions are minimum/median/maximum. R statistics use resolved gross outcomes in entry order. NA represents missing metrics, including profit factor with no losses. Costs were unavailable.

| UTC offset | Arm | Entry model | Target policy | Profile | Entries | Outcomes | SL distance | TP distance | Planned B:R | Gross R / expectancy / PF / drawdown |
| --- | --- | --- | --- | --- | ---: | --- | --- | --- | --- | --- |
| 0 | H1 | Boundary | Frozen | 1 M5 | 7 | 20/5/1/1/0 | 5.6/35.1/45.1 | 0.3/5.5/23.7 | 0.008/0.271/0.982 | 1.051/0.175/2.051/1 |
| 0 | H1 | Boundary | Frozen | 1 session | 7 | 20/1/4/2/0 | 5.6/35.1/45.1 | 49/156.9/234.5 | 1.384/4.305/28.018 | -2.405/-0.481/0.399/2.405 |
| 0 | H1 | Boundary | Frozen | 2 M5 | 4 | 23/2/2/0/0 | 14.8/37.9/60.8 | 4.5/24.75/51 | 0.124/0.548/1.291 | -1.504/-0.376/0.248/2 |
| 0 | H1 | Boundary | Frozen | 2 session | 4 | 23/1/3/0/0 | 14.8/37.9/60.8 | 57.9/154/227.1 | 1.595/4.117/10.601 | -1.405/-0.351/0.532/2 |
| 0 | H1 | Boundary | Frozen | 3 M5 | 2 | 25/1/1/0/0 | 14.8/37.8/60.8 | 8.1/36.85/65.6 | 0.547/0.813/1.079 | -0.453/-0.226/0.547/1 |
| 0 | H1 | Boundary | Frozen | 3 session | 2 | 25/0/2/0/0 | 14.8/37.8/60.8 | 151.1/154/156.9 | 2.485/6.543/10.601 | -2/-1/0/2 |
| 0 | H1 | Boundary | Sources | 1 | 7 | 20/1/4/2/0 | 5.6/35.1/45.1 | 49/156.9/234.5 | 1.384/4.305/28.018 | -2.405/-0.481/0.399/2.405 |
| 0 | H1 | Boundary | Sources | 2 | 4 | 23/1/3/0/0 | 14.8/37.9/60.8 | 57.9/154/227.1 | 1.595/4.117/10.601 | -1.405/-0.351/0.532/2 |
| 0 | H1 | Boundary | Sources | 3 | 2 | 25/0/2/0/0 | 14.8/37.8/60.8 | 151.1/154/156.9 | 2.485/6.543/10.601 | -2/-1/0/2 |
| 0 | H1 | Boundary | Untouched | 1 | 7 | 20/1/4/2/0 | 5.6/35.1/45.1 | 49/156.9/234.5 | 1.384/4.305/28.018 | -2.405/-0.481/0.399/2.405 |
| 0 | H1 | Boundary | Untouched | 2 | 4 | 23/1/3/0/0 | 14.8/37.9/60.8 | 57.9/154/227.1 | 1.595/4.117/10.601 | -1.405/-0.351/0.532/2 |
| 0 | H1 | Boundary | Untouched | 3 | 2 | 25/0/2/0/0 | 14.8/37.8/60.8 | 151.1/154/156.9 | 2.485/6.543/10.601 | -2/-1/0/2 |
| 0 | H1 | Delayed | Frozen | 1 M5 | 6 | 21/4/1/1/0 | 6.9/30.95/40.5 | 2/11.1/28.5 | 0.058/0.466/1.044 | 1.125/0.225/2.125/1 |
| 0 | H1 | Delayed | Frozen | 1 session | 7 | 20/1/4/2/0 | 6.9/28.2/40.5 | 49.3/158/239.3 | 1.405/5.603/22.551 | -2.277/-0.455/0.431/2.277 |
| 0 | H1 | Delayed | Frozen | 2 M5 | 4 | 23/2/2/0/0 | 16.1/38.95/53.9 | 4.2/26.7/50.9 | 0.179/0.603/1.09 | -1.56/-0.39/0.22/2 |
| 0 | H1 | Delayed | Frozen | 2 session | 4 | 23/1/3/0/0 | 16.1/38.95/53.9 | 59.6/156.8/223.3 | 1.723/4.044/9.665 | -1.277/-0.319/0.574/2 |
| 0 | H1 | Delayed | Frozen | 3 M5 | 2 | 25/1/1/0/0 | 16.1/35/53.9 | 6.8/39.65/72.5 | 0.422/0.884/1.345 | -0.578/-0.289/0.422/1 |
| 0 | H1 | Delayed | Frozen | 3 session | 2 | 25/0/2/0/0 | 16.1/35/53.9 | 155.6/156.8/158 | 2.931/6.298/9.665 | -2/-1/0/2 |
| 0 | H1 | Delayed | Sources | 1 | 7 | 20/1/4/2/0 | 6.9/28.2/40.5 | 49.3/158/239.3 | 1.405/5.603/22.551 | -2.277/-0.455/0.431/2.277 |
| 0 | H1 | Delayed | Sources | 2 | 4 | 23/1/3/0/0 | 16.1/38.95/53.9 | 59.6/156.8/223.3 | 1.723/4.044/9.665 | -1.277/-0.319/0.574/2 |
| 0 | H1 | Delayed | Sources | 3 | 2 | 25/0/2/0/0 | 16.1/35/53.9 | 155.6/156.8/158 | 2.931/6.298/9.665 | -2/-1/0/2 |
| 0 | H1 | Delayed | Untouched | 1 | 7 | 20/1/4/2/0 | 6.9/28.2/40.5 | 49.3/158/239.3 | 1.405/5.603/22.551 | -2.277/-0.455/0.431/2.277 |
| 0 | H1 | Delayed | Untouched | 2 | 4 | 23/1/3/0/0 | 16.1/38.95/53.9 | 59.6/156.8/223.3 | 1.723/4.044/9.665 | -1.277/-0.319/0.574/2 |
| 0 | H1 | Delayed | Untouched | 3 | 2 | 25/0/2/0/0 | 16.1/35/53.9 | 155.6/156.8/158 | 2.931/6.298/9.665 | -2/-1/0/2 |
| 2 | H1 | Boundary | Frozen | 1 M5 | 18 | 41/14/1/3/0 | 19.4/67.85/193.2 | 0.5/12.15/92.8 | 0.004/0.202/2.835 | 2.827/0.188/3.827/1 |
| 2 | H1 | Boundary | Frozen | 1 session | 20 | 39/6/8/6/0 | 19.4/67.85/193.2 | 3.9/100.25/294.2 | 0.048/2.366/9.445 | 0.965/0.069/1.121/5.837 |
| 2 | H1 | Boundary | Frozen | 2 M5 | 11 | 48/8/2/1/0 | 22.5/66.7/193.2 | 0.7/13.8/176.3 | 0.004/0.227/1.548 | 0.481/0.048/1.241/1 |
| 2 | H1 | Boundary | Frozen | 2 session | 11 | 48/1/6/4/0 | 22.5/66.7/193.2 | 10.5/102.7/294.2 | 0.079/2.398/8.287 | -5.921/-0.846/0.013/5.921 |
| 2 | H1 | Boundary | Frozen | 3 M5 | 8 | 51/4/2/2/0 | 27.9/114.8/206.7 | 4.2/11.7/176.3 | 0.026/0.206/1.548 | -1.369/-0.228/0.316/1.889 |
| 2 | H1 | Boundary | Frozen | 3 session | 8 | 51/1/4/3/0 | 27.9/114.8/206.7 | 10.5/93.85/273.1 | 0.079/1.113/3.681 | -3.921/-0.784/0.02/3.921 |
| 2 | H1 | Boundary | Sources | 1 | 20 | 39/6/8/6/0 | 19.4/67.85/193.2 | 3.9/100.25/294.2 | 0.048/2.366/9.445 | 0.965/0.069/1.121/5.837 |
| 2 | H1 | Boundary | Sources | 2 | 11 | 48/1/6/4/0 | 22.5/66.7/193.2 | 10.5/102.7/294.2 | 0.079/2.398/8.287 | -5.921/-0.846/0.013/5.921 |
| 2 | H1 | Boundary | Sources | 3 | 8 | 51/1/4/3/0 | 27.9/114.8/206.7 | 10.5/93.85/273.1 | 0.079/1.113/3.681 | -3.921/-0.784/0.02/3.921 |
| 2 | H1 | Boundary | Untouched | 1 | 18 | 41/5/7/6/0 | 19.4/55.9/193.2 | 35.2/108.4/294.2 | 0.468/2.366/9.445 | 1.873/0.156/1.268/4.929 |
| 2 | H1 | Boundary | Untouched | 2 | 8 | 51/0/5/3/0 | 22.5/54.5/193.2 | 54.4/96.6/294.2 | 0.468/2.659/8.287 | -5/-1/0/5 |
| 2 | H1 | Boundary | Untouched | 3 | 6 | 53/0/4/2/0 | 27.9/103.1/206.7 | 54.4/93.85/246.4 | 0.373/1.113/3.681 | -4/-1/0/4 |
| 2 | H1 | Delayed | Frozen | 1 M5 | 12 | 47/9/0/3/0 | 22.1/55.95/146.4 | 2.4/29.35/106.7 | 0.055/0.456/1.951 | 4.318/0.48/NA/0 |
| 2 | H1 | Delayed | Frozen | 1 session | 19 | 40/6/7/6/0 | 22.1/57.2/206.7 | 13.9/100.2/291.6 | 0.126/1.194/7.654 | -0.571/-0.044/0.918/5.472 |
| 2 | H1 | Delayed | Frozen | 2 M5 | 9 | 50/6/2/1/0 | 22.1/52.9/129.5 | 7/19.6/168.1 | 0.093/0.52/1.377 | 1.597/0.2/1.798/1 |
| 2 | H1 | Delayed | Frozen | 2 session | 11 | 48/1/6/4/0 | 22.1/57.2/206.7 | 13.9/108.5/291.6 | 0.107/2.509/7.654 | -5.893/-0.842/0.018/5.893 |
| 2 | H1 | Delayed | Frozen | 3 M5 | 6 | 53/2/2/2/0 | 22.1/100.45/166 | 7/15.8/168.1 | 0.061/0.521/1.557 | -1.02/-0.255/0.49/1.907 |
| 2 | H1 | Delayed | Frozen | 3 session | 8 | 51/1/4/3/0 | 22.1/109.3/212.4 | 13.9/93.75/283.3 | 0.107/0.986/4.91 | -3.893/-0.779/0.027/3.893 |
| 2 | H1 | Delayed | Sources | 1 | 19 | 40/6/7/6/0 | 22.1/57.2/206.7 | 13.9/100.2/291.6 | 0.126/1.194/7.654 | -0.571/-0.044/0.918/5.472 |
| 2 | H1 | Delayed | Sources | 2 | 11 | 48/1/6/4/0 | 22.1/57.2/206.7 | 13.9/108.5/291.6 | 0.107/2.509/7.654 | -5.893/-0.842/0.018/5.893 |
| 2 | H1 | Delayed | Sources | 3 | 8 | 51/1/4/3/0 | 22.1/109.3/212.4 | 13.9/93.75/283.3 | 0.107/0.986/4.91 | -3.893/-0.779/0.027/3.893 |
| 2 | H1 | Delayed | Untouched | 1 | 17 | 42/5/6/6/0 | 22.1/54.7/206.7 | 33.5/108.5/291.6 | 0.373/1.844/7.654 | 0.303/0.028/1.05/4.598 |
| 2 | H1 | Delayed | Untouched | 2 | 8 | 51/0/5/3/0 | 22.1/51.05/206.7 | 51.8/93.75/291.6 | 0.373/3.052/7.654 | -5/-1/0/5 |
| 2 | H1 | Delayed | Untouched | 3 | 6 | 53/0/4/2/0 | 22.1/87.65/212.4 | 51.8/93.75/283.3 | 0.336/0.986/4.91 | -4/-1/0/4 |
| 3 | Directional | Boundary | Frozen | 1 M5 | 3 | 6/3/0/0/0 | 56.6/69.7/175.2 | 5.1/23.4/61.2 | 0.09/0.134/0.878 | 1.102/0.367/NA/0 |
| 3 | Directional | Boundary | Frozen | 1 session | 3 | 6/2/0/1/0 | 56.6/69.7/175.2 | 17.4/117/120.1 | 0.307/0.668/1.723 | 2.031/1.015/NA/0 |
| 3 | Directional | Boundary | Frozen | 2 M5 | 2 | 7/2/0/0/0 | 56.6/63.15/69.7 | 6.2/33.7/61.2 | 0.11/0.494/0.878 | 0.988/0.494/NA/0 |
| 3 | Directional | Boundary | Frozen | 2 session | 2 | 7/2/0/0/0 | 56.6/63.15/69.7 | 17.4/68.75/120.1 | 0.307/1.015/1.723 | 2.031/1.015/NA/0 |
| 3 | Directional | Boundary | Frozen | 3 M5 | 2 | 7/2/0/0/0 | 148.6/174.6/200.6 | 11.1/19.35/27.6 | 0.055/0.121/0.186 | 0.241/0.121/NA/0 |
| 3 | Directional | Boundary | Frozen | 3 session | 2 | 7/1/0/1/0 | 148.6/174.6/200.6 | 45.8/91.8/137.8 | 0.228/0.578/0.927 | 0.228/0.228/NA/0 |
| 3 | Directional | Boundary | Sources | 1 | 3 | 6/2/0/1/0 | 56.6/69.7/175.2 | 17.4/117/120.1 | 0.307/0.668/1.723 | 2.031/1.015/NA/0 |
| 3 | Directional | Boundary | Sources | 2 | 2 | 7/2/0/0/0 | 56.6/63.15/69.7 | 17.4/68.75/120.1 | 0.307/1.015/1.723 | 2.031/1.015/NA/0 |
| 3 | Directional | Boundary | Sources | 3 | 2 | 7/1/0/1/0 | 148.6/174.6/200.6 | 45.8/91.8/137.8 | 0.228/0.578/0.927 | 0.228/0.228/NA/0 |
| 3 | Directional | Boundary | Untouched | 1 | 2 | 7/1/0/1/0 | 69.7/122.45/175.2 | 117/146.85/176.7 | 0.668/1.601/2.535 | 2.535/2.535/NA/0 |
| 3 | Directional | Boundary | Untouched | 2 | 1 | 8/1/0/0/0 | 69.7/69.7/69.7 | 176.7/176.7/176.7 | 2.535/2.535/2.535 | 2.535/2.535/NA/0 |
| 3 | Directional | Boundary | Untouched | 3 | 2 | 7/1/0/1/0 | 148.6/174.6/200.6 | 45.8/91.8/137.8 | 0.228/0.578/0.927 | 0.228/0.228/NA/0 |
| 3 | Directional | Delayed | Frozen | 1 M5 | 2 | 7/2/0/0/0 | 82.9/114.65/146.4 | 48/50.1/52.2 | 0.357/0.468/0.579 | 0.936/0.468/NA/0 |
| 3 | Directional | Delayed | Frozen | 1 session | 2 | 7/1/0/1/0 | 82.9/114.65/146.4 | 106.9/126.35/145.8 | 0.996/1.143/1.29 | 1.29/1.29/NA/0 |
| 3 | Directional | Delayed | Frozen | 2 M5 | 1 | 8/1/0/0/0 | 82.9/82.9/82.9 | 48/48/48 | 0.579/0.579/0.579 | 0.579/0.579/NA/0 |
| 3 | Directional | Delayed | Frozen | 2 session | 1 | 8/1/0/0/0 | 82.9/82.9/82.9 | 106.9/106.9/106.9 | 1.29/1.29/1.29 | 1.29/1.29/NA/0 |
| 3 | Directional | Delayed | Frozen | 3 M5 | 1 | 8/1/0/0/0 | 166/166/166 | 10.2/10.2/10.2 | 0.061/0.061/0.061 | 0.061/0.061/NA/0 |
| 3 | Directional | Delayed | Frozen | 3 session | 1 | 8/0/0/1/0 | 166/166/166 | 120.4/120.4/120.4 | 0.725/0.725/0.725 | NA/NA/NA/NA |
| 3 | Directional | Delayed | Sources | 1 | 2 | 7/1/0/1/0 | 82.9/114.65/146.4 | 106.9/126.35/145.8 | 0.996/1.143/1.29 | 1.29/1.29/NA/0 |
| 3 | Directional | Delayed | Sources | 2 | 1 | 8/1/0/0/0 | 82.9/82.9/82.9 | 106.9/106.9/106.9 | 1.29/1.29/1.29 | 1.29/1.29/NA/0 |
| 3 | Directional | Delayed | Sources | 3 | 1 | 8/0/0/1/0 | 166/166/166 | 120.4/120.4/120.4 | 0.725/0.725/0.725 | NA/NA/NA/NA |
| 3 | Directional | Delayed | Untouched | 1 | 2 | 7/1/0/1/0 | 82.9/114.65/146.4 | 145.8/154.65/163.5 | 0.996/1.484/1.972 | 1.972/1.972/NA/0 |
| 3 | Directional | Delayed | Untouched | 2 | 1 | 8/1/0/0/0 | 82.9/82.9/82.9 | 163.5/163.5/163.5 | 1.972/1.972/1.972 | 1.972/1.972/NA/0 |
| 3 | Directional | Delayed | Untouched | 3 | 1 | 8/0/0/1/0 | 166/166/166 | 120.4/120.4/120.4 | 0.725/0.725/0.725 | NA/NA/NA/NA |
| 3 | H1 | Boundary | Frozen | 1 M5 | 23 | 48/17/3/3/0 | 20.7/71.2/193.2 | 0.5/9.7/143.5 | 0.004/0.151/2.08 | 0.997/0.05/1.332/2 |
| 3 | H1 | Boundary | Frozen | 1 session | 23 | 48/9/7/7/0 | 20.7/71.2/193.2 | 13/107.6/294.2 | 0.162/1.723/8.287 | 1.939/0.121/1.277/2 |
| 3 | H1 | Boundary | Frozen | 2 M5 | 13 | 58/9/2/2/0 | 33.1/66.7/193.2 | 0.7/18.5/176.3 | 0.004/0.283/1.649 | 1.975/0.18/1.988/1 |
| 3 | H1 | Boundary | Frozen | 2 session | 13 | 58/5/4/4/0 | 33.1/66.7/193.2 | 0.2/103.2/294.2 | 0.002/1.819/8.287 | -0.368/-0.041/0.908/1.532 |
| 3 | H1 | Boundary | Frozen | 3 M5 | 12 | 59/7/3/2/0 | 51.3/102.2/206.7 | 0.2/24.3/176.3 | 0.003/0.198/1.714 | -2.172/-0.217/0.276/2.52 |
| 3 | H1 | Boundary | Frozen | 3 session | 12 | 59/4/3/5/0 | 51.3/102.2/206.7 | 0.2/91.3/263 | 0.002/0.84/3.556 | -1.902/-0.272/0.366/1.905 |
| 3 | H1 | Boundary | Sources | 1 | 23 | 48/9/7/7/0 | 20.7/71.2/193.2 | 13/107.6/294.2 | 0.162/1.723/8.287 | 1.939/0.121/1.277/2 |
| 3 | H1 | Boundary | Sources | 2 | 13 | 58/5/4/4/0 | 33.1/66.7/193.2 | 0.2/103.2/294.2 | 0.002/1.819/8.287 | -0.368/-0.041/0.908/1.532 |
| 3 | H1 | Boundary | Sources | 3 | 12 | 59/4/3/5/0 | 51.3/102.2/206.7 | 0.2/91.3/263 | 0.002/0.84/3.556 | -1.902/-0.272/0.366/1.905 |
| 3 | H1 | Boundary | Untouched | 1 | 23 | 48/7/7/9/0 | 20.7/71.2/193.2 | 36.1/126.2/297.7 | 0.356/2.482/8.287 | 2.427/0.173/1.347/2 |
| 3 | H1 | Boundary | Untouched | 2 | 11 | 60/3/4/4/0 | 33.1/66.7/193.2 | 82.7/103.2/294.2 | 0.468/2.535/8.287 | 0.35/0.05/1.088/2 |
| 3 | H1 | Boundary | Untouched | 3 | 11 | 60/3/4/4/0 | 51.3/90.5/206.7 | 45.8/85.2/263 | 0.228/0.939/3.556 | -2.266/-0.324/0.433/2.266 |
| 3 | H1 | Delayed | Frozen | 1 M5 | 16 | 55/10/3/3/0 | 23.8/69.05/179.1 | 1.1/42.3/157.8 | 0.034/0.526/2.885 | 2.765/0.213/1.922/2 |
| 3 | H1 | Delayed | Frozen | 1 session | 22 | 49/8/7/7/0 | 23.8/81.9/206.7 | 12.4/106.05/291.6 | 0.153/1.733/9.838 | 2.152/0.143/1.307/2.399 |
| 3 | H1 | Delayed | Frozen | 2 M5 | 10 | 61/6/2/2/0 | 38.1/55.05/179.1 | 10.8/34.8/168.1 | 0.269/0.467/1.461 | 1.485/0.186/1.743/1 |
| 3 | H1 | Delayed | Frozen | 2 session | 11 | 60/3/4/4/0 | 38.1/57.2/206.7 | 77/109.1/291.6 | 0.373/1.982/7.654 | -0.854/-0.122/0.787/1.627 |
| 3 | H1 | Delayed | Frozen | 3 M5 | 9 | 62/4/3/2/0 | 31.6/96.5/179.1 | 10.2/28/168.1 | 0.061/0.387/1.522 | -1.723/-0.246/0.426/2.67 |
| 3 | H1 | Delayed | Frozen | 3 session | 10 | 61/2/3/5/0 | 31.6/104.8/212.4 | 28.7/95.65/263.5 | 0.336/1.178/3.234 | -2.307/-0.461/0.231/2.307 |
| 3 | H1 | Delayed | Sources | 1 | 22 | 49/8/7/7/0 | 23.8/81.9/206.7 | 12.4/106.05/291.6 | 0.153/1.733/9.838 | 2.152/0.143/1.307/2.399 |
| 3 | H1 | Delayed | Sources | 2 | 11 | 60/3/4/4/0 | 38.1/57.2/206.7 | 77/109.1/291.6 | 0.373/1.982/7.654 | -0.854/-0.122/0.787/1.627 |
| 3 | H1 | Delayed | Sources | 3 | 10 | 61/2/3/5/0 | 31.6/104.8/212.4 | 28.7/95.65/263.5 | 0.336/1.178/3.234 | -2.307/-0.461/0.231/2.307 |
| 3 | H1 | Delayed | Untouched | 1 | 23 | 48/7/7/9/0 | 23.8/80.9/206.7 | 39.4/141.5/314.8 | 0.32/1.972/13.062 | 2.24/0.16/1.32/2 |
| 3 | H1 | Delayed | Untouched | 2 | 11 | 60/3/4/4/0 | 38.1/68.8/206.7 | 75.3/109.1/291.6 | 0.373/1.982/7.654 | -0.561/-0.08/0.86/2 |
| 3 | H1 | Delayed | Untouched | 3 | 10 | 61/2/4/4/0 | 31.6/92/212.4 | 71.3/91.3/263.5 | 0.336/0.878/3.234 | -2.728/-0.455/0.318/2.728 |
| 3 | Scenario | Boundary | Frozen | 1 M5 | 1 | 1/1/0/0/0 | 48/48/48 | 16/16/16 | 0.333/0.333/0.333 | 0.333/0.333/NA/0 |
| 3 | Scenario | Boundary | Frozen | 1 session | 1 | 1/0/1/0/0 | 48/48/48 | 152.1/152.1/152.1 | 3.169/3.169/3.169 | -1/-1/0/1 |
| 3 | Scenario | Boundary | Frozen | 2 M5 | 1 | 1/1/0/0/0 | 61/61/61 | 16/16/16 | 0.262/0.262/0.262 | 0.262/0.262/NA/0 |
| 3 | Scenario | Boundary | Frozen | 2 session | 1 | 1/0/1/0/0 | 61/61/61 | 152.1/152.1/152.1 | 2.493/2.493/2.493 | -1/-1/0/1 |
| 3 | Scenario | Boundary | Frozen | 3 M5 | 0 | 2/0/0/0/0 | NA | NA | NA | NA/NA/NA/NA |
| 3 | Scenario | Boundary | Frozen | 3 session | 0 | 2/0/0/0/0 | NA | NA | NA | NA/NA/NA/NA |
| 3 | Scenario | Boundary | Sources | 1 | 1 | 1/0/1/0/0 | 48/48/48 | 152.1/152.1/152.1 | 3.169/3.169/3.169 | -1/-1/0/1 |
| 3 | Scenario | Boundary | Sources | 2 | 1 | 1/0/1/0/0 | 61/61/61 | 152.1/152.1/152.1 | 2.493/2.493/2.493 | -1/-1/0/1 |
| 3 | Scenario | Boundary | Sources | 3 | 0 | 2/0/0/0/0 | NA | NA | NA | NA/NA/NA/NA |
| 3 | Scenario | Boundary | Untouched | 1 | 1 | 1/0/1/0/0 | 48/48/48 | 251.2/251.2/251.2 | 5.233/5.233/5.233 | -1/-1/0/1 |
| 3 | Scenario | Boundary | Untouched | 2 | 1 | 1/0/1/0/0 | 61/61/61 | 251.2/251.2/251.2 | 4.118/4.118/4.118 | -1/-1/0/1 |
| 3 | Scenario | Boundary | Untouched | 3 | 0 | 2/0/0/0/0 | NA | NA | NA | NA/NA/NA/NA |
| 3 | Scenario | Delayed | Frozen | 1 M5 | 1 | 1/1/0/0/0 | 39.9/39.9/39.9 | 24.1/24.1/24.1 | 0.604/0.604/0.604 | 0.604/0.604/NA/0 |
| 3 | Scenario | Delayed | Frozen | 1 session | 1 | 1/0/1/0/0 | 39.9/39.9/39.9 | 160.2/160.2/160.2 | 4.015/4.015/4.015 | -1/-1/0/1 |
| 3 | Scenario | Delayed | Frozen | 2 M5 | 1 | 1/1/0/0/0 | 52.9/52.9/52.9 | 24.1/24.1/24.1 | 0.456/0.456/0.456 | 0.456/0.456/NA/0 |
| 3 | Scenario | Delayed | Frozen | 2 session | 1 | 1/0/1/0/0 | 52.9/52.9/52.9 | 160.2/160.2/160.2 | 3.028/3.028/3.028 | -1/-1/0/1 |
| 3 | Scenario | Delayed | Frozen | 3 M5 | 0 | 2/0/0/0/0 | NA | NA | NA | NA/NA/NA/NA |
| 3 | Scenario | Delayed | Frozen | 3 session | 0 | 2/0/0/0/0 | NA | NA | NA | NA/NA/NA/NA |
| 3 | Scenario | Delayed | Sources | 1 | 1 | 1/0/1/0/0 | 39.9/39.9/39.9 | 160.2/160.2/160.2 | 4.015/4.015/4.015 | -1/-1/0/1 |
| 3 | Scenario | Delayed | Sources | 2 | 1 | 1/0/1/0/0 | 52.9/52.9/52.9 | 160.2/160.2/160.2 | 3.028/3.028/3.028 | -1/-1/0/1 |
| 3 | Scenario | Delayed | Sources | 3 | 0 | 2/0/0/0/0 | NA | NA | NA | NA/NA/NA/NA |
| 3 | Scenario | Delayed | Untouched | 1 | 1 | 1/0/1/0/0 | 39.9/39.9/39.9 | 259.3/259.3/259.3 | 6.499/6.499/6.499 | -1/-1/0/1 |
| 3 | Scenario | Delayed | Untouched | 2 | 1 | 1/0/1/0/0 | 52.9/52.9/52.9 | 259.3/259.3/259.3 | 4.902/4.902/4.902 | -1/-1/0/1 |
| 3 | Scenario | Delayed | Untouched | 3 | 0 | 2/0/0/0/0 | NA | NA | NA | NA/NA/NA/NA |
