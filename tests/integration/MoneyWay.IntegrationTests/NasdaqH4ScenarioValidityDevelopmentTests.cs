using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Worker;
using static MoneyWay.Worker.NasdaqRetrospectiveDevelopmentCommand;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqH4ScenarioValidityDevelopmentTests
{
    private sealed record Dataset(string DatasetId, string Path, string PacketSha256, DateOnly[] Sessions,
        Dictionary<string, NasdaqRetrospectiveSourcePin> Sources);

    private static IEnumerable<(Dataset Dataset, DateOnly Day, NasdaqH4Source[] Source)> Sources(HashSet<DateOnly> dates)
    {
        var root = Environment.GetEnvironmentVariable("MONEYWAY_BINDING_DEVELOPMENT_ROOT")!;
        var docs = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../..", "docs/research"));
        var protocol = File.ReadAllText(Path.Combine(docs, "nasdaq-integrated-development-v1.json")).Replace("\r\n", "\n");
        Assert.Equal("80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38",
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(protocol))));
        using var document = JsonDocument.Parse(protocol);
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        json.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        var population = document.RootElement.GetProperty("population").Deserialize<Dataset[]>(json)!;
        foreach (var dataset in population.Where(d => d.Sessions.Any(dates.Contains)))
        {
            var hash = dataset.PacketSha256;
            var packet = JsonSerializer.Deserialize<Packet>(NasdaqEvidenceSources.ReadPinned(
                Path.Combine(root, dataset.Path), hash), json)!;
            ValidateIdentity(packet);
            var scope = NasdaqRetrospectiveAuthorization.Load().Resolve(hash, packet.Sessions);
            Assert.Equal(dataset.Sessions, packet.Sessions);
            var frame = packet.Frames.Single(f => f.Timeframe == "H4");
            Assert.Equal(dataset.Sources["H4"], new NasdaqRetrospectiveSourcePin(frame.OriginalSha256, frame.MetadataSha256));
            var source = Project(frame, 3, scope);
            var rows = source.Candles.Select(c => new NasdaqH4Source(c.OpenTimeUtc.AddHours(3).ToUnixTimeSeconds(),
                new(c, c.CloseTimeUtc, $"H4/{c.OpenTimeUtc.AddHours(3).ToUnixTimeSeconds()}"))).ToArray();
            foreach (var day in dataset.Sessions.Where(dates.Contains).ToArray())
                yield return (dataset, day, rows);
        }
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void SixExposedContextsKeepTheirOriginalEvidenceAndControl()
    {
        var dates = new HashSet<DateOnly>
        {
            new(2026, 7, 3), new(2026, 7, 29), new(2026, 8, 7),
            new(2026, 8, 26), new(2026, 10, 2), new(2026, 10, 7)
        };
        foreach (var (dataset, day, source) in Sources(dates))
        {
            var prep = NasdaqRetrospectiveScope.Preparation(day);
            var rows = source.Where(r => r.Observation.AvailableAtUtc <= prep).ToArray();
            var hash = dataset.PacketSha256;
            var (window, episode) = NasdaqH4ReceiptCompatibility.Compare(day, prep,
                H4ClockBasis.DevelopmentNominalPlusThree, rows, hash, null);
            var fixedCut = NasdaqH4ScenarioValidity.Evaluate(dataset.DatasetId, day, window, prep);
            var extended = NasdaqH4ScenarioValidity.Evaluate(dataset.DatasetId, day, episode, prep);
            foreach (var report in new[] { fixedCut, extended })
            {
                Assert.False(report.GrantsStrategicProgression);
                Assert.Equal(report.Control.Directions, report.DirectionsB);
                Assert.All(report.DirectionsC, side => Assert.Contains(side, report.DirectionsB));
                Assert.All(report.Profiles, profile => Assert.All(profile.Scenarios.Where(e => e.ObservedBreakout),
                    e => Assert.True(e.ReferenceAvailableUtc <= e.Event.ObservationCandle.OpenTimeUtc)));
            }
            switch (day.Month, day.Day)
            {
                case (7, 3):
                    Assert.True(extended.Control.Blocker is not null ||
                        extended.Profiles.Any(p => p.Validity != H4StructuralValidity.Intact));
                    break;
                case (7, 29):
                    Assert.Equal(H4ResearchDirection.Buy, extended.Profiles[0].Control.Persistent.Direction);
                    Assert.Equal(H4ResearchDirection.Sell, extended.Profiles[2].Control.Persistent.Direction);
                    Assert.Equal(H4ConflictOrigin.Concurrent, extended.Conflict);
                    break;
                case (8, 7):
                    Assert.Equal(H4StructureClassification.Mixed, extended.Profiles[1].HistoricalStructure.Classification);
                    Assert.Contains(extended.Profiles[1].Scenarios,
                        e => e.ObservedBreakout && e.Event.Direction == H4ResearchDirection.Buy);
                    break;
                case (8, 26):
                    Assert.Contains(extended.Profiles, p => p.Control.Evidence.StructureState == H4CausalStructureState.Provisional);
                    break;
                case (10, 2):
                    Assert.True(fixedCut.Profiles[0].BreakoutWithoutCompletePairs);
                    Assert.Contains(fixedCut.Profiles[0].Scenarios, e => e.ObservedBreakout &&
                        e.Event.Reference.Price == 30922.2m && e.Event.ObservationCandle.Close == 30944.8m);
                    Assert.Equal(H4StructureClassification.Bullish, extended.Profiles[1].HistoricalStructure.Classification);
                    break;
                case (10, 7):
                    var broken = extended.Profiles[0];
                    Assert.Equal(H4StructureClassification.Bullish, broken.HistoricalStructure.Classification);
                    Assert.Equal(H4StructuralValidity.Broken, broken.Validity);
                    Assert.Contains(broken.Scenarios, e => e.ObservedBreakout &&
                        e.Event.Reference.Price == 31094m && e.Event.ObservationCandle.Close == 31043.5m);
                    Assert.Equal(H4Compatibility.ConflictingEvidence, extended.Control.Compatibility);
                    break;
            }
            dates.Remove(day);
        }
        Assert.Empty(dates);
    }

    private static object Snapshot(H4ScenarioValidityReport report) => new
    {
        report.Control.RequiredBars, report.Control.Blocker, report.MissingOpensUtc, report.DuplicateOpensUtc,
        a = report.Control.Directions, b = report.DirectionsB, c = report.DirectionsC, report.Conflict,
        profiles = report.Profiles.Select(p => new
        {
            p.HistoricalStructure.Profile.LeftBars, p.HistoricalStructure.Status, p.HistoricalStructure.Classification,
            p.ScenarioGate, p.BreakoutWithoutCompletePairs, p.Validity, loss = p.Protection?.InvalidatingCandleId,
            protectionOpen = p.Protection?.Pivot.ExtremeOpenUtc, p.Contributions,
            events = p.Scenarios.Select(e => new
            {
                e.CandleId, e.Event.Kind, e.Event.Direction, e.Event.Reference.ExtremeOpenUtc,
                pivotKind = e.Event.Reference.Kind, e.Event.Reference.Price, e.ReferenceAvailableUtc,
                e.AvailableUtc, e.AtLatestClose, e.OrderingUnresolved, e.Exclusion
            })
        })
    };

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void CompareFrozenDevelopmentPopulation()
    {
        var docs = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../..", "docs/research"));
        var prior = File.ReadAllText(Path.Combine(docs, "nasdaq-directional-models-v1-paired.ndjson")).Replace("\r\n", "\n");
        Assert.Equal("04429def04e407b4b567d46df7d8e6671f0cd4449f41c9297ac80370669ecb6b",
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(prior))));
        var days = prior.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => JsonSerializer.Deserialize<JsonElement>(line))
            .ToDictionary(row => row.GetProperty("day").Deserialize<DateOnly>());
        var keys = new HashSet<string>();
        var output = new List<string>();
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        var empty = 0;
        foreach (var (dataset, day, source) in Sources(days.Keys.ToHashSet()))
        {
            var packet = dataset.PacketSha256;
            var previous = days[day];
            Assert.Equal(packet, previous.GetProperty("packet").GetString());
            var prep = NasdaqRetrospectiveScope.Preparation(day);
            var contexts = new SortedDictionary<DateTimeOffset, object>();
            var comparisons = new List<object>();
            object Cut(DateTimeOffset at, NasdaqH4DirectionProbe? probe)
            {
                Assert.True(at >= prep);
                var (window, episode) = NasdaqH4ReceiptCompatibility.Compare(day, at,
                    H4ClockBasis.DevelopmentNominalPlusThree, source.Where(r =>
                        r.Observation.AvailableAtUtc <= at).ToArray(), packet, null);
                var reports = new[] { window, episode }.Select(control =>
                {
                    var report = NasdaqH4ScenarioValidity.Evaluate(dataset.DatasetId, day, control, at, probe);
                    Assert.False(report.GrantsStrategicProgression || report.OperationalSignal || report.CanonicalAdmissionPermitted);
                    Assert.Equal(probe, report.VisibleProbe);
                    Assert.Equal((control with { Probe = probe }).Compatibility, report.ProbeB);
                    Assert.All(report.DirectionsC, side => Assert.Contains(side, report.DirectionsB));
                    return report;
                }).ToArray();
                var snapshot = reports.Select(Snapshot).ToArray();
                if (!contexts.TryAdd(window.ExpectedCloseUtc, snapshot))
                    Assert.Equal(JsonSerializer.Serialize(contexts[window.ExpectedCloseUtc], options),
                        JsonSerializer.Serialize(snapshot, options));
                return new { close = window.ExpectedCloseUtc, results = reports.Select(r =>
                    new { a = (r.Control with { Probe = probe }).Compatibility, b = r.ProbeB, c = r.ProbeC }) };
            }
            var preparation = Cut(prep, null);
            foreach (var item in previous.GetProperty("paired").EnumerateArray())
            {
                var id = item.GetProperty("candidateId").GetString()!;
                Assert.True(keys.Add(id));
                var side = item.GetProperty("side").Deserialize<H4ResearchDirection>(options);
                var cuts = item.GetProperty("observations").EnumerateArray().ToArray();
                var cross = Assert.Single(cuts, c => c.GetProperty("stage").GetString() == "Cross")
                    .GetProperty("t").GetDateTimeOffset();
                var probe = new NasdaqH4DirectionProbe(side, cross, id);
                foreach (var cut in cuts)
                {
                    var at = cut.GetProperty("t").GetDateTimeOffset();
                    var stage = cut.GetProperty("stage").GetString();
                    Assert.True(stage == "Preparation" ? at == prep : at >= cross);
                    comparisons.Add(new { id, side, stage, at, prior = cut.GetProperty("arms"),
                        comparison = Cut(at, stage == "Preparation" ? null : probe) });
                }
            }
            if (comparisons.Count == 0) empty++;
            output.Add(JsonSerializer.Serialize(new { day, packet, preparation, contexts, comparisons }, options));
        }
        Assert.Equal(1, empty);
        Assert.Equal(64, output.Count);
        Assert.Equal(136, keys.Count);
        var text = string.Join('\n', output) + "\n";
        var path = Path.Combine(docs, "nasdaq-h4-scenario-structural-validity-v1.ndjson");
        if (Environment.GetEnvironmentVariable("MONEYWAY_H4_EXPORT") == "1")
        {
            using var stream = new FileStream(path, FileMode.CreateNew);
            stream.Write(Encoding.UTF8.GetBytes(text));
        }
        else Assert.Equal(File.ReadAllText(path).Replace("\r\n", "\n"), text);
    }
}
