# Nasdaq end-to-end conditional receipt simulation V1

Use `mt5-causal-availability --view conditional-receipt-simulation` with
the existing anchored receipt cut, SHA-256 pins, Development research date
and frozen observer journal. Supply the hash-pinned simulation manifest via
`--comparison-request` and `--comparison-request-sha256`. Write the report
to a new file outside the repository and source.

Manifest fields are `version`
(`EXP-NQ-END-TO-END-CONDITIONAL-RESEARCH-SIMULATION-V1`), `date`,
`anchor`, `boundary`, `observed_through_host_utc_candidate`, `preparation`
(the actual first preparation discovery as `as_of_utc` and its receipt
`boundary`), and `closure` (the existing date-scoped conditional closure
declaration, with optional contradictory quote evidence). The observation
frontier must equal the selected receipt's original discovery label.
The manifest may be declared during offline research. It supplies neither
a contemporaneous clock declaration nor authenticated time.

The UTC+2 hypothesis supplies modeled candle coordinates only. H1 uses
the first preparation prefix, and actual discovery labels remain attached
to every admitted bar. Historical bars observable by preparation can supply
context. After preparation, a bar first discovered at or after an
interruption notice cannot fill the interval between the previous
receipt and that notice. Already observed bars keep their original
availability. Lifecycle V2 and V3 see identical inputs.
Required steps must retain their existing receipt ordering, with no
reservation from an unobservable signal or modeled entry after a late
signal. The frozen delayed-open OHLC model uses the waiting bar as
hypothetical geometry only. A waiting bar discovered with or after the
entry observation cannot establish the required order. Gross R is
published only on a resolved modeled exit. Use later continuous, in-scope
evidence for exits beyond 11:30. The existing entry cutoff and gaps still
apply.

All results are offline, hypothetical and non-executable. The observation
label for a modeled outcome indicates when its admitted evidence was
available, and is separate from the modeled entry or exit coordinates.
The composition supplies no executable Bid/Ask fill, costs, margin
evidence, qualified prospective admission or broker authorization.

The synthetic positive fixture can be run without a collector or
broker connection.

```powershell
dotnet test tests/integration/MoneyWay.IntegrationTests/MoneyWay.IntegrationTests.csproj --filter FullyQualifiedName~ConditionalReceiptSimulationReplaysOneTradeAndRejectsLateSignalDiscovery
```

Both candidates model one entry at 105, with a stop at 94 and a target
at 120. The fixture resolves the target for 15/11 gross R and also
checks delayed signal discovery, missing support and early observation
cutoffs.

## Demo receipt progression

Use the same manifest and receipt pins with `--view conditional-demo`.
This consumes the existing observer's verified discoveries in receipt
order and evaluates each cut from effective preparation onward. The
report records strategy, reservation, open position and terminal changes.
The first modeled position is carried through later cuts via the existing
OHLC exit evaluator. Terminal outcomes and the single-attempt rule remain
fixed for each candidate and session during deterministic replay.

Persist the report to a new file with `--report`. In the Development API
set `NasdaqConditionalDemo__ReportPath` to that file and
`NasdaqConditionalDemo__ExpectedSha256` to the printed report digest.
The existing web interface displays that pinned report. A newly sealed
prefix can be replayed and published as a separate report without
altering old snapshots or launching the collector or observer. The Demo
can use the sealed December 11 journal and the synthetic position tests.
