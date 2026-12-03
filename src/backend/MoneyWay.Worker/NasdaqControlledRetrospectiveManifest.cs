using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Research.Statistics;

namespace MoneyWay.Worker;

internal sealed record ControlledFile(string Name, string Sha256);
internal sealed record ControlledFramePin(string Timeframe, ControlledFile Original, ControlledFile Metadata);
internal sealed record ControlledShard(DateTimeOffset RawStart, DateTimeOffset RawEnd, ControlledFile Packet,
    ControlledFramePin[] Frames);
internal sealed record ControlledBootstrap(ControlledFile Indices, string Generator, ResearchBootstrapSettings Settings);
internal sealed record ControlledCohort(string Id, DateOnly FirstDay, DateOnly LastDay, DateOnly[] Sessions,
    ControlledShard[] Shards, ControlledBootstrap[] Bootstrap);
internal sealed record ControlledAuthorization(string Schema, string ApprovalReference, string Exposure,
    string CandidateId, string CandidateVersion, string ConfigurationSha256, ControlledCohort[] Cohorts);
internal sealed record ControlledPacket(string Schema, string Exposure, string Provider, string Server, string Symbol,
    bool Demo, string ClockRepresentation, NasdaqRetrospectiveDevelopmentCommand.RawFrame[] Frames);

internal static class NasdaqControlledRetrospectiveManifest
{
    internal const string Mode = "ControlledRetrospectiveResearch";
    internal const string Configuration = "ca3f6236fa3956564cf16a59a547b6358a017de91f70392e43d3f93d0c9d1ccd";
    internal static readonly int[] Offsets = [0, 3, 2];
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    // A future owner-approved commit pins the exact authorization bytes here.
    internal static IReadOnlySet<string> ApprovedAuthorizations { get; } = new HashSet<string>(StringComparer.Ordinal);

    internal static void Validate(ControlledAuthorization approval)
    {
        if (approval.Schema != "moneyway.controlled-retrospective-authorization.v1" ||
            string.IsNullOrWhiteSpace(approval.ApprovalReference) || approval.Exposure != Mode ||
            approval.CandidateId != NasdaqConsolidatedResearch.Id || approval.CandidateVersion != NasdaqConsolidatedResearch.Version ||
            approval.ConfigurationSha256 != Configuration || FrozenConfigurationDigest() != Configuration ||
            approval.Cohorts is not { Length: > 0 } ||
            approval.Cohorts.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != approval.Cohorts.Length)
            throw new ArgumentException("Invalid controlled research authorization or frozen configuration.");

        var registry = NasdaqRetrospectiveAuthorization.Load();
        var used = registry.Datasets.Append(registry.Legacy).ToArray();
        var datasets = approval.Cohorts.SelectMany(c => c.Shards).OrderBy(s => s.RawStart).ToArray();
        if (datasets.Zip(datasets.Skip(1)).Any(p => p.First.RawEnd > p.Second.RawStart))
            throw new ArgumentException("Overlapping authorized raw bounds.");
        var windows = approval.Cohorts.OrderBy(c => c.FirstDay).ToArray();
        if (windows.Zip(windows.Skip(1)).Any(p => p.First.LastDay >= p.Second.FirstDay))
            throw new ArgumentException("Overlapping evaluation cohorts.");

        foreach (var cohort in approval.Cohorts)
        {
            if (string.IsNullOrWhiteSpace(cohort.Id) || cohort.LastDay < cohort.FirstDay ||
                cohort.LastDay.DayNumber - cohort.FirstDay.DayNumber > 366 || cohort.Shards.Length == 0)
                throw new ArgumentException("Cohort requires a bounded calendar and one or more sealed shards.");
            var expected = Enumerable.Range(0, cohort.LastDay.DayNumber - cohort.FirstDay.DayNumber + 1)
                .Select(i => cohort.FirstDay.AddDays(i)).Where(d => d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday));
            if (cohort.Sessions.Length == 0 || !cohort.Sessions.SequenceEqual(expected))
                throw new ArgumentException("Preserve every nominal weekday in the cohort ledger.");
            var sh = cohort.Shards.OrderBy(x => x.RawStart).ToArray();
            if (cohort.Bootstrap.Length is not (0 or 2) ||
                cohort.Bootstrap.Length == 2 && !cohort.Bootstrap.Select(b => b.Settings.BlockLength).SequenceEqual([5, 10]))
                throw new ArgumentException("Use no inference plan or both registered block lengths.");
            foreach (var shard in sh)
            {
                if (shard.RawStart.Offset != TimeSpan.Zero || shard.RawEnd.Offset != TimeSpan.Zero ||
                    shard.RawEnd <= shard.RawStart || shard.RawEnd - shard.RawStart > TimeSpan.FromDays(100) ||
                    !NasdaqEvidenceCoverage.Timeframes.Keys.ToHashSet().SetEquals(shard.Frames.Select(f => f.Timeframe)) ||
                    shard.Frames.Length != 4 || used.Any(d => d.RawStart < shard.RawEnd && shard.RawStart < d.RawEnd))
                    throw new ArgumentException("Invalid shard or Development range overlap.");
            }
            foreach (var offset in Offsets)
            {
                var start = BogotaDate(sh[0].RawStart.AddHours(-offset));
                var end = BogotaDate(sh[^1].RawEnd.AddHours(-offset).AddTicks(-1));
                if (end.DayNumber - start.DayNumber > 390 ||
                    Enumerable.Range(0, end.DayNumber - start.DayNumber + 1).Select(start.AddDays).Any(IsExcluded) ||
                    cohort.Sessions.Any(day => IsExcluded(day) ||
                        NasdaqRetrospectiveScope.Preparation(day).AddHours(offset) < sh[0].RawStart ||
                        NasdaqRetrospectiveScope.Preparation(day).AddMinutes(210).AddHours(offset) > sh[^1].RawEnd))
                    throw new ArgumentException("Protected/exposed date or unauthorized modeled session bounds.");
            }
        }

