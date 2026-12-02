# Nasdaq prospective receipt-cut diagnostic V1

The Worker command `mt5-causal-availability --view receipt-cut` reports which
OANDA Global Markets Limited / `OANDA_Global-Demo-1` / demo `US100` samples were
usable within a pinned receipt cut. Output is create-only and outside the
repository and receipt directory. The payload carries the exact cut receipt,
SHA-256, directory scope, and receipt/probe manifest SHA-256. A nonempty
diagnostic range can additionally pin an earlier anchor. Only observations in
`(anchor, cut]` contribute samples. The anchor establishes the incoming hash
link, and lineage before it is outside the scope of the report.

## Runbook for an authorized Development session

1. Declare the session and evidence directory before starting. Use the existing
   read-only collector and `mt5-receipt observe`, with isolated diagnostic
   progress and a pinned anchor if the source has a prior history. Keep the
   file names and bytes intact. The receipt and its probe must be present.
2. At the intended evaluation, select the last receipt actually seen by the
   observer by its sequence and SHA-256. Save that pair before running the
   diagnostic. Pin the anchor from the recorded setup. Optionally copy the
   observer's receipt-discovery NDJSON and pin its SHA-256 at the same time.
   The journal uses `sequence`, `sha256`, and `observedAtHostUtcCandidate` per
   row. The capture supervisor already writes this format.
3. Run the following with a new report path, from the repository root. With an
   isolated chain beginning at sequence 1, omit both anchor options. Without
   a preserved receipt-discovery journal, omit both journal options.

```powershell
dotnet src/backend/MoneyWay.Worker/bin/Debug/net10.0/MoneyWay.Worker.dll `
  mt5-causal-availability --view receipt-cut --source $receiptDirectory `
  --anchor-sequence $anchorSequence --anchor-sha256 $anchorHash `
  --through-sequence $cutSequence --through-sha256 $cutHash `
  --observer-journal $frozenJournal --observer-journal-sha256 $journalHash `
  --report $newReportPath
```

4. Preserve the report and its emitted SHA-256. Re-run the same pins and journal
   into a different output file in the same evidence scope for byte comparison.
   A cut selected from a retained journal after the session reconstructs the
   recorded prefix for inspection. It cannot demonstrate that an evaluation
   actually ran during that session.

## Evidence boundary

- The result uses `FirstUsableHistorical` from the existing causal projection.
  It preserves native identity, literal OHLC, source position and exact receipt
  and probe references. Position zero and samples without a usable historical
  observation are listed with exclusions. A later revision is counted while
  the original frozen value is preserved. Prefix validation failure leaves the
  report without samples and exits 3.
- The continuity notices and native gaps describe observed intervals, acquisition
  issues and run changes. The report retains intact evidence on either side of
  a gap for inspection. An unclassified gap can include a market closure.
  Receipt order cannot establish continuous capture. Receipt-clock and collector
  GMT regressions can be reported. Forward clock steps and clock uncertainty
  remain unresolved without continuity evidence.
- The optional pinned journal supplies local receipt labels only. Exact sequence
  and receipt SHA-256 must match, and conflicting labels are excluded. A journal
  hash attests to byte identity and does not authenticate when it was created.
- The existing preparation records have no verified receipt-cut binding.
  Supplied unbound references in the service remain exclusions. The CLI uses
  no human assertions, and the report makes no H4 direction selection.
- `StandardEvaluation=NotEvaluated`. A reviewed temporal basis for native UTC
  opens and closed candles, plus availability enforced at each evaluation
  boundary, is required before calling Standard. Bogotá rule windows need a
  supported clock basis. The report cannot make canonical replay inputs or
  bind a supervised attempt. `CanonicalReady`, `CanonicalAdmissionPermitted`
  and `OperationalSignal` are always false.

## Existing Development evidence

The November 25 retained receipts permit a repeatable test with anchor 4910.
Run cut 5094 with only the scoped bytes through that cut, add records and probes
5095–5178, then rerun 5094 with the same pins and frozen journal. The two
reports must match byte for byte. Cut 5178 may expose the additional usable
samples. Retain source, copy, and report hashes. This procedure needs neither
terminal access nor a new official capture.

The retained Development acceptance produced 283 usable samples at cut 5094
(H4 16, H1 18, M5 51, M1 198). Adding the 84 later receipt/probe pairs left the
earlier report byte-identical. Cut 5178 produced 393 usable samples (H4 16,
H1 20, M5 69, M1 288). It preserved the 7,200-second native H1 gap and the
M5/M1 head advances that skipped observed periods. Standard remained
`NotEvaluated` at both cuts.

## Native pivot research from a Development receipt cut

The same one-shot Worker command supports `--view research-pivots`.
Use the receipt-cut arguments above with both anchor and observer journal pins.
Add `--research-date YYYY-MM-DD` for the approved prospective Development
acquisition date in Bogotá. Use a new report path. The command reads the receipts
and probes again through the exact pinned cut. A saved JSON report alone does
not qualify the input.

`EXP-NQ-MT5-RECEIPT-PIVOTS-V1` applies the existing strict pivot comparison
with one native bar on each side, independently in H4, H1, M5 and M1. Both
sides can qualify if a bar is strictly higher and lower than its neighbors.
A missing neighbor breaks the interval. The report distinguishes an
insufficient number of contiguous neighborhoods from an evaluated frame
with zero pivots. Exact original OHLC literals remain in the cut. An extremum
that cannot be represented exactly in the existing decimal comparison type
is counted as excluded and cannot bridge a gap. A detected native head
regression suppresses pivot evaluation for that frame.

Each member enters at its `FirstUsableHistorical` receipt in `(anchor, cut]`.
The pivot first becomes observable at the greatest receipt sequence in
its three-bar neighborhood. The native opening and nominal close are
coordinates of the source series. The exact intrabar event time and separate
provider publication time remain unknown. The optional times in the original
receipt-cut contract remain local labels and are required with same-date,
ordered and hash-matching discoveries for this research view. Their use
scopes the acquisition date. They do not set the pivot frontier or assert
authenticated availability. Future records outside the pin do not contribute.
Later historical revisions stay in their original receipts with their own
provenance and are counted in the cut without replacing the original version.

Only approved prospective Development sources belong here. The command
rejects acquisition dates before the existing prospective boundary, dates
registered as protected and native history predating that boundary. The
native-date check is a conservative calendar-label filter and performs no UTC
conversion. Select the Development partition before running the command.
Keep the same journal bytes and pins when reproducing a report.

This view abstains from UTC-based session classification and does not run the
end-to-end Nasdaq replay. It does not mark provider finality, clock accuracy,
or simultaneous acquisition across timeframes as verified. Its Application
output has native coordinates and receipt sequences, and implements no
canonical replay interface. Canonical readiness, canonical admission and
operational signals remain false.

## Read-only explorer in Nasdaq Historical Demo

Open `/#nasdaq-historical-demo` and choose **Explorar cortes de recibos**.
The local Development API exposes a registry at
`GET /api/nasdaq/historical-demo/receipt-cuts` and a verified report at
`GET /api/nasdaq/historical-demo/receipt-cuts/{id}`. The registry lists configured
pins. A report becomes available to the explorer after byte, schema, source and
cut identity validation. External origins and non-loopback requests are
rejected. There are no writes, client file paths, or attempt bindings.

