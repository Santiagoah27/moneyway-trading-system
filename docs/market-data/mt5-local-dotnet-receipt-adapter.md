# MT5 local .NET read-only receipt adapter

## Boundary and invocation

The .NET 10 adapter consumes the existing [collector v1](mt5-automatic-read-only-collector.md)
and probe v1 artifacts on demand. It does not integrate current data into the
canonical engine. The existing market-data separation in
[ADR 0001](../decisions/0001-select-application-stack.md) and
[ADR 0004](../decisions/0004-support-observable-market-data-resolution-in-canonical-replay.md)
is preserved; no service, endpoint, Worker registration or background polling is added.

- Application port: [IMt5CollectorReceiptReader](../../src/backend/MoneyWay.Application/MarketData/Receipt/IMt5CollectorReceiptReader.cs).
- Native receipt contracts: [Mt5ReceiptModels](../../src/backend/MoneyWay.Application/MarketData/Receipt/Mt5ReceiptModels.cs).
- Filesystem implementation: [LocalMt5CollectorReceiptReader](../../src/backend/MoneyWay.Infrastructure/MarketData/Mt5/LocalMt5CollectorReceiptReader.cs).
- Internal v1 wire validation: [Mt5WireContract](../../src/backend/MoneyWay.Infrastructure/MarketData/Mt5/Mt5WireContract.cs).

Example for an explicitly chosen local directory, from a .NET caller referencing
Application and Infrastructure:

```csharp
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Infrastructure.MarketData.Mt5;

IMt5CollectorReceiptReader reader = new LocalMt5CollectorReceiptReader();
var sourceDirectory = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
    "MetaQuotes", "Terminal", "Common", "Files", "MoneyWayAutomaticReadOnly");
var pins = new Dictionary<string, string>
{
    ["record-000000000001.json"] =
        "f3466a601a1723f5222984b279cdd9bd5e1cbe377e52569b0d4a462f166673a5"
};
var first = reader.Read(sourceDirectory, expectedRecordHashes: pins);
var next = reader.Read(sourceDirectory, first.Checkpoint, pins);
// Consume receipt diagnostics explicitly. NewObservations may include incomplete
// diagnostic acquisitions or shutdown metadata, never canonical candles.
```

There is no implicit default directory or hidden persistence in the reader. The caller
owns the checkpoint; [explicit durable storage](mt5-durable-receipt-checkpoint.md)
can retain it for idempotency between processes.
The port is an application-facing architectural contract, not an HTTP API.

## Integrity, discovery and receipt semantics

The adapter freezes a top-level filename inventory, sorts canonical record names
ordinally and processes their sequence order. Collector `pending-*.tmp` staging
files and unreferenced probes are not receipts. Unexpected record-like names
produce a sanitized diagnostic. Files are read only, with SHA256 computed from
the same bytes parsed. Optional externally retained record hash pins are checked;
the manifest's probe digest and predecessor digest are also checked. Hash links
are integrity evidence, not signatures or proof against a rewritten entire chain.

Strict .NET validation implements the existing collector/probe v1 wire contract:
no new payload schema and no production PowerShell invocation. It checks exact
company `OANDA Global Markets Limited`, server `OANDA_Global-Demo-1`, demo mode,
native `US100`, schema/version, bounded settings, allowed event names, native
raw/display agreement, sequence/run/poll relationships, sample counts, quality
claims, timeframe identities, bar roles and chronology. Duplicate JSON properties,
unknown fields, invalid readiness assertions and malformed/incomplete documents
fail safely. OHLC tokens are retained literally and inequalities use exact decimal
significands/exponents, with no floating-point tolerance or rounding.

Receipt statuses are separate from strategy results:

| Status            | Meaning                                                                                                     |
| ----------------- | ----------------------------------------------------------------------------------------------------------- |
| `Validated`       | Local wire/integrity checks passed; no canonical readiness implied.                                         |
| `Unresolved`      | Structurally valid diagnostic acquisition with incomplete, unstable, disconnected or invalid-OHLC evidence. |
| `DataUnavailable` | Missing/unreadable dependency, unsafe filesystem entry or technical bound.                                  |
| `Conflict`        | Hash/content, acquisition identity or chain inconsistency.                                                  |
| `Invalid`         | Unsupported or inconsistent payload.                                                                        |

An accepted observation has disposition `New` or `AlreadyReceived`. Invalid,
conflicting or inaccessible artifacts have `NotReceived`, no observation and are
not newly acknowledged. A later call can retry missing/incomplete publication.
Incomplete but structurally valid diagnostic acquisitions are recognized once per
caller-owned checkpoint;
that acknowledgment is not acceptance of usable trading data. Shutdown is retained
as metadata with no fabricated candles.

Receipt integrity, source identity, acknowledgment eligibility and complete native
sample observation are now [separate properties](mt5-diagnostic-event-receipts.md).
A verified disconnected `source_unavailable` no-sample event can be acknowledged
without changing its `Unresolved` acquisition status or filling any candles.
This exception does not make other unresolved samples CLI-eligible.

The returned checkpoint defensively copies immutable filename/hash/sequence/run/
poll/event identities. Identical files plus the same checkpoint produce identical
results. Reprocessing returns no new observations; changes under an acknowledged
filename conflict. There is no automatic exactly-once delivery across crashes or
concurrent callers. The [durable checkpoint store](mt5-durable-receipt-checkpoint.md)
now provides explicit receipt commits; consumer transaction handling remains
outside the receipt boundary. No database is introduced.

Directory scope is a digest of the normalized absolute local path (case-normalized
on Windows). It prevents accidental checkpoint reuse for another configured path;
it is **not** a globally authenticated terminal-installation identity. Run IDs are
scoped locally, not assumed globally unique. Replacing a directory requires keeping
its checkpoint or an explicit caller decision, not silently clearing history.

Missing predecessor files block dependent receipt even when an old identity remains
in the checkpoint; the adapter does not pretend unavailable bytes were validated
in this call. Duplicate acquisition run/poll identities conflict, with shutdown
allowed to reuse its final poll. Run restart and previous committed native head
consistency are checked. Explicitly linked sequence gaps retain an unresolved-cause
diagnostic; no bars, deletions or gap cause are invented. Disappeared files remain
in the checkpoint with unavailable diagnostics, not permanent provider deletions.

## Filesystem safety and technical limits

References must be exact sibling `record-NNNNNNNNNNNN.json` or
`probe-NNNNNNNNNNNN.json` names, preventing traversal, absolute paths and alternate
data streams. Reparse roots, ancestors and referenced leaves are rejected. Held
read handles use `FileShare.Read` and size/path checks around reading. This protects
against cooperating concurrent writers on Windows; it is not an adversarial
filesystem sandbox or a transactional snapshot of an actively changing directory.
No atomic whole-directory publication is assumed. New publications can be received
on the next call; source files are never renamed, deleted, repaired or overwritten.

Technical bounds, not strategy thresholds: 8,192 top-level entries, 1,024 discovered
records, 2 MiB per file, 64 MiB total loaded bytes, 4,096 checkpoint identities,
JSON depth 32 and 384 characters per numeric token. Exceeding bounds fails with
diagnostics rather than unbounded scanning. No retention policy is added.
Diagnostics expose fixed codes and safe canonical filenames, not raw exception
messages, arbitrary source descriptions, credentials or account identifiers.

## Temporal blockers retained

Native timestamps remain `Mt5NativeTimestamp(Raw, Display)`, not UTC instants.
Computer-derived GMT and server quote samples are retained with their source
meaning. Native OHLC data does not become `Candle` or `StrategyReplayContext`.
Position zero remains provisional; historical-preceding roles do not authenticate
provider closure or first availability. UTC opening, provider-confirmed closure
and historical availability remain null. `CanonicalReady` and
`UtcConversionAuthenticated` stay false, including for `Validated` receipts.

