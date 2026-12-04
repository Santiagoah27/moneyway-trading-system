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
`operationalSignal=false`.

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
   both blocks. Seal the executable and manifest before requesting approval.
   The owner authorizes execution separately by signing the record described
   below. The schema name and `approvalReference` in the dataset manifest
   describe provenance and confer no execution permission.
4. Execute one cohort at a time. Continue with the same executable, arguments
   and output path until `cohort-report.json` exists. A batch advances one to
   20 nominal sessions. An execution error returns code 2 and retains the
   preceding sealed prefix. The next invocation resumes at the first
   uncommitted date. Checkpoint gaps, digest errors, executable changes and
   altered inputs block the run. Preserve discrepant evidence for review.

   ```powershell
   dotnet $WorkerDll nasdaq-controlled-retrospective --authorization $AuthorizationJson --sha256 $ApprovedDigest --cohort $CohortId --output $IsolatedOutput --max-sessions 20 --owner-approval $ApprovalJson --signature $ApprovalSignature
   ```

The output binds the executable modules and sealed authorization, logs access
intent, chains date checkpoints by SHA-256 and produces a deterministic cohort
report. The access log records requested artifacts and the resume cursor.
Keep staging inputs read-only for the evaluation process and apply
operator-restricted permissions to staging and output. The run binding and
access ledger also record the signed approval digest, owner key digest,
operator SID and executable hashes. Resume with the original signed record.

## Owner trust and detached approval

The previous implementation embedded manifest hashes in the Worker. Once
the manifest was made to reference a seal that pins that Worker, adding the
manifest hash changed the Worker and invalidated the sealed relationship.
The dependency is now one-way. Build the Worker, seal the dataset manifest,
then sign a separate record over both identities.

The production command uses a single owner RSA public certificate explicitly
enrolled in the custom `LocalMachine\MoneyWayRetrospectiveOwner` Windows
certificate store. The certificate is used as an explicitly enrolled signing
key. Its subject, chain and calendar validity confer no trust. Local
administrators control the machine store. Keep the private key under owner
control in a separate Windows user profile or a hardware-backed key with
owner-controlled access, beyond the evaluation operator's access. For
revocation, remove or replace the enrolled certificate. The Worker reads the
store for each batch.

1. Under the owner's private signing profile, use an existing dedicated RSA
   certificate (at least 2048 bits), or create one once and export its
   public certificate.

   ```powershell
   $cert = New-SelfSignedCertificate -Type Custom -Subject 'CN=MoneyWay Retrospective Owner' -KeyAlgorithm RSA -KeyLength 3072 -KeyUsage DigitalSignature -KeyExportPolicy NonExportable -CertStoreLocation 'Cert:\CurrentUser\My'
   Export-Certificate -Cert $cert -FilePath .\MoneyWayRetrospectiveOwner.cer
   Get-FileHash -Algorithm SHA256 .\MoneyWayRetrospectiveOwner.cer
   ```

2. The owner checks that same public certificate SHA-256 on the evaluation
   machine, then enrolls it once from an elevated Windows PowerShell.

   ```powershell
   $public = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new((Resolve-Path .\MoneyWayRetrospectiveOwner.cer).Path)
   $store = [System.Security.Cryptography.X509Certificates.X509Store]::new('MoneyWayRetrospectiveOwner', 'LocalMachine')
   $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
   try {
       if ($store.Certificates.Count -ne 0) { throw 'Owner store already provisioned. Review the existing key.' }
       $store.Add($public)
   } finally { $store.Dispose(); $public.Dispose() }
   ```

3. Review the unsigned JSON for the run. It uses
   `schema=moneyway.controlled-retrospective-owner-approval.v1`, the exact
   `manifestSha256`, an `executable` object with `workerSha256`,
   `applicationSha256` and `domainSha256`, the evaluation account's
   `operatorSid`, and a `destinations` object mapping each approved cohort
   ID to exactly one absolute output directory. Verify all hashes against
   the published seal, and independently confirm the intended account SID
   using `whoami /user` on the evaluation machine. Remove any cohort you
   intend to exclude before signing. In the owner's private signing profile,
   select the previously enrolled certificate and sign the exact JSON bytes.

   ```powershell
   $cert = Get-Item "Cert:\CurrentUser\My\$OwnerThumbprint"
   $key = [System.Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($cert)
   try {
       $sig = $key.SignData([IO.File]::ReadAllBytes($ApprovalJson), [System.Security.Cryptography.HashAlgorithmName]::SHA256, [System.Security.Cryptography.RSASignaturePadding]::Pkcs1)
       [IO.File]::WriteAllBytes($ApprovalSignature, $sig)
   } finally { $key.Dispose() }
   ```

4. Transfer the unchanged JSON and detached binary signature to the evaluation
   machine and pass them to the Worker with the command above. Only public
   materials move to the evaluation profile. The Worker checks the signature,
   hashes the actual loaded assemblies and checks the Windows token SID and
   requested destination before opening the dataset. Approval changes neither
   the executable bytes nor the sealed manifest.

See Microsoft's documentation for
[certificate creation](https://learn.microsoft.com/en-us/powershell/module/pki/new-selfsignedcertificate)
and [opening a certificate store](https://learn.microsoft.com/dotnet/api/system.security.cryptography.x509certificates.x509store.open).

## Historical trade decision trace V1

Use the controlled command in diagnostic mode for one date, clock hypothesis
and exact market realignment ID. The signed owner record must include
`"trace": {"date":"2025-05-06","clockOffset":3,"eventId":"Bullish/2025-05-06T14:16:00.0000000+00:00"}`.
Pin the current Worker, Application and Domain binaries in that record and
use a separate diagnostic output directory assigned to the requested cohort
under `destinations`. A trace-only approval cannot authorize cohort evaluation.
An earlier signed approval for the Stage 2 binaries is invalid for this run.
The dataset manifest and its hash can be reused.

```powershell
dotnet $WorkerDll nasdaq-controlled-retrospective --authorization $AuthorizationJson --sha256 $ApprovedDigest --cohort jan-sep-2025 --output $DiagnosticOutput --max-sessions 1 --owner-approval $ApprovalJson --signature $ApprovalSignature --trace-date 2025-05-06 --trace-offset 3 --trace-event 'Bullish/2025-05-06T14:16:00.0000000+00:00'
```

The result is `historical-trade-trace.json` with its signed run binding and
access ledger. This mode does not write evaluation checkpoints or run bootstrap.
It uses the original session replay and frozen simulation for the one specified
date and clock. Tracing records the selected event and the first same-lane
reservation even when an earlier event held that slot. It retains the observed
closed OHLC, structural provenance, FVG branches, stage blocks, modeled fills and
R inputs. The active-stop diagnostic checks adverse M5 closes on the visible
prefix. Missing coverage, missing event lineage and unresolved execution stay
explicit. No tick-size, fillability or provider-finality claim follows from OHLC.

The existing Stage 2 checkpoints established the +164.89 R, +22.22 R and
+5.82 R outcomes for the May 6 realignment. They discarded the entry, stop,
target and signed price movement. Establish the cause with the new trace
after authorization, comparing the same event under the relevant timing and
target policies. Stage 2 dates are research-exposed for subsequent candidate
design. This diagnostic does not promote strategy rules or open protected
Validation or HeldOut data.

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
