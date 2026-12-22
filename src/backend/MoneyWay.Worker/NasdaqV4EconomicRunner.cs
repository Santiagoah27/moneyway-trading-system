using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Worker.NasdaqRetrospectiveDevelopmentCommand;

namespace MoneyWay.Worker;

// Offline research adapter only. No service registration, operational command or independent reader.
internal static class NasdaqV4EconomicRunner
{
    internal const string ConfigurationSha256 = "8ba14f5d7275270bf2be11330adfc10baaf678c386f9c287eac1fe35f8d43db1";
    private const string Root = "C:/MoneyWay/session";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private sealed record Dataset(string DatasetId, DateTimeOffset RawStart, DateTimeOffset RawEnd,
        DateOnly[] Sessions, string PacketSha256, Dictionary<string, NasdaqRetrospectiveSourcePin> Sources, string Path);

    internal static byte[] Run(NasdaqEvidenceExposure exposure, Func<string> readConfiguration)
    {
        if (exposure != NasdaqEvidenceExposure.Development)
            throw new UnauthorizedAccessException("Only sealed Development is authorized. No independent reader.");
        var bytes = Encoding.UTF8.GetBytes(readConfiguration().Replace("\r\n", "\n"));
        if (Digest(bytes) != ConfigurationSha256) throw new InvalidDataException("Configuration seal changed.");
        var config = JsonSerializer.Deserialize<JsonElement>(bytes);
        var registry = NasdaqRetrospectiveAuthorization.Load();
        var datasets = config.GetProperty("development").Deserialize<Dataset[]>(Json)!;
        var dates = datasets.SelectMany(d => d.Sessions).ToArray();
        if (dates.Length != 75 || !dates.SequenceEqual(dates.Distinct().Order()))
            throw new InvalidDataException("Development calendar changed.");

        // Authorize the entire manifest before opening even the first packet.
        var scopes = datasets.Select(d =>
        {
            var scope = registry.Resolve(d.PacketSha256, d.Sessions);
            if (scope.DatasetId != d.DatasetId || scope.RawStart != d.RawStart || scope.RawEnd != d.RawEnd ||
                !scope.Sessions.SequenceEqual(d.Sessions) || (scope.PacketSha256 ??
                    "6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b") != d.PacketSha256 ||
                scope.Sources != null && scope.Sources.Any(pin => d.Sources[pin.Key] != pin.Value))
                throw new InvalidDataException("Unreviewed scope or provenance.");
            return scope;
        }).ToArray();
        var pending = config.GetProperty("pending");
        var proposed = ProposedDates();
        if (pending.GetProperty("authorized").GetBoolean() || proposed.Length != pending.GetProperty("weekdays").GetInt32() ||
            Digest(Encoding.UTF8.GetBytes(string.Concat(proposed.Select(d => FormattableString.Invariant($"{d:yyyy-MM-dd}\n"))))) !=
                pending.GetProperty("datesSha256").GetString())
            throw new InvalidDataException("Proposal is metadata only.");
        CheckDisjoint(pending.GetProperty("rawStart").GetDateTimeOffset(), pending.GetProperty("rawEnd").GetDateTimeOffset(),
            proposed, []);

        var ledger = new List<V4EconomicDay>();
        foreach (var (dataset, scope) in datasets.Zip(scopes))
        {
            var packet = JsonSerializer.Deserialize<Packet>(NasdaqEvidenceSources.ReadPinned(
                Path.Combine(Root, dataset.Path), dataset.PacketSha256), Json)!;
            ValidateIdentity(packet);
            if (!scope.Sessions.SequenceEqual(packet.Sessions) || packet.Frames.Length != 4 ||
                !NasdaqEvidenceCoverage.Timeframes.Keys.ToHashSet().SetEquals(packet.Frames.Select(f => f.Timeframe)) ||
                packet.Frames.Any(f => f.Bars.Length == 0 ||
                    dataset.Sources[f.Timeframe] != new NasdaqRetrospectiveSourcePin(f.OriginalSha256, f.MetadataSha256)))
                throw new InvalidDataException("Dataset provenance mismatch.");
            var frames = packet.Frames.ToDictionary(f => f.Timeframe, f => Project(f, 3, scope));
            foreach (var date in scope.Sessions)
                ledger.AddRange(Replay(scope, dataset.PacketSha256, date, frames));
        }
        var result = NasdaqV4Economics.Measure(config.GetProperty("engine").GetString()!, ConfigurationSha256, dates, ledger);
        return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(result, Json) + "\n");
    }

    private static string Digest(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    internal static DateOnly[] ProposedDates()
    {
        var start = new DateOnly(2022, 1, 1);
        return Enumerable.Range(0, new DateOnly(2026, 1, 1).DayNumber - start.DayNumber).Select(start.AddDays)
            .Where(d => d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)).ToArray();
    }

    // A negative check on public calendar metadata never authorizes a read.
    internal static void CheckDisjoint(DateTimeOffset start, DateTimeOffset end, DateOnly[] days,
        IReadOnlyCollection<DateOnly> otherExposures)
    {
        var registry = NasdaqRetrospectiveAuthorization.Load();
        if (start.Offset != TimeSpan.Zero || end.Offset != TimeSpan.Zero || start >= end ||
            days.Length == 0 || !days.SequenceEqual(days.Distinct().Order()) ||
            days.Any(d => d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ||
                NasdaqRetrospectiveScope.Preparation(d).AddHours(-40) < start ||
                NasdaqRetrospectiveScope.Preparation(d).AddHours(19) > end))
            throw new ArgumentException("Missing disjoint calendar, warm-up or management bounds.");

        // Union of native and all Bogotá projections, including preparation and warm-up.
        static DateOnly First(DateTimeOffset raw) => DateOnly.FromDateTime(raw.AddHours(-8).UtcDateTime);
        static DateOnly Last(DateTimeOffset raw) => DateOnly.FromDateTime(raw.AddTicks(-1).UtcDateTime);
        if (registry.Datasets.Append(registry.Legacy).Any(scope =>
                First(start) <= Last(scope.RawEnd) && Last(end) >= First(scope.RawStart)))
            throw new ArgumentException("Development inventory overlap.");
        for (var day = First(start); day <= Last(end); day = day.AddDays(1))
            if (day >= new DateOnly(2026, 11, 1) || NasdaqEvidenceReadinessCommand.KnownExposure(day) != null ||
                NasdaqRetrospectiveScope.IsProtected(day) || otherExposures.Contains(day))
                throw new ArgumentException("Previously inspected, protected or reserved range.");
    }

    private static IEnumerable<V4EconomicDay> Replay(NasdaqRetrospectiveScope scope, string digest,
        DateOnly day, Dictionary<string, CandleSeries> frames)
    {
        var prep = NasdaqRetrospectiveScope.Preparation(day);
        var end = prep.AddMinutes(210);
        var limit = new[] { prep.AddHours(16), scope.RawEnd.AddHours(-3) }.Min();
        CandleSeries Slice(string name, DateTimeOffset from, DateTimeOffset until)
        {
            var series = frames[name];
            return new(series.ProviderId, series.Symbol, series.Timeframe,
                series.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc <= until));
        }
        var market = new NasdaqV4Market(scope.DatasetId, day, digest,
            Slice("H4", scope.RawStart.AddHours(-3), end), Slice("H1", prep.AddHours(-15), prep),
            Slice("M5", prep.AddHours(-6), end), Slice("M1", prep.AddHours(-6), limit));
        var horizon = end;
        foreach (var c in market.M1.Candles.Where(c => c.OpenTimeUtc >= end))
        {
            if (c.OpenTimeUtc != horizon || c.CloseTimeUtc != horizon.AddMinutes(1)) break;
            horizon = c.CloseTimeUtc;
        }
        foreach (var window in new[] { NasdaqV4Window.AuditedWindow, NasdaqV4Window.Research })
        {
            var through = prep.AddMinutes(window == NasdaqV4Window.AuditedWindow ? 179 : 209);
            var minutes = (int)(through - prep.AddHours(-6)).TotalMinutes;
            var missing = market.H1.Candles.Count != 15 ? "MissingH1" :
                market.M5.Candles.Count(c => c.CloseTimeUtc <= through) != minutes / 5 ? "MissingM5" :
                market.M1.Candles.Count(c => c.CloseTimeUtc <= through) != minutes ? "MissingM1" : null;
            if (missing != null)
            {
                foreach (var objective in Enum.GetValues<NasdaqV4Objective>())
                    yield return new(day, digest, horizon, window, objective, 0, 0, missing, new(null, [], missing, null), false, []);
                continue;
            }
            var report = NasdaqIntegratedV4.Replay(market, window, horizon,
                context => NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, context, digest));
            foreach (var run in report.Runs) yield return NasdaqV4Economics.Observe(report, run);
        }
    }
}
