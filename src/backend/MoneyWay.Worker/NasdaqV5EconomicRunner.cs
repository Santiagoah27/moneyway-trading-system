using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Worker.NasdaqRetrospectiveDevelopmentCommand;

namespace MoneyWay.Worker;

// Offline research adapter only. No service registration, operational command or independent reader.
internal sealed record V5DevelopmentPermit(NasdaqEvidenceExposure Exposure, string Population, string PopulationSha256,
    string Engine, string FreezeSha256, string ProtocolSha256, bool ReadAllowed, bool SpecificRelease);

internal static class NasdaqV5EconomicRunner
{
    private const string Doc = "docs/research/nasdaq-integrated-v5-independent-economics-v1";
    private const string Freeze = "docs/research/nasdaq-integrated-v5-causal-lifecycle-v1-freeze.json";
    private const string Population = "docs/research/nasdaq-integrated-v4-independent-economics-v1-configuration.json";
    internal const string FreezeSha256 = "6cc2744dad2a32a007ed7b37d15d2ba893b939dd9c47e6eab0da71dac6faad77";
    internal const string ProtocolSha256 = "50ae82962e65d557ffdd35abb8ea7a2cf85d8fed626d06a6973fa5e08856c85d";
    internal const string InventorySha256 = "036cfcdfcb5ae277545a4c2dacdaedf324235bbd8ef8f52d84455589fdff70d0";
    internal static readonly V5DevelopmentPermit Development = new(NasdaqEvidenceExposure.Development,
        "Development75", NasdaqV4EconomicRunner.ConfigurationSha256, NasdaqIntegratedV5.Id, FreezeSha256,
        ProtocolSha256, true, true);
    private const string Root = "C:/MoneyWay/session";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private sealed record Dataset(string DatasetId, DateTimeOffset RawStart, DateTimeOffset RawEnd,
        DateOnly[] Sessions, string PacketSha256, Dictionary<string, NasdaqRetrospectiveSourcePin> Sources, string Path);

    // Neither caller-supplied paths nor a new independent registry are supported.
    internal static byte[] Run(V5DevelopmentPermit permit, Func<string, string> metadata,
        Action<DateOnly, string, QualityArm>? verifyDevelopment = null)
    {
        if (permit != Development)
            throw new UnauthorizedAccessException("Only the pinned Development scope is readable.");
        string Check(string file, string expected)
        {
            var value = metadata(file).Replace("\r\n", "\n");
            if (Digest(Encoding.UTF8.GetBytes(value)) != expected)
                throw new InvalidDataException($"Changed seal for {file}.");
            return value;
        }
        var frozen = JsonSerializer.Deserialize<JsonElement>(Check(Freeze, FreezeSha256));
        var config = JsonSerializer.Deserialize<JsonElement>(Check(Population, permit.PopulationSha256));
        Check(Doc + "-protocol.md", ProtocolSha256);
        var inventory = JsonSerializer.Deserialize<JsonElement>(Check(Doc + "-inventory.json", InventorySha256));
        var code = frozen.GetProperty("code");
        foreach (var pins in new[] { code.GetProperty("additions"), code.GetProperty("dependencies"),
                     config.GetProperty("artifacts") })
            foreach (var pin in pins.EnumerateObject()) Check(pin.Name, pin.Value.GetString()!);
        Check("src/backend/MoneyWay.Application/Research/Nasdaq/NasdaqDemoExecutionCosts.cs",
            "b153a607cc5dc2435a574a024842100736b67ff399f823a79f11ee4f08000d49");
        var labels = frozen.GetProperty("configurations").EnumerateArray().Select(c => c.GetProperty("id").GetString()!).ToArray();
        var controls = frozen.GetProperty("controls").Deserialize<string[]>()!;
        if (frozen.GetProperty("id").GetString() != permit.Engine || frozen.GetProperty("independentAccessAuthorized").GetBoolean() ||
            config.GetProperty("access").GetString() != "DevelopmentOnly" ||
            config.GetProperty("engine").GetString() != "c14992da34632a594dca32c670cfa56d4301b939" ||
            labels.Length != 24 || controls.Length != 4 || controls.Any(c => !c.StartsWith(NasdaqIntegratedV4.Id + "/", StringComparison.Ordinal)) ||
            !labels.ToHashSet().SetEquals(Enum.GetValues<NasdaqV4Window>().SelectMany(NasdaqIntegratedV5.Matrix).Select(c => c.Id)))
            throw new InvalidDataException("Unrecognized engines or configuration matrix.");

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
        var proposed = NasdaqV4EconomicRunner.ProposedDates();
        if (inventory.GetProperty("authorized").GetBoolean() || !proposed.SequenceEqual(inventory.GetProperty("dates").Deserialize<DateOnly[]>()!) ||
            pending.GetProperty("authorized").GetBoolean() || proposed.Length != pending.GetProperty("weekdays").GetInt32() ||
            Digest(Encoding.UTF8.GetBytes(string.Concat(proposed.Select(d => FormattableString.Invariant($"{d:yyyy-MM-dd}\n"))))) !=
                pending.GetProperty("datesSha256").GetString())
            throw new InvalidDataException("Proposal is metadata only.");
        NasdaqV4EconomicRunner.CheckDisjoint(pending.GetProperty("rawStart").GetDateTimeOffset(), pending.GetProperty("rawEnd").GetDateTimeOffset(),
            proposed, []);

        var ledger = new List<V5EconomicRow>();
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
                ledger.AddRange(Replay(scope, dataset.PacketSha256, date, frames, verifyDevelopment));
        }

