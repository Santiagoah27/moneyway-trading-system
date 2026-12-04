using System.Buffers.Binary;
using System.Globalization;
using System.Security;
using System.Security.Cryptography;
using System.Text.Json;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Worker.NasdaqControlledRetrospectiveManifest;

namespace MoneyWay.Worker;

internal sealed class NasdaqControlledRetrospectiveCommand
{
    private readonly Func<ControlledOwnerTrust> getTrust;
    internal NasdaqControlledRetrospectiveCommand() : this(ControlledOwnerTrust.FromWindows) { }
    internal NasdaqControlledRetrospectiveCommand(Func<ControlledOwnerTrust> getTrust) => this.getTrust = getTrust;

    private sealed record Checkpoint(string Authorization, string Cohort, DateOnly Date, string? Previous,
        ControlledClockCut[] Clocks);
    private sealed record SealedCheckpoint(string Sha256, Checkpoint Payload);
    private static readonly object ExecutableIdentity = new
    {
        Worker = typeof(NasdaqControlledRetrospectiveCommand).Module.ModuleVersionId,
        Application = typeof(ResearchBlockPlan).Module.ModuleVersionId,
        Domain = typeof(Candle).Module.ModuleVersionId
    };

    internal int Execute(string[] args, TextWriter output, TextWriter error)
    {
        try
        {
            if (args.Length is not (15 or 21) || args[1] != "--authorization" || args[3] != "--sha256" ||
                args[5] != "--cohort" || args[7] != "--output" || args[9] != "--max-sessions" ||
                args[11] != "--owner-approval" || args[13] != "--signature" ||
                !int.TryParse(args[10], out var max) || max is < 1 or > 20)
                throw new ArgumentException("nasdaq-controlled-retrospective --authorization <absolute-json> --sha256 <approved> --cohort <id> --output <absolute-dir> --max-sessions <1-20> --owner-approval <absolute-json> --signature <absolute-signature>");
            ControlledTraceScope? trace = null;
            if (args.Length == 21)
            {
                if (max != 1 || args[15] != "--trace-date" || args[17] != "--trace-offset" ||
                    args[19] != "--trace-event" || !DateOnly.TryParseExact(args[16], "yyyy-MM-dd",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ||
                    !int.TryParse(args[18], out var offset) || !Offsets.Contains(offset) ||
                    string.IsNullOrWhiteSpace(args[20]))
                    throw new ArgumentException("Trace requires one date, a registered clock offset, one event and --max-sessions 1.");
                trace = new(date, offset, args[20]);
            }
            var pin = args[4];
            var record = NasdaqEvidenceSources.Read(args[12]);
            var signature = NasdaqEvidenceSources.Read(args[14]);
            var verified = getTrust().Verify(record, signature, pin, ControlledExecutable.Current(), args[6], args[8], trace);
            var approval = Decode<ControlledAuthorization>(NasdaqEvidenceSources.ReadPinned(args[2], pin));
            Validate(approval);
            var cohort = approval.Cohorts.SingleOrDefault(c => c.Id == args[6])
                ?? throw new ArgumentException("Cohort absent from the sealed authorization.");
            if (trace is not null && !cohort.Sessions.Contains(trace.Date))
                throw new ArgumentException("Diagnostic date is outside the sealed cohort ledger.");
            var root = Path.GetDirectoryName(Path.GetFullPath(args[2]))!;
            if (!Path.IsPathFullyQualified(args[8])) throw new ArgumentException("Absolute output directory required.");
            var destination = Path.GetFullPath(args[8]);
            if (Contains(root, destination) || Contains(destination, root))
                throw new ArgumentException("Output and sealed input directory must be separate.");
            NasdaqSessionLiquidityResearchCommand.Guard(destination);
            Directory.CreateDirectory(destination);
            var leasePath = Path.Combine(destination, ".lease");
            NasdaqSessionLiquidityResearchCommand.Guard(leasePath);
            using var lease = File.Open(leasePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var binding = new { Authorization = pin, OwnerApproval = verified, Cohort = cohort.Id, Configuration, ExecutableIdentity };
            if (trace is not null)
            {
                var traceBinding = new { Binding = binding, Trace = trace, Schema = "moneyway.historical-trade-trace.v1" };
                WriteOrMatch(Path.Combine(destination, "run-binding.json"), JsonSerializer.SerializeToUtf8Bytes(traceBinding, Json));
                var rawCutoff = NasdaqRetrospectiveScope.Preparation(trace.Date).AddMinutes(210).AddHours(trace.ClockOffset);
                var inputs = cohort with { Shards = cohort.Shards.Where(s => s.RawStart < rawCutoff).ToArray(), Bootstrap = [] };
                RecordAccess(destination, pin, verified, inputs, 0, 1, trace);
                var diagnostic = new NasdaqControlledRetrospectiveReplay(root, inputs).Trace(trace);
                var result = new
                {
                    Run = traceBinding, approval.CandidateId, approval.CandidateVersion, Diagnostic = diagnostic,
                    IndependentDatasetQualified = false, CanonicalAdmissionPermitted = false, OperationalSignal = false
                };
                var path = Path.Combine(destination, "historical-trade-trace.json");
                WriteOrMatch(path, JsonSerializer.SerializeToUtf8Bytes(result, Json));
                output.WriteLine($"Diagnostic sealed: {path}");
                return 0;
            }
            WriteOrMatch(Path.Combine(destination, "run-binding.json"), JsonSerializer.SerializeToUtf8Bytes(binding, Json));
            var prior = ReadPrefix(destination, cohort, pin);
            RecordAccess(destination, pin, verified, cohort, prior.Count, max);
            var plans = cohort.Bootstrap.Select(p => LoadBootstrap(root, cohort.Sessions, p)).ToArray();
            var replay = new NasdaqControlledRetrospectiveReplay(root, cohort);
            foreach (var date in cohort.Sessions.Skip(prior.Count).Take(max))
            {
                var payload = new Checkpoint(pin, cohort.Id, date, prior.LastOrDefault()?.Sha256, replay.Execute(date));
                var sealedRow = new SealedCheckpoint(Hash(payload), payload);
                WriteOrMatch(SessionPath(destination, date), JsonSerializer.SerializeToUtf8Bytes(sealedRow, Json));
                prior.Add(sealedRow);
            }
            if (prior.Count == cohort.Sessions.Length)
                WriteOrMatch(Path.Combine(destination, "cohort-report.json"), Report(approval, cohort, pin, prior, plans));
            output.WriteLine($"{cohort.Id}: {prior.Count}/{cohort.Sessions.Length} sessions sealed");
            return 0;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IOException or
            UnauthorizedAccessException or JsonException or CryptographicException or SecurityException)
        {
            error.WriteLine($"Controlled retrospective blocked: {ex.Message}");
            return 2;
        }
    }

    internal static ResearchBlockPlan LoadBootstrap(string root, DateOnly[] dates, ControlledBootstrap specification)
    {
        var settings = specification.Settings;
        const string prefix = "NumPy-PCG64/";
        if (!specification.Generator.StartsWith(prefix, StringComparison.Ordinal) ||
            !Version.TryParse(specification.Generator[prefix.Length..], out _) ||
            settings.BlockLength is not (5 or 10) || settings.Replicates != 49_999 ||
            settings.Seed != 20261203 || settings.Alpha != .05m || settings.NullSessionR != 0)
            throw new ArgumentException("Expected sealed protocol V2 NumPy PCG64 settings and exact version.");
        var bytes = Read(root, specification.Indices);
        if (bytes.Length % sizeof(int) != 0) throw new ArgumentException("Expected little-endian Int32 indices.");
        return ResearchBlockPlan.FromStarts(settings, dates, specification.Generator,
            Enumerable.Range(0, bytes.Length / sizeof(int)).Select(i => BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(i * 4, 4))));
    }

    private static List<SealedCheckpoint> ReadPrefix(string destination, ControlledCohort cohort, string pin)
    {
        var files = Directory.GetFiles(destination, "session-*.json").Order(StringComparer.Ordinal).ToArray();
        var prior = new List<SealedCheckpoint>();
        foreach (var path in files)
        {
            var index = prior.Count;
            if (index >= cohort.Sessions.Length || !PathEquals(path, SessionPath(destination, cohort.Sessions[index])))
                throw new ArgumentException("Session checkpoint gap or unknown date; do not skip failed dates.");
            var row = Decode<SealedCheckpoint>(NasdaqEvidenceSources.Read(path));
            if (row.Payload.Authorization != pin || row.Payload.Cohort != cohort.Id || row.Payload.Date != cohort.Sessions[index] ||
                row.Payload.Previous != prior.LastOrDefault()?.Sha256 || row.Sha256 != Hash(row.Payload))
                throw new ArgumentException("Checkpoint binding, prefix or digest mismatch.");
            prior.Add(row);
        }
        return prior;
    }

    private static byte[] Report(ControlledAuthorization approval, ControlledCohort cohort, string pin,
        List<SealedCheckpoint> checkpoints, ResearchBlockPlan[] plans)
    {
        var evidence = Hash(checkpoints.Select(c => c.Sha256).ToArray());
        return JsonSerializer.SerializeToUtf8Bytes(new
        {
            Schema = "moneyway.controlled-retrospective-report.v1", Exposure = Mode, AuthorizationSha256 = pin,
            approval.ApprovalReference, approval.CandidateId, approval.CandidateVersion, ConfigurationSha256 = Configuration,
            ExecutableIdentity,
            Cohort = cohort.Id, NominalDates = cohort.Sessions, EvidenceSha256 = evidence,
            Checkpoints = checkpoints.Select(c => new { c.Payload.Date, c.Sha256 }).ToArray(),
            Availability = "NominalBarCloseResearchOnly", Status = "Prepared_PendingOwnerApproval",
            IndependentDatasetQualified = false, CanonicalAdmissionPermitted = false, OperationalSignal = false,
            Metrics = checkpoints.SelectMany(c => c.Payload.Clocks)
                .SelectMany(clock => clock.Lanes.Select(l => (clock.ClockOffset, Lane: l)))
                .GroupBy(x => (x.ClockOffset, x.Lane.Variant, x.Lane.Arm, x.Lane.Profile, x.Lane.Target))
                .Select(g =>
                {
                    var k = g.Key;
                    var series = new ResearchSeriesIdentity(pin, k.Variant, FormattableString.Invariant($"UTC+{k.ClockOffset}"),
                        k.Arm, $"{k.Profile}/{k.Target}", evidence);
                    var ledger = g.Select(x => x.Lane.Session).ToArray();
                    if (!ledger.Select(s => s.Date).SequenceEqual(cohort.Sessions))
                        throw new ArgumentException("Each lane must emit one row for every nominal date.");
                    return new
                    {
                        Metrics = QuantitativeSessionMetrics.Evaluate(series, ledger),
                        Reasons = g.GroupBy(x => x.Lane.Reason).OrderBy(x => x.Key, StringComparer.Ordinal)
                            .Select(x => new { Reason = x.Key, Dates = x.Count() }).ToArray(),
                        Bootstrap = plans.Select(plan => QuantitativeBlockBootstrap.Evaluate(series, ledger, plan)).ToArray()
                    };
                }).ToArray()
        }, Json);
    }

    private static void RecordAccess(string destination, string pin, ControlledApprovalEvidence verified,
        ControlledCohort cohort, int resumed, int max, ControlledTraceScope? trace = null)
    {
        var record = new
        {
            AuthorizationSha256 = pin, OwnerApproval = verified, Cohort = cohort.Id, PriorCompleted = resumed, RequestedMaxSessions = max,
            IntendedArtifacts = cohort.Shards.SelectMany(sh => sh.Frames.SelectMany(f => new[] { f.Original, f.Metadata }).Append(sh.Packet))
                .Concat(cohort.Bootstrap.Select(p => p.Indices)).ToArray()
        };
        var log = Path.Combine(destination, "access.ndjson");
        NasdaqSessionLiquidityResearchCommand.Guard(log);
        File.AppendAllText(log, (trace is null ? JsonSerializer.Serialize(record, Json) :
            JsonSerializer.Serialize(new { Access = record, Trace = trace }, Json)) + "\n");
    }

    private static void WriteOrMatch(string path, byte[] bytes)
    {
        NasdaqSessionLiquidityResearchCommand.Guard(path);
        if (File.Exists(path))
        {
            if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
                throw new ArgumentException("Existing run artifact differs from reproducible bytes.");
            return;
        }
        var temporary = path + ".pending";
        NasdaqSessionLiquidityResearchCommand.Guard(temporary);
        using (var stream = File.Open(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(bytes);
            stream.Flush(flushToDisk: true);
        }
        File.Move(temporary, path);
    }

    private static string SessionPath(string root, DateOnly day) =>
        Path.Combine(root, FormattableString.Invariant($"session-{day:yyyy-MM-dd}.json"));
    private static string Hash<T>(T value) => NasdaqEvidenceSources.Hash(JsonSerializer.SerializeToUtf8Bytes(value, Json));
    private static T Decode<T>(byte[] bytes) =>
        JsonSerializer.Deserialize<T>(bytes, Json) ?? throw new ArgumentException("Missing sealed artifact.");
    private static bool Contains(string parent, string child)
    {
        var relative = Path.GetRelativePath(parent, child);
        return !Path.IsPathRooted(relative) && relative != ".." &&
            !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }
    private static bool PathEquals(string left, string right) =>
        string.Equals(left, right, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}
