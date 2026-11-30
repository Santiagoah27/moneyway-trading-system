# Isolated receipt acquisition and recovery qualification

This fixture qualifies the downstream receipt boundary after the physical
Wi-Fi test. It runs Kestrel on a random IPv4 loopback port, disables client
proxy and redirects, and creates unique temporary directories for generated
bytes, received bytes and observer state. Its source ID lives in the HTTP route,
envelope and evidence journal. The embedded MT5 v1 receipts and probes carry
the required contract fields so the production reader can consume them. Those
synthetic bytes and their source ID are test evidence.

## Boundaries exercised

| Boundary | What the qualification exercises |
| --- | --- |
| Socket transport | A real HTTP request over TCP, server-side connection abort, a network read held without a response, client cancellation and a subsequent exchange. These cases need no change to Windows network settings. |
| Test-only receiver | The fixture checks the envelope identity, deterministic generation label and content hashes. It stores original receipt/probe bytes in an isolated directory without overwriting prior files. It records raw arrival separately from the first production-verified receipt. |
| Production receipt intake | `LocalMt5CollectorReceiptReader` and the MT5 wire validators evaluate identity, structure, hash ancestry, source unavailability and native sample quality. Missing predecessors remain unavailable. The existing synthetic v1 fixture creates the receipt and probe inputs. |
| Production observation and cutoff | `Mt5ReceiptObservationCommand` detects recovery in successive passes. The scheduled deadline and cancellation cases run the real command with its supported clock and wait injection. A real stalled HTTP read in the injected wait is cancelled. A subsequent test-driver exchange is outside the ended observation. |
| Production causal availability | `Mt5CausalAvailabilityCommand`, `Mt5ReceiptCutDiagnostic` and its existing causal audit preserve `FirstUsableHistorical` within the pinned prefix. Repeating the earlier cut with the same journal and later files present produces identical report bytes. The test output paths are scoped to the fixture. |

The production MT5 collector gets live data from the terminal through MQL5 and
`CopyRates` and publishes local files. It has no production HTTP acquisition
boundary. The fixture exercises receipt consumption and scheduled read
lifecycle. Broker reconnect behavior, terminal synchronization, CopyRates
backfill after disconnection, provider candle finalization, authenticated
market UTC and historical publication times remain outside qualification.

## Scenarios and evidence

- **Healthy, unavailable, reconnect and complete recovery.** Receipt 1 is
  healthy. Receipt 2 validates as an explicit no-sample diagnostic. The
  server aborts a loopback request. On recovery, receipt 4 arrives ahead of
  its predecessor 3 and stays unavailable until 3 arrives. An identical
  duplicate and a different payload for sequence 4 preserve the original
  accepted identity and first availability. The earlier cut excludes the
  recovered M1 record. The later cut binds it to the first verified receipt
  and its local label after recovery.
- **Partial recovery and permanent gap.** Sequence 4 remains missing from the
  delivered set. Receipt 5 is retained with an unavailable predecessor.
  The cut through 5 fails closed, while the valid recovered prefix through
  3 remains inspectable.
- **Invalid timestamps.** The test receiver rejects a malformed fixture
  generation label. The production reader independently rejects a native
  timestamp with inconsistent raw and display values.
- **Deadline and cancellation during an interruption.** The scheduled
  observation runs one pass then waits on a real open TCP request with no
  response. A controlled clock reaches the absolute deadline in one test.
  The other requests cancellation. The HTTP client and server observe the
  termination and the observer initiates no new pass or request. The driver
  subsequently reconnects. The ended session cut still matches its original
  hash and contains no newly delivered receipt.
- **Cleanup and flags.** The loopback endpoint stops listening, temporary
  storage is removed and no checkpoint is written. The cut reports preserve
  `CanonicalReady=false`, `CanonicalAdmissionPermitted=false` and
  `OperationalSignal=false`. Native UTC mapping, finalization and market
  availability remain unresolved.

The test source declares generation timestamps in synthetic coordinates.
The receiver logs host UTC candidates and a monotonic counter with its frequency.
An out-of-order receipt can have an earlier first wire arrival and later first
verification. Only the first verification label is passed to the production cut.
Neither clock is an authenticated market clock. No official pins or results
are created or reconstructed by these tests.

## Reproduction and retention

```powershell
dotnet build MoneyWay.sln
dotnet test tests/integration/MoneyWay.IntegrationTests --no-build --filter FullyQualifiedName~Mt5NetworkAcquisitionQualificationTests
dotnet test MoneyWay.sln --no-build
```

To retain evidence, set `MONEYWAY_NETWORK_QUALIFICATION_EVIDENCE` for the
focused test process to a new output directory outside the repository. Each
scenario emits an append-ordered event journal and separate `generated`,
`received` and `reports` directories. Retain the test result alongside these
files and inventory them with SHA-256. On a host with an active MT5 collector,
compare its process identity and latest run/sequence before and after execution
using read-only metadata. Read-only success in this experiment does not
authorize an official session. The official supervisor adapter integration and
acceptance of the deployed candidate are separate work.
