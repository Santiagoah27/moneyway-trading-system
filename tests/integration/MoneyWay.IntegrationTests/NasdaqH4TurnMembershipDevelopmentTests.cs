using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Worker;
using static MoneyWay.Worker.NasdaqRetrospectiveDevelopmentCommand;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqH4TurnMembershipDevelopmentTests(Xunit.Abstractions.ITestOutputHelper output)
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

    private const string Name = "nasdaq-h4-causal-structural-turn-membership-v1";

    private static string Hash(string text) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private static object Snapshot(H4TurnReport r)
    {
        var source = r.Baseline.Control.Control;
        return new
        {
            source.RequiredBars, source.Blocker, r.Baseline.Control.MissingOpensUtc,
            a0 = source.Directions, r.Baseline.A, r.Baseline.B, r.Baseline.C, r.E, r.F,
            r.PriorOpposition, r.IndependentOpposition,
            sources = source.Sources.Select(s => new { s.Observation.EvidenceId,
                s.Observation.Candle.OpenTimeUtc, s.Observation.Candle.CloseTimeUtc, s.Observation.AvailableAtUtc,
                s.Observation.Candle.Open, s.Observation.Candle.High, s.Observation.Candle.Low, s.Observation.Candle.Close }),
            turns = r.Turns.Select(t =>
            {
                var old = r.Baseline.Links[t.Link];
                return new { t.Link, old.Profile, previous = old.State, old.BrokenKey, old.ProtectionKey,
                    t.Direction, t.Pivot, t.CorrectionStart, t.Break, t.PivotConfirmedUtc, t.PivotKnownUtc,
                    t.AvailableUtc, t.Membership, t.Uncertainty, t.Routes, t.Rejections, t.Live };
            }),
            r.Edges
        };
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void ReplayEveryFrozenCut()
    {
        var docs = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../..", "docs/research"));
        string Read(string file) => File.ReadAllText(Path.Combine(docs, file)).Replace("\r\n", "\n");
        var seal = Hash(Read(Name + "-protocol.md"));
        Assert.Equal("6efe6d748c8efc0a27991a6b52b18a6db5563d95379e3d0408aa417040a00d03", seal);
        var prior = Read("nasdaq-h4-structural-reference-lineage-v1.ndjson");
        Assert.Equal("08b1b9e26b1628ad6af48b5b5c56c7fc283f77d97504e063b362fb4fb43542ff", Hash(prior));
        Assert.Equal(777127, Encoding.UTF8.GetByteCount(prior));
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
                    var r = NasdaqH4CausalStructuralTurnMembership.Evaluate(dataset.DatasetId, day, control, at, probe);
                    Assert.False(r.GrantsStrategicProgression || r.OperationalSignal || r.CanonicalAdmissionPermitted);
                    var baseline = expected.GetProperty("results")[index];
                    Assert.Equal(baseline.GetProperty("a0").GetString(), r.Baseline.Control.ProbeB.ToString());
                    Assert.Equal(baseline.GetProperty("a").GetString(), r.Baseline.ProbeA.ToString());
                    Assert.Equal(baseline.GetProperty("b").GetString(), r.Baseline.ProbeB.ToString());
                    Assert.Equal(baseline.GetProperty("c").GetString(), r.Baseline.ProbeC.ToString());
                    Assert.Equal(probe, r.Baseline.Control.VisibleProbe);
                    Assert.All(r.Turns, t =>
                    {
                        Assert.True(t.AvailableUtc <= at);
                        foreach (var route in t.Routes)
                        {
                            Assert.True(route.Origin.KnownUtc <= t.AvailableUtc && route.Turn.KnownUtc <= t.AvailableUtc);
                            Assert.All(route.Turn.Members, m => Assert.True(m <= t.Break));
                            Assert.True(route.BodyLoss is null || route.BodyLoss > t.Break);
                        }
                    });
                    return r;
                }).ToArray();
                var snapshot = reports.Select(Snapshot).ToArray();
                if (!contexts.TryAdd(window.ExpectedCloseUtc, snapshot))
                    Assert.Equal(JsonSerializer.Serialize(contexts[window.ExpectedCloseUtc], options),
                        JsonSerializer.Serialize(snapshot, options));
                return new { close = window.ExpectedCloseUtc, results = reports.Select(r =>
                    new { a0 = r.Baseline.Control.ProbeB, a = r.Baseline.ProbeA, b = r.Baseline.ProbeB,
                        c = r.Baseline.ProbeC, e = r.ProbeE, f = r.ProbeF }) };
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
            lines.Add(JsonSerializer.Serialize(new { candidate = H4TurnReport.Id, seal, dataset.DatasetId, day, packet,
                clock = H4ClockBasis.DevelopmentNominalPlusThree, preparation, contexts, comparisons }, options));
        }
        Assert.Equal(64, lines.Count);
        Assert.Equal(136, keys.Count);
        Assert.Equal(385, number);
        var text = string.Join('\n', lines) + "\n";
        var hash = Hash(text);
        output.WriteLine("Turn membership LF SHA-256 " + hash);
        var path = Path.Combine(docs, Name + ".ndjson");
        if (Environment.GetEnvironmentVariable("MONEYWAY_TURN_EXPORT") == "1")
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
