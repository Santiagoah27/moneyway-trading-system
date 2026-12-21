using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Worker;
using static MoneyWay.Worker.NasdaqRetrospectiveDevelopmentCommand;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqH4LineageDevelopmentTests(Xunit.Abstractions.ITestOutputHelper output)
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

    private const string Name = "nasdaq-h4-structural-reference-lineage-v1";

    private static string Hash(string text) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private static object Snapshot(H4LineageReport r)
    {
        var source = r.Control.Control;
        return new
        {
            source.RequiredBars, source.Blocker, r.Control.MissingOpensUtc, r.Control.DuplicateOpensUtc,
            a0 = source.Directions, r.A, r.B, r.C, original = r.Control.Conflict, r.Conflict, r.IndependentOpposition,
            profiles = r.Control.Profiles.Select(p =>
            {
                var structure = p.HistoricalStructure;
                var vertices = new[] { structure.CurrentHigh, structure.CurrentLow }
                    .OfType<H4ConfirmedPivot>().Select(v => r.Pivots.Single(x => x.Profile == v.LeftBars &&
                        x.FormedUtc == v.ExtremeOpenUtc && x.Side == v.Kind).Key).ToArray();
                var dependencies = r.Links.Select((l, index) => new { l, index }).Where(item =>
                    item.l.Candidates.Append(item.l.BrokenKey).Intersect(vertices).Any()).Select(item => item.index);
                return new { structure.Profile.LeftBars, structure.Classification, p.Validity, vertices, dependencies,
                    p.Contributions, loss = p.Protection?.InvalidatingCandleId };
            }),
            r.Pivots, r.Links, r.Relations
        };
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void ReplayEveryFrozenCut()
    {
        var docs = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../..", "docs/research"));
        string Read(string file) => File.ReadAllText(Path.Combine(docs, file)).Replace("\r\n", "\n");
        var seal = Hash(Read(Name + "-protocol.md"));
        Assert.Equal("752f015d3b1e61c00b52b16d786350af65ae2575987852547ee712070675ec72", seal);
        var prior = Read("nasdaq-h4-scenario-structural-validity-v1.ndjson");
        Assert.Equal("98dd7e7b0dbb82ed728a7fd30c5a0c5b66d018c7f818295d67844121336f3cf4", Hash(prior));
        var days = prior.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => JsonSerializer.Deserialize<JsonElement>(line))
            .ToDictionary(row => row.GetProperty("day").Deserialize<DateOnly>());
        var keys = new HashSet<string>();
        var lines = new List<string>();
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        var number = 0;
        foreach (var (dataset, day, source) in Sources(days.Keys.ToHashSet()))
        {
            var previous = days[day];
            var packet = dataset.PacketSha256;
            Assert.Equal(packet, previous.GetProperty("packet").GetString());
            var contexts = new SortedDictionary<DateTimeOffset, object>();
            var comparisons = new List<object>();
            object Cut(DateTimeOffset at, NasdaqH4DirectionProbe? probe, JsonElement expected)
            {
                var (window, episode) = NasdaqH4ReceiptCompatibility.Compare(day, at,
                    H4ClockBasis.DevelopmentNominalPlusThree, source.Where(r => r.Observation.AvailableAtUtc <= at)
                        .ToArray(), packet, null);
                Assert.Equal(expected.GetProperty("close").GetDateTimeOffset(), window.ExpectedCloseUtc);
                var reports = new[] { window, episode }.Select((control, index) =>
                {
                    var r = NasdaqH4StructuralReferenceLineage.Evaluate(dataset.DatasetId, day, control, at, probe);
                    Assert.False(r.GrantsStrategicProgression || r.OperationalSignal || r.CanonicalAdmissionPermitted);
                    var baseline = expected.GetProperty("results")[index];
                    Assert.Equal(baseline.GetProperty("a").GetString(), r.Control.ProbeB.ToString());
                    Assert.Equal(baseline.GetProperty("c").GetString(), r.ProbeA.ToString());
                    Assert.Equal(probe, r.Control.VisibleProbe);
                    Assert.All(r.A, side => Assert.Contains(side, r.C));
                    Assert.All(r.Links, l => Assert.True(l.AvailableUtc <= at &&
                        (l.LossKnownUtc is null || l.LossKnownUtc <= at)));
                    return r;
                }).ToArray();
                var snapshot = reports.Select(Snapshot).ToArray();
                if (!contexts.TryAdd(window.ExpectedCloseUtc, snapshot))
                    Assert.Equal(JsonSerializer.Serialize(contexts[window.ExpectedCloseUtc], options),
                        JsonSerializer.Serialize(snapshot, options));
                return new { close = window.ExpectedCloseUtc, results = reports.Select(r =>
                    new { a0 = r.Control.ProbeB, a = r.ProbeA, b = r.ProbeB, c = r.ProbeC }) };
            }
            var preparation = Cut(NasdaqRetrospectiveScope.Preparation(day), null, previous.GetProperty("preparation"));
            var cuts = previous.GetProperty("comparisons").EnumerateArray().ToArray();
            foreach (var group in cuts.GroupBy(c => c.GetProperty("id").GetString()!))
            {
                Assert.True(keys.Add(group.Key));
                var cross = Assert.Single(group, c => c.GetProperty("stage").GetString() == "Cross");
                var side = cross.GetProperty("side").Deserialize<H4ResearchDirection>(options);
                var probe = new NasdaqH4DirectionProbe(side, cross.GetProperty("at").GetDateTimeOffset(), group.Key);
                foreach (var cut in group)
                {
                    var at = cut.GetProperty("at").GetDateTimeOffset();
                    var stage = cut.GetProperty("stage").GetString();
                    var comparison = Cut(at, stage == "Preparation" ? null : probe, cut.GetProperty("comparison"));
                    comparisons.Add(new { id = group.Key, side, stage, at, comparison });
                    number++;
                }
            }
            lines.Add(JsonSerializer.Serialize(new { candidate = H4LineageReport.Id, seal, dataset.DatasetId, day, packet,
                clock = H4ClockBasis.DevelopmentNominalPlusThree, preparation, contexts, comparisons }, options));
        }
        Assert.Equal(64, lines.Count);
        Assert.Equal(136, keys.Count);
        Assert.Equal(385, number);
        var text = string.Join('\n', lines) + "\n";
        var hash = Hash(text);
        output.WriteLine("Lineage LF SHA-256 " + hash);
        var path = Path.Combine(docs, Name + ".ndjson");
        if (Environment.GetEnvironmentVariable("MONEYWAY_LINEAGE_EXPORT") == "1")
        {
            using var stream = new FileStream(path, FileMode.CreateNew);
            stream.Write(Encoding.UTF8.GetBytes(text));
        }
        else
        {
            var frozen = Read(Name + ".ndjson");
            Assert.Equal(Hash(frozen), hash);
            Assert.Equal(frozen, text);
        }
    }
}