The batch retains unresolved UTC conversion, provider closure, historical
availability, non-atomic multi-timeframe acquisition and warmup/freshness policy.
The [server-time audit](mt5-server-time-policy-audit.md) is not replaced by a fixed
offset assumption. No strategy verdict, order, fill, risk, PnL or execution is produced.

## Authentic local verification — November 12, 2026

The actual files were available under the user's MT5 Common Files
`MoneyWayAutomaticReadOnly` directory. They were read without modification.

| File                       | Independently verified SHA256                                      |
| -------------------------- | ------------------------------------------------------------------ |
| `record-000000000001.json` | `f3466a601a1723f5222984b279cdd9bd5e1cbe377e52569b0d4a462f166673a5` |
| `record-000000000002.json` | `0f94c86a507b0d27554bc797eec21a049fa84b6cf01b8173bdc075e05fc42a0c` |
| `probe-000000000001.json`  | `aea3ce6dfaba643d43da00ea49f7d7c4f5dc5521f6ea18ebcc7aae32c6d182bd` |
| `probe-000000000002.json`  | `fcea585a4fb4d30a5eea25adc24b02a892764e70a52c86bda0ddd9ff164eee5a` |

The existing PowerShell collector validator independently passed both pairs.
A temporary .NET caller outside the repository invoked this adapter against the
real directory with record 1 and 2 hash pins. All **55** discovered records were
`Validated`; both pinned records matched, each with 16 bars per M1/M5/H1/H4.
Record 1 was `initial_snapshot`, sequence/poll 1/1; record 2 was `new_native_m1`,
sequence/poll 2/10, both `run-000000000001`, with the expected predecessor link.
Their captured native M1 heads were `2026.11.12 19:33:00` (raw `1794511980`) and
`2026.11.12 19:34:00` (raw `1794512040`). A second call with the returned checkpoint
reported **55 already received and zero new**. Every JSON input hashed before the
smoke execution retained its hash afterward. The temporary caller is not a new
production host and authentic payload bytes are not copied into the repository.

This is a bounded observation of real reception and initial/M1-triggered
acquisition, not proof of long-term continuity, reconnect handling in the terminal,
authenticated UTC, provider-confirmed closure or atomic multi-timeframe capture.

## Tests and next boundary

[Integration tests](../../tests/integration/MoneyWay.IntegrationTests/LocalMt5CollectorReceiptReaderTests.cs)
use explicitly [synthetic fixtures](../../tests/integration/MoneyWay.IntegrationTests/Mt5ReceiptSyntheticFixture.cs),
not authentic inputs. They exercise receipt, immutable content, retries, ordering,
restart, native precision/time semantics, unavailable samples, paths and reparse
rejection. Run the focused suite and existing MT5 regressions:

```powershell
dotnet test tests/integration/MoneyWay.IntegrationTests/MoneyWay.IntegrationTests.csproj --no-restore --filter FullyQualifiedName~LocalMt5CollectorReceiptReaderTests
& ./tests/tools/Mt5ReadOnlyCollector.Tests.ps1
& ./tests/tools/Mt5ReadOnlyProbe.Tests.ps1
& ./tests/tools/Mt5ProbeComparator.Tests.ps1
```

No manual API/Worker execution is required: neither is integrated.
[Explicit durable receipt storage and recovery](mt5-durable-receipt-checkpoint.md)
are now implemented, still outside the canonical engine.
Separately, source-backed UTC/closure/availability decisions are required before
any canonical current-data ingestion. Canonical current-data ingestion is **not
operational**.

## Native candle lifecycle and observed availability audit (2026-11-16)

The offline [lifecycle analyzer](../../src/backend/MoneyWay.Infrastructure/MarketData/Mt5/Mt5NativeLifecycleAudit.cs)
consumes `Mt5ReceiptBatch` from the existing validated receipt boundary. The
[one-shot command](../../src/backend/MoneyWay.Worker/Mt5LifecycleCommand.cs) calls
`LocalMt5CollectorReceiptReader.Read(source)` without a checkpoint, checkpoint
store, acknowledgment, terminal call or hosted service. It accepts no direct probe
JSON. Blocked receipts contribute diagnostics, never bar facts. This is a native
evidence diagnostic with no canonical replay or strategy integration.

### Fields, comparison and continuity

The original collector/probe v1 schema actually stores **OHLC, not volume**.
`volume_evidence=data_unavailable`; no collector/schema change was made. Source,
run, publication sequence, poll sequence, event, native raw/display timestamps,
series positions/roles, OHLC literals, sample completeness, source stability,
frame acquisition status/synchronization/head consistency, record predecessor and
probe hashes are available. Samples contain a bounded trailing window, not a
complete native price history. The authentic captures inspected here request 16
bars each for M1, M5, H1 and H4. Acquisition across frames remains non-atomic.

Candle identity inside one source-directory scope is native symbol + timeframe +
native raw open coordinate. The original display string is retained. Comparing
that coordinate across runs establishes matching observed native identities,
not continuous collection. First/last references include sequence, run, poll,
event, record SHA256 and probe SHA256. Positions, observation/revision/identical
comparison counts, active-then-historical facts and interruption flags are
separate. The existing wire parser's normalized sign/digits/arbitrary-precision
exponent representation also supplies exact numerical equality: `101.25`,
`101.2500` and `1.0125e2` compare equal, while differences below decimal/double
precision remain differences. Original literals survive in before/after details.
No tolerance or rounding is applied.

Only connected, stable, head-consistent, synchronized, error-free frames with
valid OHLC supply bar facts. A validated partial acquisition may describe its
usable frames/bars; its incompleteness is retained and it breaks continuity.
Empty/unusable frames are counted separately. Validated diagnostic
`SourceUnavailableWithoutSample` receipts remain evidence without price bars.
Other `source_unavailable` acquisitions retain their own validated quality.
Unavailable/blocked records, incomplete samples, shutdown, sequence/run changes
and regressed heads break continuity conservatively. Head advancement counts
require uninterrupted same-run observations; active-then-historical positions
can still be observed across an explicitly flagged interruption.

Non-period native coordinate differences are counted in adjacent sampled bars
and head advancements. Neither those differences nor local publication sequence
gaps establish missing market candles, a trading schedule or a collection-time
interval. Missing dependencies remain blocked. Duplicate receipts are excluded;
duplicate acquisition identities are already rejected by the reader. No gaps are
interpolated and separate runs are never assumed continuous.

### Command and report

Build the solution, then run from Git Bash in the repository root. This exact
invocation was executed successfully against the authentic directory:

```bash
dotnet ./src/backend/MoneyWay.Worker/bin/Debug/net10.0/MoneyWay.Worker.dll mt5-lifecycle --source "$(cygpath -m "$APPDATA")/MetaQuotes/Terminal/Common/Files/MoneyWayAutomaticReadOnly" --through-sequence 643 --details 8
```

`--source` is mandatory and absolute. Optional `--report` must be a new absolute
file outside Git, the source directory and reparse ancestors. Default output is
`%LOCALAPPDATA%/MoneyWay/audits/mt5-lifecycle-<guid>.json`, opened with `CreateNew`.
`--details` defaults to 16 and accepts 0–128. It bounds selected bars, selected
events and revisions per selected bar; all aggregate counts remain complete and
omitted counts are explicit. Selection prefers a representative from each frame,
then bars with more revisions. Stdout contains a concise count summary and report
path. There is no overwrite, automatic acknowledgment or durable receipt change.
Exit codes: 0 diagnostic completed, 2 invalid arguments/path, 3 blocked/empty
receipt inventory or inventory diagnostics, 4 report I/O failure. Exit 0 does not
mean canonical readiness.

