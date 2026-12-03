# Nasdaq controlled retrospective evaluation adapter V1

The adapter runs EXP-NQ-CONSOLIDATED-RESEARCH-V1 v1.0.0 through the existing
retrospective projection, H4 persistent episode and scenario replay, consolidated
simulation, and quantitative session metrics. It keeps each clock, strategy arm,
variant and SL/TP profile separate. Candle close is modeled availability under
ADR 0029. The sealed cohort bounds and decision cutoffs apply to all inputs.
Missing coverage stays in the session ledger. The quantitative engine
deduplicates overlapping trade identities within each lane and retains resolved,
incomplete, ambiguous and rejected outcomes. Costs are unknown, so the adapter
reports gross results only.

This is controlled retrospective research. The protected Validation and HeldOut
partitions remain outside its scope. No independent human custody has been
accredited. The protocol remains `Prepared_PendingOwnerApproval`, with
`independentDatasetQualified=false`, `canonicalAdmissionPermitted=false` and
`operationalSignal=false`. The Worker's approval register is empty.

## Cohorts proposed for approval

[The proposal](nasdaq-controlled-retrospective-cohorts-v1.json) pins acquisition
plans, acquisition manifests and recorded original hashes using metadata only.
It records exact native bounds for 20 packets. A `+00:00` suffix on a raw bound
encodes the native integer coordinate. The research hypotheses are UTC, UTC+3
and UTC+2. The inclusive weekday calendar retains holidays and unavailable dates.
Quarter boundaries remain within a cohort. Separate cohorts cannot supply warmup
to one another. The beginning of a cohort can therefore lack required coverage.
The earlier count of 770 under UTC+3 is a metadata screening count. Execution
will determine coverage under the sealed boundaries and candidate rules.

| Cohort | First and last nominal weekdays | Dates |
| --- | --- | ---: |
| `2022` | 2022-01-03 to 2022-12-30 | 260 |
| `2023` | 2023-01-02 to 2023-12-29 | 260 |
| `2024` | 2024-01-01 to 2024-12-31 | 262 |
| `jan-sep-2025` | 2025-01-01 to 2025-09-23 | 190 |
| `oct-dec-2025` | 2025-10-01 to 2025-12-31 | 66 |
| `jan-apr-2026` | 2026-01-05 to 2026-04-24 | 80 |
| `may` | 2026-05-04 to 2026-05-29 | 20 |
| `november` | 2026-11-03 to 2026-11-05 | 3 |

## Approval and execution

1. Obtain owner authorization to read and normalize the existing originals in
   restricted staging for specified cohort IDs, dates, shards and warmup bounds.
   Record permitted operators, purpose, access and result destination. Approve
   descriptive gross research or a separately predeclared inference plan.
2. In authorized offline staging, run the preparer for each approved shard with
   the exact proposal values. It validates source identity, acquisition manifest
   and original hashes, preserves native timestamps and prints shard metadata.
   Retain the preparer revision and output. If preparation fails partway, preserve
   the staging evidence and prepare again in a fresh isolated directory.

   ```powershell
   python -B tools/research/prepare_nasdaq_controlled_retrospective.py pack $SourceDirectory $StagingDirectory $ShardId $AcquisitionManifestSha256 $RawStart $RawEndExclusive
   ```

3. Assemble the execution authorization JSON with
   `schema=moneyway.controlled-retrospective-authorization.v1`,
   `approvalReference`, `exposure=ControlledRetrospectiveResearch`,
   `candidateId`, `candidateVersion`, `configurationSha256` and `cohorts`.
   Each cohort carries `id`, `firstDay`, `lastDay`, the exact ordered
   `sessions` list, `shards` (the preparer metadata) and `bootstrap`.
   Use `bootstrap: []` for descriptive work or when there are too few dates for
   both blocks. The owner separately authorizes execution against the exact
   authorization SHA-256, chosen cohorts and output location. Register that
   digest in the Worker through reviewed configuration and build the isolated
   executable.
4. Execute one cohort at a time. Continue with the same executable, arguments
   and output path until `cohort-report.json` exists. A batch advances one to
   20 nominal sessions. An execution error returns code 2 and retains the
   preceding sealed prefix. The next invocation resumes at the first
   uncommitted date. Checkpoint gaps, digest errors, executable changes and
   altered inputs block the run. Preserve discrepant evidence for review.

   ```powershell
   dotnet $WorkerDll nasdaq-controlled-retrospective --authorization $AuthorizationJson --sha256 $ApprovedDigest --cohort $CohortId --output $IsolatedOutput --max-sessions 20
   ```

The output binds the executable modules and sealed authorization, logs access
intent, chains date checkpoints by SHA-256 and produces a deterministic cohort
report. The access log records requested artifacts and the resume cursor.
Keep staging inputs read-only for the evaluation process and apply
operator-restricted permissions to staging and output.

## Sealed bootstrap inputs

The offline preparer uses `numpy.random.Generator(numpy.random.PCG64(...))`
with seed 20261203. It generates separate plans for blocks of length 5 and 10
with 49,999 replicates and zero-based starts sampled uniformly from 0 through
`n - blockLength`. The row-major array contains `ceil(n / blockLength)`
starts per replicate as little-endian Int32 values. Freeze the exact NumPy version,
date ledger and generated hashes before outcome access. Use the same plan across
lanes within a cohort.

```powershell
python -B tools/research/prepare_nasdaq_controlled_retrospective.py indices $Indices5Path $NominalDatesCount 5
python -B tools/research/prepare_nasdaq_controlled_retrospective.py indices $Indices10Path $NominalDatesCount 10
```

Use the two emitted JSON objects in `bootstrap`, ordered by block length.
The .NET Worker verifies the generator declaration, protocol settings, hashes,
dimensions and bounds. Generator provenance depends on sealing the offline
environment and the actual generation. The Worker runs without Python.
Intervals are descriptive in this adapter. Protocol acceptance, multiple-testing
inference and net profitability require separate approved evaluation.

Official references for [PCG64](https://numpy.org/doc/stable/reference/random/bit_generators/pcg64.html)
and [discrete uniform integers](https://numpy.org/doc/stable/reference/random/generated/numpy.random.Generator.integers.html).
