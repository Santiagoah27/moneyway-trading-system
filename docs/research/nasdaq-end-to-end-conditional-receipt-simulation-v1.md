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

## Automatic Demo publication

Run the existing Worker host with a pinned, session-specific manifest.
The host follows the existing observer's append-only
`receipt-discoveries.ndjson`. It processes only complete lines and verifies
their receipt hashes and predecessor chain. It takes preparation from
the first actual discovery in the existing preparation window and uses
each receipt's recorded discovery time for its cut.

The manifest uses the following fields. Use absolute local paths and
the existing explicit `closure` policy with its provenance pin. The
Worker takes the exact receipt anchor and deadline from the
supervisor's `observer-launch.json` alongside the journal. It can start
before the supervisor has published either file.

```json
{
  "schema": "moneyway.nasdaq-conditional-demo-observer.v1",
  "date": "2026-12-11",
  "source_directory": "C:/absolute/collector-directory",
  "observer_journal": "C:/absolute/observer/receipt-discoveries.ndjson",
  "closure": {
    "version": "EXP-NQ-CONDITIONAL-PROVIDER-CLOSURE-RESEARCH-ADMISSION-V1",
    "development_date": "2026-12-11",
    "native_minus_utc_seconds": 7200,
    "closed_from_native": 1796947200,
    "closed_through_native": 1796950800,
    "provenance": { "path": "C:/absolute/provenance.md", "sha256": "<sha256>" }
  }
}
```

Set `NasdaqConditionalDemo__ManifestPath`,
`NasdaqConditionalDemo__ManifestSha256` and
`NasdaqConditionalDemo__PublicationDirectory` for the Worker.
Set the same manifest hash and publication directory for the Development
API. In automatic mode leave `NasdaqConditionalDemo__ReportPath` unset.
Use a dedicated local output directory per manifest, outside Git and
the source and observer directories. Give the Worker write access and
the API read access. No changes to the observer command are needed.

The API route remains `GET /api/nasdaq/conditional-demo`. The Worker
writes each report by content hash and replaces the latest pointer only
after the report is durable. It verifies previously published journal
bytes on restart and reconstructs the position history from the same
prefix when a new receipt arrives. A partial, altered or unverified
prefix cannot replace the last valid report. The original pinned-file
mode remains available for frozen reports.

## Demo UI acceptance

Open `http://localhost:5173/#nasdaq-conditional-demo` or follow **Abrir
demo condicional Nasdaq** from the MoneyWay home page. The view checks
the API again five seconds after each completed request.

For a frozen report, run the Development API with
`NasdaqConditionalDemo__ReportPath` set to the selected JSON and
`NasdaqConditionalDemo__ExpectedSha256` set to its SHA-256. Keep
`NasdaqConditionalDemo__PublicationDirectory` unset for this check.
Run the existing React app on port 5173 with
`VITE_NASDAQ_CONDITIONAL_DEMO_EVIDENCE=recorded` for the sealed
December report or `synthetic` for the simulator fixtures. Set this
before starting Vite. This frontend setting declares the source for
the operator. The report does not carry a source classification.

- December 11 · Receipt 13081, 589 receipts, M1 coverage abstention
  for both candidates, and zero hypothetical entries.
- Synthetic open · Entry 105, stop 94 and target 120.
- Synthetic TP · Exit 120 and +1.3636 gross R.
- Synthetic SL · Exit 94 and -1.0000 gross R.

For the refresh check, use the existing automatic publication mode
and append eligible discoveries from an offline copy of the observer
journal. Keep the view open and verify that its receipt advances
without reloading the page. With no report the view shows that nothing
has been published. If a refresh fails after a successful read it
identifies the displayed result as the last available report.