`--through-sequence` is an optional positive local publication-sequence cutoff.
It is **not historical UTC T**. The analyzer filters before folding snapshots;
later validated observations cannot rewrite returned objects or facts for the
same validated prefix. The reader still inspects the bounded source inventory and
revalidates its integrity; later integrity conflicts can invalidate trust in an
earlier receipt. This does not make later price contents visible in an earlier
prefix. The diagnostic supplies no `ObservedAtUtc`, `AvailableAtUtc` or
`StrategyReplayContext`.

Report schema is `moneyway.mt5-native-candle-lifecycle`, version 1. Source identity,
directory scope, inspected/validated/blocked counts, event/evidence-kind/diagnostic
histograms, run boundary references, native coordinate coverage, lifecycle counts,
bounded provenance and omitted counts are included. The input manifest digest is
SHA256 of UTF-8 `filename:actualSha256:receiptStatus` lines ordered by local
sequence then ordinal filename, joined with LF without a final LF. It identifies
the inspected record inventory/validation result; each record transitively pins
its probe. It is not provider authentication or a full report retention protocol.

### Authentic findings

The explicit source was
`%APPDATA%/MetaQuotes/Terminal/Common/Files/MoneyWayAutomaticReadOnly`, with source
OANDA Global Markets Limited / `OANDA_Global-Demo-1` / demo `US100`, MT5 build 6246.
The fixed analyzed prefix is records 1–643: **643 validated receipts, 0 blocked**,
642 hash-verified probe dependencies and 1,027 distinct sampled native bars.
Validated includes structurally valid unresolved acquisition evidence.

| Timeframe | Distinct bars | Only active head | Active then historical | Revised bars | Identical across all sampled observations | Single observation | Active-to-historical revisions | Historical-to-historical revisions |
| --------- | ------------: | ---------------: | ---------------------: | -----------: | ----------------------------------------: | -----------------: | -----------------------------: | ---------------------------------: |
| M1        |           723 |                6 |                    623 |          624 |                                        89 |                 10 |                            623 |                                  0 |
| M5        |           213 |                4 |                    126 |          130 |                                        83 |                  0 |                            126 |                                  0 |
| H1        |            62 |                2 |                     13 |           15 |                                        47 |                  0 |                             12 |                                  0 |
| H4        |            29 |                1 |                      6 |            7 |                                        22 |                  0 |                              5 |                                  0 |

Native open-coordinate coverage, without UTC conversion or a continuity claim:
M1 `2026.11.12 19:18:00`–`2026.11.16 21:06:00`; M5
`2026.11.12 18:15:00`–`2026.11.16 21:05:00`; H1
`2026.11.12 04:00:00`–`2026.11.16 21:00:00`; H4
`2026.11.10 04:00:00`–`2026.11.16 20:00:00`.

Events: 2 initial snapshots, 627 new-native-M1 events, 4 source recoveries,
9 source-unavailable events and 1 shutdown. Evidence kinds: 635 acquisition
snapshots, 7 valid unavailable-without-sample diagnostics and 1 shutdown.
Nine acquisitions have incomplete-sample/M1-unusable diagnostics; seven also have
unavailable/disconnected acquisition diagnostics. Two runs are observed:
`run-000000000001` (records 1–216, ending in shutdown) and
`run-000000000217` (217–643). No linked publication-sequence gap or blocked
dependency was found in this prefix. M1/M5 have one non-period head advancement
each; H1/H4 have 28/147 non-period adjacent-coordinate observations respectively.
These are repeated sampled coordinate differences, not counts of missing bars.

For example, M1 native `2026.11.16 19:10:00`, raw `1794856200`, is active in
record 525, remains active at recovery 527 across an interruption, and is at
position 1 in record 528. Close changes exactly from
`27441.7999999999992725` to `27439.0999999999985448`, then
`27438.2000000000007276`. The 527→528 change also raises High from
`27444.2999999999992724` to `27446.2000000000007276`.
The report retains all before/after OHLC and record/probe hashes. This is
active-bar evolution and subsequent observed historical position. It is not an
observed historical-to-historical correction or a provider closure guarantee.

The final report is external:
`%LOCALAPPDATA%/MoneyWay/audits/mt5-lifecycle-260286bcdd214818a8930dc54e97774c.json`,
122,940 bytes, SHA256
`e725e81781f8ca4cb23281e91199ff9faf8b148b040a440d9ff4321fc1a01d08`.
Its input manifest digest is
`a84bf6bb39f87128a14d4e6937197097e819bec6c636e39687f30850fa20e3fb`.
The last record 643 SHA256 is
`984a8a26ca1f93182eec60e3a643e432494294b08a3a4b7319c2305608917f26`;
its probe SHA256 is
`483b32c975860b8a743f7e98c877c794d24b5830bf7b338a309a35e06b3c95fc`.

An independent read-only raw-file smoke check, retained outside Git with the
report working artifacts, rechecked all 642 probe hashes and matched the four
frames' bar/revised/stable/active-then-historical and revision-category totals.
It compared literal prices only after checking the actual source's uniform
positive fixed-16-decimal format; it did not parse prices through floating point.
All 1,283 original files pinned before inspection remained byte-identical. The
collector was active and appended evidence during inspection; record 643 and its
probe were validated/pinned by the report rather than claimed as part of that
earlier hash inventory. `collector.lock` was held by the running collector and
was not hashed or modified. The existing
`%LOCALAPPDATA%/MoneyWay/mt5-receipt-observation/checkpoint.json` retained its
before/after hash; no checkpoint store or acknowledgment was invoked.

### Temporal conclusions and validation

Observed head supersession, historical position and identical sampled content
are supported. Post-supersession stability helps measure the observed revision
profile and detect later sampled conflicts. It supplies no promise that an
unobserved revision cannot occur. The absence of historical-to-historical
changes in this bounded dataset is not proof of immutable finality.
`provider_confirmed_closed`, `open_time_utc` and
`historical_available_at_utc` remain null; closure and availability are
`unresolved`. First collector observation establishes a local evidence reference,
not broker publication time or availability to a historical strategy decision.

The [canonical replay contract](../decisions/0004-support-observable-market-data-resolution-in-canonical-replay.md)
keeps closed canonical candles at or before `AsOfUtc`, immutable synchronized
frames and provider/symbol-bound chronological observations. This diagnostic
does not supply the missing authenticated native-to-UTC mapping, provider
finalization/availability evidence, warmup/freshness policy or atomic capture.
The [UTC capability result](mt5-server-time-policy-audit.md) remains
`REQUIRE_ENVIRONMENT_PREREQUISITE`. No usable authenticated UTC reference or NTS
experiment was established by this feature. All three flags remain false:
`canonical_utc_conversion_authorized`, `utc_conversion_authenticated`,
`canonical_ready`.

Full .NET build passed with zero warnings/errors. The
[focused lifecycle suite](../../tests/integration/MoneyWay.IntegrationTests/Mt5NativeLifecycleTests.cs)
passed 31 cases; existing receipt/checkpoint/observation suites passed 184;
canonical application visibility/prefix suites passed 15, domain multi-timeframe
replay passed 7 and canonical replay/backtest boundary scenarios passed 4.
Total: **241 passed, 0 failed, 0 skipped**. Focused cases include missing/corrupt
dependencies, invalid source/chain, duplicate evidence, partial/unusable frames,
recovery/shutdown/runs, coordinate/sequence gaps, head regression, precise
sub-decimal revisions, immutable prefix/results, source/checkpoint preservation,
bounded output and no overwrite. Markdown/local links, C# whitespace formatting,
report provenance and `git diff --check` are checked before publication.

The single next smallest feature remains a separately authorized supported NTS
client environment prerequisite, followed by a bounded authenticated-reference
experiment. It advances the independent UTC blocker without treating observed
bar stability as a new provider finalization rule.

