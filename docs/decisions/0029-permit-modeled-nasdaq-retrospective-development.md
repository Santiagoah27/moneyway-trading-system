# ADR 0029: Permit modeled Nasdaq retrospective Development replay

## Status

Accepted by explicit owner authorization on 2026-12-02 for the 22 October
2026 Development weekdays and the corresponding US100 Demo warm-up.

## Decision

The isolated retrospective Worker command may replay raw OANDA_Global-Demo-1
US100 bars under three independent V1 clock hypotheses. Preserve the original
`copy_rates_range` integer for every row in the hash-pinned input packet and
retain the source array and extraction metadata hashes. Each projection
interprets that integer on an unshifted epoch coordinate and subtracts either
0, 3 or 2 hours once. Inputs containing mapped timestamps are outside this
contract. The official MT5 Python API documentation describes UTC output and
the OANDA daily-close documentation describes a server convention. The three
projections test sensitivity to the representation without choosing a clock.

Modeled availability is projected open plus nominal timeframe duration.
This model establishes neither historical acquisition nor provider finality.
Use the existing synchronized replay and frozen research candidates with
America/Bogota preparation at 08:00 and the existing 08:30–11:30 observation
window. Retain the documentary coverage runner's 40-hour H4, 15-hour H1 and
6-hour M5/M1 lookbacks from preparation. Existing stage-specific coverage
checks govern abstention. An incomplete H1 session cannot supply its extrema.
An available independent session or downstream control may still produce
documentary diagnostics. Preserve H4 gaps, missing exact preparation close,
confirmed-pivot timing, M5/M1 gaps and intrabar ambiguity.

The Worker reads a separate research packet, never a documentary registration.
No timestamps from this command qualify as reviewed UTC or observed
availability. ADR 0027 and the normal documentary, prospective and canonical
admission policies retain their existing requirements. Published strategies,
Validation and HeldOut remain outside this mode. Output stays non-operational
and records the existing conditional geometry, not broker orders, fills or
PnL. The report retains H4-conditioned arms and the independent H1 control,
with first blockers, FVG branches and geometry linked by event IDs. Count
distinct market events within a session and arm. Associations across profiles
or clock hypotheses are not separate setups. A different Development range
requires an explicitly scoped revision.

## Reproduction

With Python and NumPy already available, use a fresh output path outside the
repository. The packer reads only the retained source artifacts.

```powershell
$root = 'C:\MoneyWay\session\nasdaq-retrospective-development-202610-v1'
$packet = Join-Path $root 'retrospective-packet-v1.json'
python -B tools/research/prepare_nasdaq_retrospective.py --source $root --output $packet
$digest = (Get-FileHash -LiteralPath $packet -Algorithm SHA256).Hash.ToLowerInvariant()
dotnet run --project src/backend/MoneyWay.Worker -- nasdaq-retrospective-development --packet $packet --sha256 $digest --output (Join-Path $root 'retrospective-replay-v1')
```

[ADR 0027](0027-permit-isolated-experimental-strategy-hypotheses.md) ·
[ADR 0028](0028-define-candidate-nasdaq-session-windows.md) ·
[MetaQuotes Python copy_rates_range](https://www.mql5.com/en/docs/python_metatrader5/mt5copyratesrange_py) ·
[OANDA MT5 guide](https://help.oanda.com/bvi/en/faqs/mt5-user-guide-bvi.htm)
