using System.Text.Json;
using System.Text.Json.Serialization;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;

namespace MoneyWay.Worker;

internal sealed record NasdaqRetrospectiveSourcePin(string OriginalSha256, string MetadataSha256);

internal sealed record NasdaqRetrospectiveScope(string DatasetId, DateTimeOffset RawStart, DateTimeOffset RawEnd,
    DateOnly[] Sessions, string? PacketSha256, Dictionary<string, NasdaqRetrospectiveSourcePin>? Sources)
{
    internal void Validate(int[] offsets, bool legacy)
    {
        if (string.IsNullOrWhiteSpace(DatasetId) || RawStart.Offset != TimeSpan.Zero || RawEnd.Offset != TimeSpan.Zero ||
            RawStart >= RawEnd || Sessions is not { Length: > 0 } || Sessions.Distinct().Count() != Sessions.Length ||
            Sessions.Any(day => IsProtected(day) || day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday))
            throw new ArgumentException("Invalid authorized Development scope or protected session.");
        if (!legacy && (!IsSha256(PacketSha256) || Sources is null ||
            !NasdaqEvidenceCoverage.Timeframes.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(Sources.Keys) ||
            Sources.Values.Any(pin => pin is null || !IsSha256(pin.OriginalSha256) || !IsSha256(pin.MetadataSha256))))
            throw new ArgumentException("New Development authorizations require the exact packet, original and metadata pins.");
        foreach (var offset in offsets)
        {
            var start = RawStart.AddHours(-offset);
            var end = RawEnd.AddHours(-offset);
            var first = OperatingDate(start);
            var last = OperatingDate(end.AddTicks(-1));
            for (var day = first; day <= last; day = day.AddDays(1))
                if (IsProtected(day))
                    throw new ArgumentException("Authorized raw history overlaps a protected operating date under a clock hypothesis.");
            if (Sessions.Any(day => Preparation(day).AddHours(-40) < start || Preparation(day).AddMinutes(210) > end))
                throw new ArgumentException("Authorized raw history does not bound the required warm-up and observation window.");
        }
    }

    internal static DateTimeOffset Preparation(DateOnly day) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(new TimeOnly(8, 0)), NasdaqSupervisedSessionPolicy.Zone);

    private static DateOnly OperatingDate(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, NasdaqSupervisedSessionPolicy.Zone).DateTime);

    internal static bool IsProtected(DateOnly day) =>
        day is { Year: 2026, Month: 11, Day: 23 or 24 } ||
        NasdaqEvidenceReadinessCommand.KnownExposure(day) is { } exposure && exposure != NasdaqEvidenceExposure.Development;

    internal static bool IsSha256(string? value) => value is { Length: 64 } && value.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');
}

internal sealed record NasdaqRetrospectiveAuthorization(string Schema, int[] ClockOffsetsHours,
    NasdaqRetrospectiveScope Legacy, NasdaqRetrospectiveScope[] Datasets)
{
    internal static NasdaqRetrospectiveAuthorization Load()
    {
        using var resource = typeof(NasdaqRetrospectiveAuthorization).Assembly
            .GetManifestResourceStream("MoneyWay.NasdaqRetrospectiveAuthorizations.json")
            ?? throw new InvalidOperationException("Missing reviewed Development authorization registry.");
        var registry = JsonSerializer.Deserialize<NasdaqRetrospectiveAuthorization>(resource, new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            RespectRequiredConstructorParameters = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        }) ?? throw new ArgumentException("Missing Development authorizations.");
        if (registry.Schema != "moneyway.nasdaq-retrospective-authorizations.v1" ||
            !registry.ClockOffsetsHours.SequenceEqual([0, 3, 2]))
            throw new ArgumentException("Unknown Development authorization schema or clock hypotheses.");
        return registry;
    }

    internal NasdaqRetrospectiveScope Resolve(string packetSha256, IReadOnlyCollection<DateOnly> dates)
    {
        var scope = Datasets.SingleOrDefault(item => item.PacketSha256 == packetSha256);
        var legacy = scope is null;
        scope ??= Legacy;
        if (dates.Count == 0 || dates.Distinct().Count() != dates.Count || dates.Except(scope.Sessions).Any() ||
            !legacy && dates.Count != scope.Sessions.Length)
            throw new ArgumentException("Packet sessions are outside the authorized Development scope or the packet digest was not approved.");
        scope.Validate(ClockOffsetsHours, legacy);
        return scope;
    }

    internal NasdaqRetrospectiveScope SelectPinnedDevelopment(string datasetId, string packetSha256)
    {
        var scope = Datasets.SingleOrDefault(item => item.DatasetId == datasetId)
            ?? throw new ArgumentException("The named dataset is not registered for Development comparison.");
        if (scope.PacketSha256 != packetSha256)
            throw new ArgumentException("The packet hash does not match the named Development dataset.");
        scope.Validate(ClockOffsetsHours, legacy: false);
        return scope;
    }
}