## Causal availability within a validated receipt prefix

Implemented from clean, synchronized `main` at
`ef9ce2d1685600643e7d269250ab78fc66514618`. This section adds a diagnostic
precursor, not a canonical replay adapter. The earlier lifecycle findings retain
their original usable-frame scope.

### Boundary and integrity contract

[`Mt5ReceiptPrefixBoundary` and `ValidatedMt5ReceiptPrefix`](../../src/backend/MoneyWay.Application/MarketData/Receipt/ValidatedMt5ReceiptPrefix.cs)
bind an explicit directory scope to a terminal publication sequence **and its
exact record SHA256**. The
[`LocalMt5CollectorReceiptReader.ReadPrefix`](../../src/backend/MoneyWay.Infrastructure/MarketData/Mt5/LocalMt5CollectorReceiptReader.cs)
reuses record/probe validation, source identity, predecessor hashes, exact native
wire models, read handles and existing size limits. Disjoint decimal filename
ranges exclude later canonical record names before opening, validating, counting
against limits or checking acquisition aliases. A future corrupt file or duplicate
poll identity therefore cannot invalidate an earlier prefix.

The collector recovers its publication counter from the directory, across runs;
`poll_sequence` restarts within each run. Its locally hash-verified lineage
also crosses runs. This is local integrity checking, not broker authentication.
Numeric publication gaps can result from reserved but unpublished sequences:
they are retained as diagnostics, not reconstructed. Selection requires origin
record 1 and a single complete predecessor chain containing every selected
record, ending at the pinned hash. Missing dependencies, invalid receipts,
duplicate acquisitions or competing lineage reject the entire selection.
Sequence alone is not the evidence identity: directory scope, run, poll, record
and probe hashes remain attached.

Sequence 0 explicitly selects an empty prefix from an accessible directory,
without claiming validated source identity. An inaccessible source and an invalid
prefix remain separate failure results. The selected records and nested
collections are copied into immutable memory; later source tampering cannot
change that projection. A new read must validate the pinned evidence again.
The evidence manifest hashes LF-joined, sequence-ordered
`record-file:record-sha256:probe-file:probe-sha256` lines, without a final LF.
It is an integrity digest, not an authenticated UTC reference.

### Observation projection and limits

[`Mt5CausalAvailabilityAudit`](../../src/backend/MoneyWay.Infrastructure/MarketData/Mt5/Mt5CausalAvailabilityAudit.cs)
folds only the validated prefix, using the existing
[`Mt5NativeLifecycleAudit`](../../src/backend/MoneyWay.Infrastructure/MarketData/Mt5/Mt5NativeLifecycleAudit.cs)
state/revision logic and arbitrary-precision exact numeric comparison. First and
latest raw OHLC literals, native coordinates, source positions, revisions, run,
receipt/probe references and acquisition quality remain separate. Later revisions,
historical positions, recovery and new runs cannot backfill an earlier prefix.
Presentation ordering by native coordinate is not publication ordering.

Unlike the original retrospective usable-frame view, this projection also retains
explicitly observed raw bars from diagnostic/incomplete or unstable frames, with
their quality flags and invalid-OHLC indication. Presence means
`observed_in_validated_receipt_prefix`, not usable strategy evidence. Valid
unavailable-without-sample receipts and shutdowns produce diagnostics, not candles.
Silence establishes neither a market closure nor availability during gaps.