        var ordered = dates.Order().ToArray();
        var plans = new[] { 5, 10 }.Select(n => ResearchBlockPlan.Generate(new(n, 49999, 20261203, 0.01m, 0), ordered)).ToArray();
        var all = ledger.GroupBy(r => r.Label).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
        {
            var row = g.First().Source;
            return NasdaqV5Economics.Measure(new(permit.PopulationSha256, g.Key, "NominalPlusThree",
                row.Window.ToString(), row.Objective.ToString(), ProtocolSha256), ordered, g.OrderBy(r => r.Source.Day).ToArray(), plans);
        }).ToArray();
        if (!labels.Concat(controls).ToHashSet().SetEquals(all.Select(a => a.Id)))
            throw new InvalidDataException("Missing attribution arm.");
        V5EconomicSeries[] Principal(NasdaqV4Window window)
        {
            var group = all.Where(a => a.Rows[0].Source.Window == window).ToArray();
            var pair = NasdaqIntegratedV5.Matrix(window).Where(c => c.PrincipalPair).ToArray();
            return [group.Single(a => controls.Contains(a.Id) && a.Rows[0].Source.Objective == NasdaqV4Objective.B),
                group.Single(a => a.Id == pair.Single(c => c.Target == QualityPolicy.A).Id),
                group.Single(a => a.Id == pair.Single(c => c.Target == QualityPolicy.B).Id)];
        }
        var audited = Principal(NasdaqV4Window.AuditedWindow);
        var research = Principal(NasdaqV4Window.Research);
        var contrasts = new List<object>();
        foreach (var arms in new[] { audited, research })
            foreach (var (l, r) in new[] { (1, 0), (2, 0), (2, 1) })
                contrasts.Add(NasdaqV5Economics.Pair(arms[l], arms[r], plans));
        foreach (var (l, r) in research.Zip(audited)) contrasts.Add(NasdaqV5Economics.Pair(l, r, plans));
        var result = new
        {
            permit, inventorySha256 = InventorySha256, plans = plans.Select(p => new { p.Settings, p.IndexGenerator, p.StartsSha256 }),
            arms = all.Select(a => a.Report), contrasts, verdict = "InconclusiveExposedDevelopment",
            independentEvaluationAuthorized = false, independentEvaluationExecuted = false,
            independentProfitabilityEstablished = false, canonicalAdmissionPermitted = false,
            operationalSignal = false, brokerExecution = false, deploymentAuthorized = false
        };
        return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(result, Json) + "\n");
    }

    private static string Digest(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private static IEnumerable<V5EconomicRow> Replay(NasdaqRetrospectiveScope scope, string digest,
        DateOnly day, Dictionary<string, CandleSeries> frames,
        Action<DateOnly, string, QualityArm>? verifyDevelopment)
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
            if (missing != null) throw new InvalidDataException($"Frozen Development coverage changed: {missing}.");
            var prefixes = new List<NasdaqIntegratedPrefix>();
            var replay = NasdaqIntegratedV5.Replay(market, window, horizon, context =>
            {
                var prefix = NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, context, digest);
                prefixes.Add(prefix);
                return prefix;
            });
            var report = replay.Acquisition;
            if (report.Day != day || report.PacketSha256 != digest || report.AsOfUtc != horizon || report.Window != window ||
                replay.Runs.Length != 12 || replay.Runs.Any(r => r.BrokerExecution || r.CanonicalAdmissionPermitted ||
                    r.EntryAuthorized || r.OperationalSignal || r.Timeline.Any(t => t.AvailableAtUtc > horizon)))
                throw new InvalidDataException("Causal scope or isolation changed.");
            foreach (var route in report.Runs)
            {
                var basis = NasdaqV4Economics.Observe(report, route);
                var original = NasdaqTargetLifecycle.Compare(market, report, route, prefixes.ToArray(),
                    new Dictionary<string, ScOriginBinding>(), null).Arms.Single(a => a.Policy == QualityPolicy.A);
                var label = $"{report.ConfigurationId}/Session-{route.Objective}";
                if (!JsonElement.DeepEquals(JsonSerializer.SerializeToElement(original.Slot, Json),
                        JsonSerializer.SerializeToElement(route.Slot, Json)))
                    throw new InvalidDataException("Changed V4 settlement.");
                verifyDevelopment?.Invoke(day, label, original);
                yield return NasdaqV5Economics.Observe(label, basis, original);
                foreach (var run in replay.Runs.Where(r => r.Configuration.Objective == route.Objective))
                {
                    verifyDevelopment?.Invoke(day, run.Configuration.Id, run.Exit);
                    yield return NasdaqV5Economics.Observe(run.Configuration.Id, basis, run.Exit);
                }
            }
        }
    }
}