        bool IsExcluded(DateOnly day) => NasdaqRetrospectiveScope.IsProtected(day) || used.Any(d => d.Sessions.Contains(day)) ||
            day == new DateOnly(2026, 6, 23) || day >= new DateOnly(2026, 11, 6);
        static DateOnly BogotaDate(DateTimeOffset utc) => DateOnly.FromDateTime(utc.AddHours(-5).UtcDateTime);
    }

    internal static string FrozenConfigurationDigest()
    {
        var manifest = JsonSerializer.SerializeToElement(NasdaqConsolidatedResearch.Manifest(), Json);
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
            Write(manifest, writer);
        return NasdaqEvidenceSources.Hash(stream.ToArray());

        static void Write(JsonElement value, Utf8JsonWriter writer)
        {
            if (value.ValueKind == JsonValueKind.Object)
            {
                writer.WriteStartObject();
                foreach (var member in value.EnumerateObject().OrderBy(p => p.Name, StringComparer.Ordinal))
                {
                    writer.WritePropertyName(member.Name);
                    Write(member.Value, writer);
                }
                writer.WriteEndObject();
            }
            else if (value.ValueKind == JsonValueKind.Array)
            {
                writer.WriteStartArray();
                foreach (var item in value.EnumerateArray()) Write(item, writer);
                writer.WriteEndArray();
            }
            else value.WriteTo(writer);
        }
    }

    internal static byte[] Read(string root, ControlledFile file) =>
        NasdaqEvidenceSources.ReadPinned(Resolve(root, file), file.Sha256);

    internal static void Verify(string root, ControlledFile file)
    {
        using var stream = File.OpenRead(Resolve(root, file));
        if (stream.Length is <= 0 or > 128 * 1024 * 1024 ||
            Convert.ToHexStringLower(SHA256.HashData(stream)) != file.Sha256)
            throw new ArgumentException($"Source artifact pin mismatch or size rejected: {file.Name}.");
    }

    private static string Resolve(string root, ControlledFile file)
    {
        if (string.IsNullOrWhiteSpace(file.Name) || Path.GetFileName(file.Name) != file.Name ||
            file.Name is "." or ".." || !NasdaqRetrospectiveScope.IsSha256(file.Sha256))
            throw new ArgumentException("Artifacts require a local basename and SHA-256.");
        var path = Path.Combine(root, file.Name);
        NasdaqSessionLiquidityResearchCommand.Guard(path);
        if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
            throw new ArgumentException("Linked artifact paths are forbidden.");
        return path;
    }
}