M1, M5, H1 and H4 remain independent native observations. Copy start/end elapsed
microseconds and frame acquisition results are preserved; a shared probe does not
prove atomic sampling. Position 0 is current and potentially incomplete under the
[official CopyRates contract](https://www.mql5.com/en/docs/series/copyrates).
A subsequent historical position is another observation, not provider-finalized
closure. Volume is absent. Capture order, local publication order, later inspection
and actual historical UTC availability are distinct.

The reusable projection contains all prefix bars; JSON defaults to 16 selected
bars/acquisitions and bounded revision details, with explicit omitted counts.
`--details` accepts 0–128; `--timeframe` and `--native-open` optionally request one
exact native observation. Schema `moneyway.mt5-causal-receipt-prefix-availability`,
version 1, distinguishes validated integrity, context-specific source-observation
causality and unresolved temporal guarantees. These are diagnostic assessments,
not strategy-rule or verdict conversions.

### Authentic validation

The authentic OANDA demo US100 directory remained accessible and had advanced
beyond record 643. The explicit boundary stayed at 643 with SHA256
`984a8a26ca1f93182eec60e3a643e432494294b08a3a4b7319c2305608917f26`.
The CLI validated **643 records and 642 probe dependencies** across
`run-000000000001` (1–216) and `run-000000000217` (217–643).

| Timeframe | Raw causal observations: distinct coordinates | Original usable-frame lifecycle | Additional diagnostic coordinates |
| --------- | --------------------------------------------: | ------------------------------: | --------------------------------: |
| M1        |                                           739 |                             723 |                                16 |
| M5        |                                           229 |                             213 |                                16 |
| H1        |                                            64 |                              62 |                                 2 |
| H4        |                                            29 |                              29 |                                 0 |
| Total     |                                         1,061 |                           1,027 |                                34 |

An independent raw JSON coordinate-set comparison reproduced both columns.
The 34 additional coordinates are observations in frames excluded by the existing
lifecycle quality predicate; they do not upgrade acquisition quality. There were
2,540 active-head observations and 38,100 historical-position observations,
**zero historical-to-historical revisions**, nine source-unavailable events,
seven unavailable-without-sample diagnostic receipts and one shutdown. Nine
acquisitions carried incomplete/M1-unusable diagnostics. Authentic changes remain
distinct from deliberately injected synthetic revisions in tests.

External validation artifacts are under
`%LOCALAPPDATA%/MoneyWay/audits/mt5-causal-validation-a36f1719779845a2b16a5c2339ae54ce/`.
`authentic-643.json` is 84,487 bytes, SHA256
`1ba8a1bab9ee476403f43e9a833a964f322fe63752840fbca77e8d29ff9ceea2`;
its evidence manifest is
`7360bd85d817b673ed98a7023139e4c9392f056d741731f1ee80dbda06eb05f0`.
Copies of authentic bytes in one external directory established two append tests:

| Pinned prefix | Later records added through | Identical before/after report SHA256                               |
| ------------: | --------------------------: | ------------------------------------------------------------------ |
|           100 |                         217 | `4705edf60aaaae8b2fab51248c63f16a0081a8ed0af9bd0841c7ec817416635c` |
|           217 |                         643 | `b8a930b53b3181e648b13162a24d2b5d8a223b8b27edb995f186f4b104bc05a2` |

These reports used 128 details; whole-report byte hashes, including provenance
and diagnostics, matched before and after adding future evidence. All copied
record/probe hashes matched originals. All 1,286 initially pinned original
record/probe/checkpoint files remained unchanged. The collector lock was neither
read as evidence nor modified; no receipt acknowledgment or checkpoint advance
was invoked. Existing source growth was not controlled by this command.

### On-demand command and verification

From repository root in Git Bash, after building, the tested invocation is:

```bash
dotnet ./src/backend/MoneyWay.Worker/bin/Debug/net10.0/MoneyWay.Worker.dll mt5-causal-availability \
  --source "$(cygpath -m "$APPDATA")/MetaQuotes/Terminal/Common/Files/MoneyWayAutomaticReadOnly" \
  --through-sequence 643 \
  --through-sha256 984a8a26ca1f93182eec60e3a643e432494294b08a3a4b7319c2305608917f26 \
  --details 8
```

The Worker exits before host construction. Default reports use a new external
`%LOCALAPPDATA%/MoneyWay/audits/mt5-causal-availability-<id>.json`; an explicit
`--report` must be an absolute new path outside Git and the source directory.
Publication is create-only; existing reports are not overwritten. Exit codes:
0 valid prefix (including explicit empty), 2 arguments/unsafe path, 3 invalid or
unavailable prefix, 4 report I/O unavailable.

The [new synthetic integration suite](../../tests/integration/MoneyWay.IntegrationTests/Mt5CausalAvailabilityTests.cs)
passed 41 cases, including future corruption/aliases and more future files than
the reader directory limit, sparse boundaries, exact revisions, frozen caller
collections, quality diagnostics, independent frames, failure paths and source/
checkpoint preservation. The broader MT5 integration selection passed **256**
cases including these 41. Existing domain replay tests passed **19**, and
application strategy-context tests passed **44**: **319 passed, 0 failed,
0 skipped** across these non-overlapping selections. Full .NET build passed with
zero warnings/errors. C# whitespace, Markdown formatting, local links and
`git diff --check` are checked before publication.

### Remaining bridge to canonical replay

No `CandleSeries`, `AsOfUtc`, `StrategyReplayContext`, strategy verdict or order
is produced. Source-observation causality supplies no authenticated UTC coordinate.
Historical UTC availability, provider candle closure and multi-timeframe atomicity
remain `unresolved`. The Windows/WSL clock continuity blocker remains
`BLOCKED_CLOCK_CONTINUITY_UNPROVABLE`; already verified Linux NTS authentication
is unchanged. Preserve:

```text
selection_interval_propagation = unresolved
overall_utc_uncertainty = unresolved
windows_clock_authenticated = false
mt5_native_utc_authenticated = false
canonical_utc_conversion_authorized = false
utc_conversion_authenticated = false
canonical_ready = false
```

The smallest next feature is a separately scoped, fail-closed contract for the
evidence required to map a native source observation into canonical UTC
availability: provider identity, native timestamp semantics/DST validity,
authenticated observation-time bounds and clock continuity, with provenance and
negative tests. Until independent evidence satisfies that contract, conversion
must remain unavailable. Provider closure and freshness/warmup policy also need
their own supported evidence before canonical ingestion; later native bars alone
cannot supply those guarantees.

## Temporal admission of a specific prefix observation

The [temporal evidence admission contract](mt5-server-time-policy-audit.md#mt5-temporal-evidence-admission-contract)
is implemented in
[`Mt5TemporalEvidenceAdmission`](../../src/backend/MoneyWay.Application/MarketData/Receipt/Mt5TemporalEvidenceAdmission.cs)
at the Application receipt boundary. It consumes an already validated immutable
prefix and an exact record/timeframe/native-coordinate query. It does not add a
new reader, Worker command, background service or canonical adapter.

Each assessment binds a particular receipt's exact OHLC and position, not a
candle's most recent value across later receipts. Submitted claims must match
source, directory, terminal boundary/hash, manifest, run/poll/receipt,
probe/hash and the native candle snapshot. Missing/future receipts cannot
contribute to the selected prefix. A later OHLC revision cannot change the
earlier assessment. The original reader/lifecycle projection and canonical
future-data guards remain unchanged.

Native acquisition completeness is checked independently from temporal evidence.
Incomplete/unstable captures remain unavailable, and valid diagnostic receipts
without samples cannot become candles. Historical position is not closure;
position zero remains potentially incomplete. The policy exposes neither a
converted native timestamp nor a conservative UTC availability value while the
trusted attestation verifier is absent. Fully populated untrusted claims,
plausible issuer labels and matching local hashes remain insufficient.

### Authentic denial and preservation

A standalone external .NET validation harness reused `ReadPrefix`,
`ValidatedMt5ReceiptPrefix`, `Mt5CausalAvailabilityAudit` and the new policy against
the authentic source directory. It pinned the same sequence 643 and SHA256
`984a8a26ca1f93182eec60e3a643e432494294b08a3a4b7319c2305608917f26`;
it did not extend the boundary when later files were present.

Results: **643 validated receipts, 642 probes, two runs, 1,061 native coordinates**
(M1 739, M5 229, H1 64, H4 29). Each coordinate was queried at its last observed
receipt within that prefix. **All 1,061 assessments were `DataUnavailable`, with
zero admissions and no conservative UTC bound**: no independent attestation was
supplied and no trusted verifier exists. Forty-three queried latest snapshots
also carried incomplete/unstable-acquisition diagnostics. This is a different
count from the 34 additional coordinate identities in diagnostic frames above:
the policy checks completeness of the entire queried acquisition, including
snapshots of coordinates also seen in earlier usable acquisitions.

The seven valid unavailable-without-sample receipts were queried separately and
produced no candle identities. Existing nine source-unavailable events and
quality diagnostics remain represented; receipt validity is not equated with
market-data availability. Provider closure, historical UTC availability,
native UTC mapping and multi-timeframe atomicity remain `unresolved`.

The explicitly supplied diagnostic cutoff was `2026-11-17T00:00:00Z`; it was not a
host-clock reading, authenticated event time or native timestamp conversion.
No assertion is made that any native observation was historically available by
that cutoff. The missing-attestation denial is independent of this chosen cutoff.

External artifacts:
`%LOCALAPPDATA%/MoneyWay/audits/mt5-temporal-admission-a8d7f85512e849b2b4434812460c0d3e/`.
The retained `authentic-admission-643.json` report has SHA256
`803bdf18ed45d272f222e10a962f1176ce3c12e28b46003e0af345766b3a8995`.
Its prefix manifest remains
`7360bd85d817b673ed98a7023139e4c9392f056d741731f1ee80dbda06eb05f0`.
All **1,286** selected original record/probe/checkpoint files matched their
before/after SHA256 pins. No acknowledgment, collector/clock changes or source
mutation occurred. Harness/report/preservation artifacts remain outside Git.

### Validation and remaining evidence

The [focused synthetic suite](../../tests/integration/MoneyWay.IntegrationTests/Mt5TemporalEvidenceAdmissionTests.cs)
tests exact source/probe/receipt/boundary/candle matching, missing proofs, payload
tampering, recomputed-hash forgery, inclusive interval arithmetic, future receipts,
revisions/runs, retrospective claims, incomplete/diagnostic acquisitions,
independent timeframes, DST/closure/atomicity limitations, determinism and
source/checkpoint preservation. Synthetic references are not authentic attestations;
there is no positive production admission path. See the temporal contract for the
single next evidence-acquisition action and the unchanged UTC/readiness flags.

Final validation passed: full .NET build with **0 warnings/errors**; **292 MT5
integration cases**, including **36 new admission cases** and the existing
receipt/lifecycle/causal-prefix regressions; **19 domain replay** cases; and
**61 application context/canonical cursor/backtest prerequisite/high-resolution
regression cases**. Total across non-overlapping selections: **372 passed,
0 failed, 0 skipped**. C# whitespace verification, Markdown formatting, local links
and `git diff --check` are verified before publication. Repeating the authentic
assessment with the final build produced `authentic-admission-643-final.json`
with the same report SHA256 and another successful 1,286-file preservation check.

## RFC 3161 witness for receipt/probe 643

This diagnostic starts from `9a90c42ff0516c066a22a67d550080a72a36f28f`, clean
and synchronized. The [RFC 3161 trust and uncertainty contract](mt5-server-time-policy-audit.md#independent-rfc-3161-digest-witness)
defines the reviewed endpoint, root/policy profile, verification methods and
limits. No existing temporal admission, replay, strategy, collector or checkpoint
contract changes.

### Authentic subject and single external request

The existing reader validated the pinned 643-record prefix, including its
predecessor/probe dependencies and source OANDA Global Markets Limited /
`OANDA_Global-Demo-1` / demo `US100`. It did not select a moving latest record.
The selected pair is:

| Identity                          | Value                                                              |
| --------------------------------- | ------------------------------------------------------------------ |
| Terminal and selected receipt     | `record-000000000643.json`, sequence 643                           |
| Receipt SHA256                    | `984a8a26ca1f93182eec60e3a643e432494294b08a3a4b7319c2305608917f26` |
| Run / poll                        | `run-000000000217` / 5237                                          |
| Probe                             | `probe-000000000643.json`                                          |
| Probe SHA256                      | `483b32c975860b8a743f7e98c877c794d24b5830bf7b338a309a35e06b3c95fc` |
| Prefix manifest                   | `7360bd85d817b673ed98a7023139e4c9392f056d741731f1ee80dbda06eb05f0` |
| Timestamp subject manifest SHA256 | `d20b5f2fe16afd0f84f790e89176274ab1f5672827b2aadc1126ef7270c55e67` |

Exactly **one** real timestamp POST was sent to
`http://timestamp.digicert.com/`, with a 20-second total deadline and 128 KiB
response cap. The request carried only the manifest digest and RFC protocol
fields, not the manifest, OHLC or private paths. HTTP 200 returned
`application/timestamp-reply`, **6,024 response bytes**. Local Stopwatch counters
retain validation/request/response order but are not UTC evidence. There was no
timestamp retry. Later runs were offline against the original request/response.

| Retained protocol artifact | SHA256                                                             |
| -------------------------- | ------------------------------------------------------------------ |
| Exact `request.tsq` DER    | `24a6a72ad726e2652343fd4c00188e72c28a45b0135d96545270f4a5639374bc` |
| Exact `response.tsr` DER   | `ec66c7d6eaac6df70e54f71617ee7f366f75f6fc6fd8b2864dc08d7cdb5c3f56` |

The framework verified response status, version 1, SHA256 algorithm and imprint,
the original fresh nonce, CMS signature, ESS certificate binding, critical
timestamping EKU and signer validity. The signer is
`DigiCert SHA256 RSA4096 Timestamp Responder 2026 1`, SHA256
`2da09da7f4131f9fe72db6c5e6e9c9656755af043f1ea742cc0d2120e141ebfc`.
Its issuer is `DigiCert Trusted G4 TimeStamping RSA4096 SHA256 2025 CA1`, whose
path ends at the explicitly pinned DigiCert Trusted Root G4. Policy
`2.16.840.1.114412.7.1` matches the reviewed diagnostic profile.

### Independent revocation evidence and offline reproduction

The first capture reported platform chain/revocation success but **not complete
archived trust**, because a cache result does not retain its CRL/OCSP proof.
Two bounded, separate CRL GETs then obtained the signed objects named by the
certificates. These were not additional timestamp requests:

| CRL          | Issuer                | thisUpdate / nextUpdate                     | SHA256                                                             |
| ------------ | --------------------- | ------------------------------------------- | ------------------------------------------------------------------ |
| `signer.crl` | Timestamping 2025 CA1 | 2026-11-11 16:40:26Z / 2026-12-02 16:40:26Z | `41e687c3f7c0316762c0933d2475e7b5256e478042e87592d1fcfe926342f244` |
| `issuer.crl` | Trusted Root G4       | 2026-11-13 17:42:35Z / 2026-12-04 17:42:35Z | `057cf252d73ef58e8188da588da4eccc7e7aa2b7708b9455da6e7b42c8c1c594` |

Sources were the certificate-declared paths under `http://crl3.digicert.com/`:
`DigiCertTrustedG4TimeStampingRSA4096SHA2562025CA1.crl` and
`DigiCertTrustedRootG4.crl`. HTTP origin alone is not trusted; signatures, issuer
binding and validity were checked from the retained objects.

Independent OpenSSL `ts -verify`, with the original request and the signed
`genTime` as the verification epoch, returned **Verification: OK**. Offline
certificate verification with both archived CRLs, `-crl_check_all`, timestamping
purpose, pinned CA file and `-attime 1794925826` also returned **OK**. The command's
optional archived-verification path reproduces that result with Git for Windows
OpenSSL **3.2.4**, executable SHA256
`e7c10875d990b320a6000653b3a8c12f5aa06442c1937a246d2daeb342b7c9c5`.
No new OpenSSL installation, global configuration or trust-store modification.

`CompleteTrustValidation = true` in the later offline report means that the
cryptographic/profile/pinned-chain and archived revocation checks succeeded for
this external witness at its signed time. It does not assert permanent future
certificate status, rigorous UTC uncertainty, independent witnessing of local
source publication or canonical readiness. Earlier incomplete reports remain
untouched rather than silently being upgraded.

The signed time is **`2026-11-17T14:30:26Z`**, original text
`20261117143026Z`, zero fractional-second digits. `ordering = false`.
**Accuracy is absent**, with all accuracy components null. No acceptable numerical
policy bound was established, so `tsa_utc_uncertainty = unresolved` and
`AuthorizedUtcInterval = null`. This authentic token does not backdate the older
receipt/probe or prove when any underlying candle originally became available.
`Mt5TemporalEvidenceAdmission` still denies admission.

### Retention and command

Artifacts are outside Git under
`%LOCALAPPDATA%/MoneyWay/audits/mt5-rfc3161-466bd98cf360449c96e7b93f129315e7/`.
`witness/` retains the single real response. Subsequent `witness-offline-*`
directories retain independent reruns, certificates, archived CRLs, verifier
arguments/results, exact subject/request/response bytes and SHA256 inventories.
`independent/` retains manual cross-verification and CRL retrieval evidence.
`provider-review-v2.json` records official provenance and the direct CPS PDF
archival blocker. No private key material was retained.

Reports use create-only publication into a new directory outside Git/source;
published files are marked read-only and pinned by hashes. These are operational
immutability/integrity controls, not WORM storage or authenticated filesystem
timestamps. Existing evidence is never overwritten. All **1,286** pinned original
record/probe/checkpoint files retained their SHA256 values.

The [Worker command](../../src/backend/MoneyWay.Worker/Mt5TimestampWitnessCommand.cs)
requires explicit source, prefix, selected pair hashes, endpoint, request deadline,
root DER and a new output directory. `--verify-bundle` performs no timestamp POST;
offline mode also disables platform downloads. `--crl-directory` consumes the
retained `signer.crl` and `issuer.crl` files. It does not download CRLs automatically.
Exit codes are 0 for cryptographically verified request-linked response, 2 for
invalid arguments/profile/subject, 3 for unavailable/invalid prefix or response,
and 4 for evidence I/O. **Exit 0 alone is not complete trust or temporal admission.**

Git Bash reproduction from repository root, using a new output name, is:

```bash
base="$(cygpath -m "$LOCALAPPDATA")/MoneyWay/audits/mt5-rfc3161-466bd98cf360449c96e7b93f129315e7"
dotnet ./src/backend/MoneyWay.Worker/bin/Debug/net10.0/MoneyWay.Worker.dll mt5-timestamp-witness \
  --source "$(cygpath -m "$APPDATA")/MetaQuotes/Terminal/Common/Files/MoneyWayAutomaticReadOnly" \
  --through-sequence 643 \
  --through-sha256 984a8a26ca1f93182eec60e3a643e432494294b08a3a4b7319c2305608917f26 \
  --record record-000000000643.json \
  --record-sha256 984a8a26ca1f93182eec60e3a643e432494294b08a3a4b7319c2305608917f26 \
  --probe-sha256 483b32c975860b8a743f7e98c877c794d24b5830bf7b338a309a35e06b3c95fc \
  --tsa http://timestamp.digicert.com/ --timeout-seconds 20 \
  --trust-root "$base/DigiCertTrustedRootG4.crt" \
  --verify-bundle "$base/witness" --crl-directory "$base/independent" \
  --revocation-mode offline --output "$base/recheck-$RANDOM-$RANDOM"
```

The actual diagnostic has already used its one authorized external request.
Omitting `--verify-bundle` would create a new POST and requires a new authorized
execution. No MT5 session or Worker background service is needed for verification.

### Offline binding to one native candle

Add `--timeframe M1 --native-open-raw 1794863100` to the offline invocation
above to select the historical-position M1 observation in receipt 643. Use a
new output directory outside the source, original bundle, CRL directory and Git.
Both selector options are required together. Binding requires `--verify-bundle`
and offline revocation mode.

The Worker reads the complete pinned predecessor chain starting at sequence 1
and validates the selected receipt/probe bytes. It reconstructs the timestamp
manifest V1 and compares it byte for byte with the original manifest. The
selected timeframe and raw native opening must identify a candle in that
exact pair. The report preserves the source, scope and cutoff, manifest
hashes, receipt/run/poll and probe, native opening and position, and original
OHLC literals. Later records and revisions are beyond the pinned cut.

`observation-binding.json` reports the local observation/manifest binding,
request association, signature, policy, pinned certificate path and archived
revocation separately. Verification uses the original request and response
DER. The pinned path uses retained token certificates at signed `genTime`.
Archived CRLs are checked independently of the platform revocation cache.
The code reads no prior verification summary or inventory, and it performs
no network requests. Exit 0 in binding mode means the request-linked signature
and protocol profile passed. Path and archived revocation outcomes have their
own fields.

Signed time and any signed accuracy are retained as witness metadata. The
authorized UTC interval and conservative availability remain null. Provider
authenticity, publication, native UTC mapping, candle finality and historical
UTC availability remain unresolved. Both current and historical positions
are diagnostic. Temporal admission, canonical readiness, canonical admission
and operational signals remain disabled.

The `witness_emission` section reports quantitative verification separately.
The public command currently reports `quantitative_profile_not_approved`.
Integration tests exercise a synthetic profile pinned to a signer, root,
policy OID and inclusive validity window. Positive results require valid
signed accuracy within the profile maximum and archived revocation checks
covering the interval. The applied bound is the profile maximum. The lower
and upper endpoints enclose the original signed `genTime` at 100 ns
resolution. The report records the applied bound and its profile provenance.
The interval concerns TSA emission only. Acquisition, publication, candle
finality and historical availability still require their own evidence.

The [synthetic suite](../../tests/integration/MoneyWay.IntegrationTests/Mt5TimestampWitnessTests.cs)
uses generated certificates/tokens/CRLs for signature, nonce, imprint, ESS, EKU,
expiry, policy, accuracy, revoked/stale/future/tampered CRL, transport and retention
failure paths. These fixtures are not authentic DigiCert evidence. The real token
and the archived CRLs were verified separately. The single next evidence action
and all unchanged UTC/readiness flags are defined in the linked temporal contract.

The final reproducible result is `witness-offline-published/verification.json`,
SHA256 `f9809dc0f9d85d8cacb0171ef58b96f95dcfa4820e3874d3c3563b9a77abdb19`.
Its `artifacts.json` inventory SHA256 is
`967c942e0354254de46eff19bb13f2bcfc2afdb91c2095d37a7ab36d64d4ca77`.
The original capture inventory remains
`0d07f337dd1f15933f8aa4f8ed59f0338770e0e254ee3530a21eeb9eb3d85526`.
Both inventories were checked against every listed artifact's bytes/hash, and
all 1,286 source/checkpoint pins were rechecked after offline reproduction.

Full .NET build passed with **0 warnings/errors**. The focused witness suite
passed **40** tests; the broader non-overlapping selections passed **332 MT5
integration tests** (including those 40, receipt/lifecycle/causal-prefix/admission
regressions), **19 domain replay tests** and **61 application context/canonical
cursor/backtest regression tests**: **412 passed, 0 failed, 0 skipped**. The focused
40 were also rerun successfully against the final build. Markdown/C# formatting,
local links, evidence inventories and `git diff --check` are verified before
publication. No genuine TSA request was repeated during testing.

## First-historical observation freeze within a pinned prefix

The existing [causal projection](../../src/backend/MoneyWay.Infrastructure/MarketData/Mt5/Mt5CausalAvailabilityAudit.cs)
now exposes `FindHistoricalFreeze(timeframe, nativeOpen)` and an optional
`--view first-historical` on the existing `mt5-causal-availability` command.
The default `observations` view and retrospective lifecycle report retain their
contracts. There is no second reader or independent lifecycle reconstruction:
the existing [lifecycle fold](../../src/backend/MoneyWay.Infrastructure/MarketData/Mt5/Mt5NativeLifecycleAudit.cs)
accumulates the additional immutable observation points during its prefix-only
traversal. This is a diagnostic native candidate, not canonical `CandleSeries`.

### Identity, ordering and quality

The report envelope binds every candidate to source identity, directory scope,
terminal sequence/hash and prefix evidence manifest. Within that validated
scope/source, the existing identity is `(timeframe, native opening coordinate)`.
It is not globally unique. Runs are local acquisition provenance, not a new
instrument identity: the existing fold can join the same coordinate across runs
only within this single validated source/scope and complete predecessor chain.
Each observation retains its own run, publication/poll sequence, original series
position, receipt/probe names and SHA256 values. Run changes, source interruptions
and publication gaps remain visible; no intervening bars or continuous coverage
are fabricated. Conflicting source, duplicate acquisition, ambiguous coordinates,
missing probes and unverifiable chains reject the whole prefix before folding.
An invalid prefix has no candidates, rather than an arbitrarily selected winner.

`Mt5HistoricalFreeze` distinguishes:

- `FirstActive`: earliest captured position-zero point, if present.
- `FirstHistorical`: earliest raw historical-position point, including its
  original insufficient quality when applicable.
- `FirstUsableHistorical`: earliest historical-position point meeting existing
  capture quality; its exact original OHLC literals and provenance are frozen.
  It may equal `FirstHistorical`, be later, or remain absent.
- `HistoricalObservations`, `UsableObservations` and
  `LimitedQualityObservations`: counts over captured points, not interpolated bars.
- `LaterHistoricalRevisions`: exact OHLC changes between successive historical
  versions after a candidate was frozen. An intervening revisit to position zero
  is not itself a historical correction. The existing bounded revision list and
  adjacent historical-to-historical count remain separate lifecycle diagnostics.

Usability requires the existing `CompleteNativeSampleObserved` contract **and**
the existing usable-frame predicate **and** valid OHLC. This includes validated
capture status, complete/stable acquisition, M1 usability, passed probe gate,
connectivity before/after, consistent frame head, zero copy error, synchronized
series and valid frame OHLC. The point retains receipt status, completeness,
frame usability and OHLC validity. `ObservationAcquisitions` supplies the existing
acquisition metadata for the displayed first points, including per-frame copy
intervals and diagnostics. This conservatively reuses existing quality contracts;
it does not weaken temporal admission or redefine the older retrospective audit's
usable-frame-only filtering.

A later improvement cannot change the earlier point's quality or provenance.
An unusable first historical point stays unusable; a later usable point freezes
at its own actual receipt. Later historical revisions, even insufficient-quality
ones, remain diagnostic changes and cannot overwrite frozen OHLC. Price equality
uses the existing exact numeric comparison; original literals remain intact.
There is no tolerance, rounded replacement, grace period or synthetic volume.

Classifications are `directly_historical_first`, `active_then_historical`,
`active_only` and `no_usable_historical_observation`. Direct historical-first
does not require an earlier active point. `active_only` requires no historical
point and at least one usable active observation. Other coordinates without a
usable historical point return `data_unavailable`, including raw active-only
coordinates of insufficient quality. A frozen candidate is `context_specific`;
this status does not certify finalization. Unverifiable identity fails closed
at prefix selection, before these source-observation classifications exist.

### Unsupported guarantees and future-data boundary

[CopyRates](https://www.mql5.com/en/docs/series/copyrates) identifies position zero
as the current bar. A greater position proves the terminal's observed series
state, not provider-certified finalization.
[SERIES_SYNCHRONIZED](https://www.mql5.com/en/docs/constants/tradingconstants/enum_series_info_integer)
describes current symbol/period synchronization, not immutable OHLC.
[Timeseries access](https://www.mql5.com/en/docs/series/timeseries_access) depends
on terminal/server history construction and synchronization; later source history
must still be allowed to differ. [OnTimer](https://www.mql5.com/en/docs/event_handlers/ontimer)
can omit a new timer event when one is queued or processing. Thus source silence
does not prove market closure or complete sampling.

The existing `ReadPrefix` excludes future receipts before validation and folding.
The same pinned prefix yields the same report after appends, later runs, revisions
or quality improvements, provided its original evidence remains unchanged.
Different prefixes can expose additional facts without rewriting old points.
There is no attestation input to this projection and no reassignment of `AsOfUtc`
from publication ordering. A later timestamp witness cannot backdate a point.

Provider finalization, historical UTC availability, historical DST and atomic
multi-timeframe snapshots remain `unresolved`; volume is `data_unavailable`.
`selection_interval_propagation = unresolved`,
`overall_utc_uncertainty = unresolved`, `windows_clock_authenticated = false`,
`mt5_native_utc_authenticated = false`,
`canonical_utc_conversion_authorized = false`,
`utc_conversion_authenticated = false` and `canonical_ready = false`.
Nothing is admitted into canonical replay or evaluated as strategy data.

### Authentic pinned-643 validation

Rechecked against the original 643 receipts / 642 probes, terminal receipt SHA256
`984a8a26ca1f93182eec60e3a643e432494294b08a3a4b7319c2305608917f26`,
probe SHA256 `483b32c975860b8a743f7e98c877c794d24b5830bf7b338a309a35e06b3c95fc`,
and unchanged prefix manifest
`7360bd85d817b673ed98a7023139e4c9392f056d741731f1ee80dbda06eb05f0`.

| Frame | Raw coordinates | Frozen | Direct historical-first | Active then historical | Active-only usable | No usable historical | Ever limited quality |
| ----- | --------------: | -----: | ----------------------: | ---------------------: | -----------------: | -------------------: | -------------------: |
| M1    |             739 |    717 |                      94 |                    623 |                  6 |                   16 |                   32 |
| M5    |             229 |    209 |                      83 |                    126 |                  4 |                   16 |                   32 |
| H1    |              64 |     60 |                      47 |                     13 |                  1 |                    3 |                   32 |
| H4    |              29 |     28 |                      22 |                      6 |                  1 |                    0 |                   23 |
| Total |           1,061 |  1,014 |                     246 |                    768 |                 12 |                   35 |                  119 |

Both historical revision counts are **zero** on every timeframe. These findings
do not assert that real OANDA history is immutable. Synthetic revisions test the
separate diagnostic behavior. There are 33 unusable first historical points and
zero later first-usable recoveries in this authentic prefix.

The raw coordinate counts match the previous causal availability report. The
default observation view reproduced that earlier report byte for byte with the
same eight-detail limit: SHA256
`1ba8a1bab9ee476403f43e9a833a964f322fe63752840fbca77e8d29ff9ceea2`.
The older retrospective usable-frame audit still sees 1,027 coordinates (M1 723,
M5 213, H1 62, H4 29). Its 34 excluded coordinates remain unfrozen. The additional
H1 coordinate without a usable historical point is native `2026.11.12 22:00:00`
(`1794520800`): first active in receipt 91, but historical only at position 15 in
receipt 489 with insufficient capture quality. Its earlier active quality cannot
authorize freezing that later point. Together with 12 active-only coordinates,
this explains `1,061 - 34 - 1 - 12 = 1,014` frozen candidates.

The 119 coordinates with **any** insufficient-quality point are a different
metric from 34 coordinates excluded by the retrospective frame filter and from
the earlier admission audit's latest-point quality metric. Existing valid frozen
points are preserved even when a later sample is limited; no limited point is
silently upgraded. Source-unavailable events remain nine, including seven
diagnostic receipts without candle samples. Two runs remain distinct in
provenance (`run-000000000001`, receipts 1–216; `run-000000000217`, 217–643).

Artifacts are outside Git under
`%LOCALAPPDATA%/MoneyWay/audits/mt5-first-historical-20ca0365f4614279b963ed9e1b2b610b/`.
`authentic-643-published.json` uses eight selected bar details; its SHA256 is
`5afb6a8e7f8659f5c688fc8f2fc69a0eca2b2e70cf31dfd7e16596297c0fec5b`.
`independent-api-check.json` records the full in-memory classification and repeats
all **1,061** temporal assessments: **DataUnavailable**, zero admitted.

Two byte-copy append experiments retained identical bounded reports:

- Prefix 100 before/after appending through 217: SHA256
  `8a07bceb6b997443f9f5a769e7f2fe4fa54c8d2434ababd48f0d5c2f8a6ca8cf`.
- Prefix 217 before/after appending through 643, including the second run: SHA256
  `fce705c378889cade18adf6147ca54b186b771c29cf4aa0a24f6e72045dbfc5c`.

`validation-published.json` retains the comparisons and preservation result.
All 1,286 original receipt/probe/checkpoint pins retained their original hashes.
The copies are diagnostic fixtures outside Git; no originals or checkpoint were
written, acknowledged, or migrated. Earlier exploratory reports are retained
separately and are not the published result.

Git Bash, from repository root, with an unused report path:

```bash
dotnet ./src/backend/MoneyWay.Worker/bin/Debug/net10.0/MoneyWay.Worker.dll mt5-causal-availability \
  --source "$(cygpath -m "$APPDATA")/MetaQuotes/Terminal/Common/Files/MoneyWayAutomaticReadOnly" \
  --through-sequence 643 \
  --through-sha256 984a8a26ca1f93182eec60e3a643e432494294b08a3a4b7319c2305608917f26 \
  --view first-historical --details 8 \
  --report "$(cygpath -m "$LOCALAPPDATA")/MoneyWay/audits/mt5-first-historical-$RANDOM-$RANDOM.json"
```

The same safe paths, create-only report publication, pinned-prefix requirements,
exit codes and optional single-coordinate query apply. Details are bounded to
0–128; a query adds at most one coordinate. Counts use the complete prefix, not
just the displayed rows. The default observation view remains available without
`--view`.

The [freeze tests](../../tests/integration/MoneyWay.IntegrationTests/Mt5HistoricalFreezeTests.cs)
cover exact values, direct historical-first, transitions, quality recovery,
invalid later history, cross-run active revisits, identity rejection, native gaps,
append immutability, bounded CLI output and unchanged evidence/checkpoints.
The full .NET build passed with zero warnings/errors. The final non-overlapping
test selections passed **355 MT5 integration tests** (including **23 freeze
tests** and the existing receipt/lifecycle/causal-prefix/temporal admission
regressions), **19 domain replay tests**, and **61 application canonical
context/cursor/backtest tests**: **435 passed, zero failed, zero skipped**.
C#/Markdown formatting, local links and `git diff --check` are checked
before publication. The external API verification harness encountered NuGet
vulnerability-feed availability warnings; its actual execution completed and
the repository's required build/tests passed independently.

The single next evidence feature is to establish and verify the missing numerical
UTC accuracy applicable to the existing receipt witness, following the existing
[temporal contract](mt5-server-time-policy-audit.md#independent-rfc-3161-digest-witness).
This freeze does not resolve that blocker or authorize temporal admission; no new
TSA request, provider switch or canonical ingestion is implied.