Configure a server-owned directory containing only authorized Development
artifacts, and register each exact file name, sequence and SHA-256. Keep the
configuration local to the API process. For the retained November 25 reports:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:NasdaqReceiptCuts__DevelopmentDirectory = 'C:\absolute\authorized-development-directory'
$env:NasdaqReceiptCuts__Reports__nov25_5094__File = 'cut-5094-before.json'
$env:NasdaqReceiptCuts__Reports__nov25_5094__Sequence = '5094'
$env:NasdaqReceiptCuts__Reports__nov25_5094__Sha256 = 'a51642b506cba5dac5803c1d032addbe67e06c328f73d8086a53f9283d0f42e1'
$env:NasdaqReceiptCuts__Reports__nov25_5178__File = 'cut-5178.json'
$env:NasdaqReceiptCuts__Reports__nov25_5178__Sequence = '5178'
$env:NasdaqReceiptCuts__Reports__nov25_5178__Sha256 = '1228c8dd0b8dd833ad033f80bd28c97e569bb23ea8c222547a6c7b53247c2d93'
dotnet run --no-launch-profile --project src/backend/MoneyWay.Api --urls http://localhost:5080
```

Use lowercase registry IDs with letters, digits, hyphens or underscores. Start
the web frontend with its normal `npm run dev -- --host localhost` command.
Select 5094 and 5178. Their comparison should show 283 retained first
observations, zero missing or changed, and 110 added samples. The explorer
reports the common scope and anchor required for comparison. Dashboard counts
come from the verified samples. The UTC and admission limitations remain
visible on both cuts.

### Inspect native OHLC candles

In a loaded cut, select H4, H1, M5 or M1 under **Temporalidad**. Each chart page
contains up to 48 frozen samples ordered by native opening coordinate. The
price scale uses only lows and highs on that page. A dashed separator and its
native delta identify adjoining openings that depart from the declared period,
including across pages. Spacing is an ordinal layout and gaps carry no implied
cause or market continuity. The exact original strings are retained in the
candle details and the existing native sample table.

Select a candle by clicking it or using Enter, Space or the arrow keys.
**Copiar referencia nativa** copies JSON with the API's registered provider ID,
symbol, exact opening and clock domain, precision, cut pins, and first receipt
and probe identities. If clipboard access is unavailable, the same JSON is
shown as selectable text. This supplies documentary identifiers only.
For a preparation reference, the existing contract accepts exact H4/H1
documentary coordinates; M5/M1 remain inspectable here. The chart neither
saves observations nor computes a strategy result.

With the real November 25 report registry loaded in a local Development API,
set `MONEYWAY_NATIVE_CHART_API` to its base URL and run
`npm run test:run -- src/NasdaqReceiptCutExplorer.test.tsx` from the frontend.
The opt-in HTTP case traverses all four frames of cuts 5094 and 5178 and
checks that an M1 sample added after 5094 is absent from its chart.
