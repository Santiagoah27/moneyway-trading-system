using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;
using static MoneyWay.Worker.NasdaqRetrospectiveDevelopmentCommand;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private const string Study = "nasdaq-m5-causal-structural-memory-independent-trigger-v1";
    private const string StudySeal = "c1d51d00e6dc811a15f48119febfd80c2803b22f55c5a189be45ea20467f0ee7";
    private const string September = "a78793fce4ec5ccfb42d760fedab3601c2566d4ab3cef8e4bf5516c55bd0ee43";

    private static IEnumerable<(NasdaqRetrospectiveScope Scope, Packet Data)> Population()
    {
        var root = Environment.GetEnvironmentVariable("MONEYWAY_BINDING_DEVELOPMENT_ROOT")!;
        var population = JsonSerializer.Deserialize<JsonElement>(Read(Document("nasdaq-integrated-development-v1.json"), Seal))
            .GetProperty("population").Deserialize<Dataset[]>(Json)!;
        foreach (var dataset in population)
        {
            var packet = JsonSerializer.Deserialize<Packet>(NasdaqEvidenceSources.ReadPinned(
                Path.Combine(root, dataset.Path), dataset.PacketSha256), Json)!;
            ValidateIdentity(packet);
            Assert.Equal(dataset.Sessions, packet.Sessions);
            foreach (var f in packet.Frames)
                Assert.Equal(dataset.Sources[f.Timeframe], new NasdaqRetrospectiveSourcePin(f.OriginalSha256, f.MetadataSha256));
            yield return (NasdaqRetrospectiveAuthorization.Load().Resolve(dataset.PacketSha256, packet.Sessions), packet);
        }
        foreach (var block in VerifiedBlocks()) yield return (block.Scope, block.Packet);
    }

    private sealed record Observation(string Key, string Category, H4ResearchDirection? Side,
        DateTimeOffset Cross, string Progress, int Revisions, DateTimeOffset? Confirmation,
        int ScEvents, int Inversions, M5MemorySnapshot Memory, M5BranchEvidence Independent,
        NasdaqM5CausalMemory.Factor[] Factors);

    private static Observation InspectKey(NasdaqIntegratedTrace trace, string key, NasdaqObservedCandle[] rows, string hash)
    {
        var history = trace.Steps.SelectMany(step => step.References.Where(r => r.CandidateId == key)).ToArray();
        var lane = history.FirstOrDefault(r => r.Replacement is { Compatible: true, Claims.Count: > 0 }) ?? history[^1];
        var cross = lane.Crossing!;
        var memory = NasdaqM5CausalMemory.Remember(trace.Day, cross, lane.Direction == H4ResearchDirection.Sell, rows, hash);
        var decision = lane.Replacement is { Compatible: true, Claims.Count: > 0 } a ? a : null;
        var at = decision?.Arbitration.AsOfUtc;
        var limit = at ?? (lane.Replacement != null ? lane.Replacement.Arbitration.AsOfUtc : trace.Steps[^1].AsOfUtc);
        var fork = NasdaqM5CausalMemory.Inspect(trace.Day, lane.Category, cross, rows, limit, hash, lane.Replacement?.Anchor);
        var factors = NasdaqM5CausalMemory.Compare(lane, memory, fork);
        Assert.False(fork.EntryAuthorized || fork.CanonicalAdmissionPermitted || fork.OperationalSignal);
        Assert.All(factors, x => Assert.False(x.EntryAuthorized || x.CanonicalAdmissionPermitted));
        Assert.All(fork.Inversions, z => Assert.True(z.Formation < z.Inversion && z.Inversion == fork.At));
        // Independent replay truncated at its first terminal cut must give the same evidence.
        var bounded = rows.Where(r => r.AvailableAtUtc <= fork.At).ToArray();
        Assert.Equal(JsonSerializer.Serialize(fork, Json), JsonSerializer.Serialize(
            NasdaqM5CausalMemory.Inspect(trace.Day, lane.Category, cross, bounded, fork.At, hash, lane.Replacement?.Anchor), Json));
        Assert.Equal(JsonSerializer.Serialize(memory, Json), JsonSerializer.Serialize(
            NasdaqM5CausalMemory.Remember(trace.Day, cross, lane.Direction == H4ResearchDirection.Sell, bounded, hash), Json));
        return new(key, lane.Category, lane.Direction, cross.AvailableAtUtc, lane.Progress, history.Count(r => r.Replaced), at,
            decision?.Arbitration.StructuralChanges.Count ?? 0, decision?.Arbitration.Inversions.Count ?? 0, memory, fork, factors);
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void M5FactorialDevelopment()
    {
        Read(Document(Study + "-protocol.md"), StudySeal);
        var expected = new[] { Read(Document(Name + ".ndjson"), Control), Read(Document(Extension + ".ndjson"), September) }
            .SelectMany(s => s.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            .Select(s => JsonSerializer.Deserialize<JsonElement>(s)).Where(d => d.TryGetProperty("day", out _))
            .ToDictionary(d => d.GetProperty("day").Deserialize<DateOnly>());
        var lines = new List<string>();
        var all = new List<Observation>();
        var samples = new List<Sample>();
        foreach (var (scope, data) in Population())
        {
            var frames = data.Frames.ToDictionary(f => f.Timeframe, f => Project(f, 3, scope));
            foreach (var day in scope.Sessions)
            {
                var baseline = expected[day];
                var hash = baseline.GetProperty("hash").GetString()!;
                if (scope.PacketSha256 != null) Assert.Equal(scope.PacketSha256, hash);
                else Assert.Equal("6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b", hash);
                var prep = NasdaqRetrospectiveScope.Preparation(day);
                var horizon = baseline.GetProperty("horizon").GetDateTimeOffset();
                var rows = frames.Where(f => f.Key != "H4").SelectMany(f => f.Value.Candles.Where(c =>
                    c.OpenTimeUtc >= prep.AddHours(f.Key == "H1" ? -15 : -6) &&
                    c.CloseTimeUtc <= (f.Key == "H1" ? prep : prep.AddMinutes(210))).Select(c =>
                    new NasdaqObservedCandle(c, c.CloseTimeUtc, $"{f.Key}/{c.OpenTimeUtc.AddHours(3).ToUnixTimeSeconds()}"))).ToArray();
                Observation[]? observations = null;
                var results = new List<object>();
                foreach (var (arm, report, trace, post) in Replay(day, scope, hash, frames, horizon))
                {
                    Assert.True(JsonElement.DeepEquals(baseline.GetProperty("cuts"), JsonSerializer.SerializeToElement(report.Cuts, Json)));
                    observations ??= report.Cuts.Select(c => InspectKey(trace, c.Gate.Key, rows, hash)).ToArray();
                    var run = report.Runs.Single(r => r.Policy == NasdaqH4Policy.Contextual);
                    var control = baseline.GetProperty("runs").EnumerateArray().Single(r =>
                        r.GetProperty("arm").GetString() == arm.ToString() && r.GetProperty("policy").GetString() == "Contextual");
                    var lanes = NasdaqIntegratedComparisonV3Tests.ProjectArm(run.Reservation.Control, trace, post)
                        .GetProperty("rows").EnumerateArray().ToArray();
                    var description = Describe(arm, run, run, lanes, observations.Length);
                    Assert.True(JsonElement.DeepEquals(control, JsonSerializer.SerializeToElement(description, Json)));
                    foreach (var item in observations)
                    {
                        var lane = lanes.Single(l => l.GetProperty("key").GetString() == item.Key);
                        Assert.All(item.Factors, f =>
                        {
                            Assert.Equal(lane.GetProperty("structural").GetBoolean(), f.Structural);
                            Assert.Equal(lane.GetProperty("resolved").GetBoolean(), f.Resolved);
                            Assert.Equal(lane.GetProperty("confirmed").GetBoolean(), item.Confirmation != null);
                        });
                    }
                    results.Add(new { description, milestones = lanes.Select(l => new
                    {
                        key = l.GetProperty("key"), fvg = l.GetProperty("fvg"), pullback = l.GetProperty("pullback"),
                        aligned = l.GetProperty("aligned"), geometry = l.GetProperty("geometry")
                    }) });
                    samples.Add(new(day, arm, run.Policy, run.Contexts, run.Result?.Outcome));
                }
                Assert.NotNull(observations);
                all.AddRange(observations);
                lines.Add(JsonSerializer.Serialize(new { day, hash, horizon, observations, sharedDownstream = results }, Json));
            }
        }
        Assert.Equal(75, lines.Count);
        Assert.Equal(152, all.Select(x => x.Key).Distinct().Count());
        Assert.Equal(48, all.Count(x => x.Progress == "StructuralAvailabilityUnavailable"));
        Assert.Equal(2, all.Count(x => x.Progress == "OrderingUnresolved"));
        Assert.Equal(102, all.Count(x => x.Factors[0].Structural));
        Assert.Equal(87, all.Count(x => x.Confirmation != null));
        Assert.Equal(51, all.Count(x => x.Factors[0].Resolved));
        Assert.Equal(-1m, samples.Single(s => s.Day == new DateOnly(2026, 9, 4) && s.Arm == NasdaqIntegratedArm.C).Outcome!.GrossR);
        var economics = samples.GroupBy(s => s.Arm).Select(g => new { arm = g.Key,
            total = IntegratedEconomics.Measure(g.Select(s => (s.Day, s.Outcome))) });
        lines.Add(JsonSerializer.Serialize(new { StudySeal, Control, September, economics }, Json));
        var text = string.Join('\n', lines) + "\n";
        var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        output.WriteLine("M5 factorial LF SHA-256 " + digest);
        var path = Document(Study + ".ndjson");
        if (Environment.GetEnvironmentVariable("MONEYWAY_M5_FACTORIAL_EXPORT") == "1")
        {
            using var file = new FileStream(path, FileMode.CreateNew);
            file.Write(Encoding.UTF8.GetBytes(text));
        }
        else Assert.Equal(Read(path, digest), text);
    }
}
