using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Worker;
using static MoneyWay.Worker.NasdaqRetrospectiveDevelopmentCommand;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private const string Extension = "nasdaq-extended-development-h4-policy-replication-v1";
    private const string ExtensionSeal = "a3b184df68dabd6094ffd30ed6854b3531223e8f3b2bc6aeb756e75f597308ee";
    private const string Control = "9f73865ef3b936c623de8f6d207417dc462f406a53d5a7d613a05ea0af57b6f2";

    private sealed record Inventory(DateOnly Day, int Offset, Dictionary<string, long[]> MissingRawOpenings,
        bool Intraday, DateTimeOffset Horizon, DateTimeOffset Limit);

    private static string Document(string file) =>
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../..", "docs/research", file));

    private static JsonElement ExtensionProtocol() =>
        JsonSerializer.Deserialize<JsonElement>(Read(Document(Extension + "-protocol.json"), ExtensionSeal));

    [Fact]
    public void SeptemberScopesExcludeMentorDayAndPreviousDevelopmentIncludingWarmup()
    {
        var registry = NasdaqRetrospectiveAuthorization.Load();
        var blocks = ExtensionProtocol().GetProperty("blocks").Deserialize<NasdaqRetrospectiveScope[]>(Json)!;
        Assert.Equal(new[] { 3, 4, 7, 11, 14, 15, 16, 17, 18, 21, 22 },
            blocks.SelectMany(b => b.Sessions).Select(d => d.Day));
        Assert.True(blocks[0].RawEnd < blocks[1].RawStart);
        var excluded = new DateTimeOffset(2026, 9, 8, 0, 0, 0, TimeSpan.Zero);
        foreach (var b in blocks)
        {
            var scope = registry.SelectPinnedDevelopment(b.DatasetId, b.PacketSha256!);
            Assert.Equal(JsonSerializer.Serialize(b, Json), JsonSerializer.Serialize(scope, Json));
            Assert.All(b.Sessions, day => Assert.True(day is { Year: 2026, Month: 9 }));
            foreach (var prior in registry.Datasets.Append(registry.Legacy).Where(s => s.DatasetId != b.DatasetId))
            {
                Assert.Empty(b.Sessions.Intersect(prior.Sessions));
                Assert.True(b.RawEnd <= prior.RawStart || b.RawStart >= prior.RawEnd);
            }
            foreach (var hours in registry.ClockOffsetsHours.Select(h => h + 5).Prepend(0))
                Assert.True(b.RawEnd.AddHours(-hours) <= excluded || b.RawStart.AddHours(-hours) >= excluded.AddDays(1));
        }
        Assert.Throws<ArgumentException>(() => (blocks[1] with { RawStart = excluded.AddDays(1) })
            .Validate(registry.ClockOffsetsHours, false));
    }

    private static void CheckCoverage(Packet packet, Inventory row, NasdaqRetrospectiveScope scope)
    {
        var prep = NasdaqRetrospectiveScope.Preparation(row.Day).AddHours(row.Offset);
        var end = prep.AddMinutes(210);
        var grid = DateTimeOffset.FromUnixTimeSeconds(prep.ToUnixTimeSeconds() / 14400 * 14400);
        var times = packet.Frames.ToDictionary(f => f.Timeframe, f => f.Bars.Select(b => b.OriginalTime).ToHashSet());
        foreach (var f in packet.Frames)
        {
            Assert.Equal(f.Bars.Length, times[f.Timeframe].Count);
            Assert.True(f.Bars.Select(b => b.OriginalTime).SequenceEqual(times[f.Timeframe].Order()));
            var (start, seconds, count) = f.Timeframe switch
            {
                "H4" => (grid.AddHours(-40), 14400, 10),
                "H1" => (prep.AddHours(-15), 3600, 15),
                "M5" => (prep.AddHours(-6), 300, 114),
                "M1" => (prep.AddHours(-6), 60, 570),
                _ => throw new ArgumentException()
            };
            var missing = Enumerable.Range(0, count).Select(i => start.ToUnixTimeSeconds() + i * seconds)
                .Where(t => !times[f.Timeframe].Contains(t)).ToArray();
            Assert.Equal(row.MissingRawOpenings[f.Timeframe], missing);
        }
        Assert.Equal(row.Intraday, new[] { "H1", "M5", "M1" }.All(f => row.MissingRawOpenings[f].Length == 0));
        var limit = new[] { prep.AddHours(16), scope.RawEnd }.Min();
        Assert.Equal(row.Limit, limit.AddHours(-row.Offset));
        while (end < limit && times["M1"].Contains(end.ToUnixTimeSeconds())) end = end.AddMinutes(1);
        Assert.Equal(row.Horizon, end.AddHours(-row.Offset));
    }

    private static IEnumerable<(NasdaqRetrospectiveScope Scope, Packet Packet, Inventory[] Rows)> VerifiedBlocks()
    {
        var protocol = ExtensionProtocol();
        var root = Path.Combine(Environment.GetEnvironmentVariable("MONEYWAY_BINDING_DEVELOPMENT_ROOT")!, Extension);
        void Verify(string file, string digest) =>
            Assert.Equal(digest, Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(root, file)))));
        Verify("preselection.json", protocol.GetProperty("preselection").GetString()!);
        Verify("coverage.json", protocol.GetProperty("coverageSha256").GetString()!);
        var inventory = protocol.GetProperty("coverage").Deserialize<Inventory[]>(Json)!;
        Assert.Equal(33, inventory.Length);
        var registry = NasdaqRetrospectiveAuthorization.Load();
        var index = 0;
        foreach (var block in protocol.GetProperty("blocks").Deserialize<NasdaqRetrospectiveScope[]>(Json)!)
        {
            var directory = $"block-{++index}";
            var scope = registry.SelectPinnedDevelopment(block.DatasetId, block.PacketSha256!);
            var packet = JsonSerializer.Deserialize<Packet>(NasdaqEvidenceSources.ReadPinned(
                Path.Combine(root, directory, "authorized-retrospective-packet-v1.json"), scope.PacketSha256!), Json)!;
            ValidateIdentity(packet);
            Assert.Equal(scope, registry.Resolve(scope.PacketSha256!, packet.Sessions));
            Assert.Equal(scope.Sessions, packet.Sessions);
            Assert.Equal(4, packet.Frames.Length);
            foreach (var f in packet.Frames)
            {
                Assert.Equal(scope.Sources![f.Timeframe], new NasdaqRetrospectiveSourcePin(f.OriginalSha256, f.MetadataSha256));
                Verify($"{directory}/{f.Timeframe}.npy", f.OriginalSha256);
                Verify($"{directory}/{f.Timeframe}.json", f.MetadataSha256);
            }
            var rows = inventory.Where(r => scope.Sessions.Contains(r.Day)).ToArray();
            foreach (var offset in registry.ClockOffsetsHours)
            {
                var subset = rows.Where(r => r.Offset == offset).ToArray();
                Assert.Equal(scope.Sessions, subset.Select(r => r.Day));
                foreach (var row in subset) CheckCoverage(packet, row, scope);
            }
            yield return (scope, packet, rows);
        }
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void SeptemberCoverageSeparatesClockAndH4Gaps()
    {
        var rows = VerifiedBlocks().SelectMany(b => b.Rows).ToArray();
        Assert.Equal(33, rows.Length);
        Assert.All(rows, r => Assert.Equal(r.Offset == 3, r.Intraday));
        Assert.Equal(new[] { 7, 14, 21 }, rows.Where(r => r.Intraday && r.MissingRawOpenings["H4"].Length > 0)
            .Select(r => r.Day.Day));
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void ReplicateSeptember()
    {
        Read(Document(Name + "-protocol.md"), Protocol);
        var original = Read(Document(Name + ".ndjson"), Control).Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => JsonSerializer.Deserialize<JsonElement>(line)).Where(r => r.TryGetProperty("day", out _)).ToArray();
        Assert.Equal(64, original.Length);
        var lines = new List<string>();
        foreach (var (scope, packet, rows) in VerifiedBlocks())
        {
            var hash = scope.PacketSha256!;
            var frames = packet.Frames.ToDictionary(f => f.Timeframe, f => Project(f, 3, scope));
            foreach (var row in rows.Where(r => r.Offset == 3 && r.Intraday))
            {
                var day = row.Day;
                var runs = new List<object>();
                NasdaqH4PolicyCut[]? cuts = null;
                foreach (var (arm, report, trace, post) in Replay(day, scope, hash, frames, row.Horizon, verifyFuture: true))
                {
                    cuts ??= report.Cuts;
                    Assert.Equal(JsonSerializer.Serialize(cuts, Json), JsonSerializer.Serialize(report.Cuts, Json));
                    var context = report.Runs.Single(r => r.Policy == NasdaqH4Policy.Contextual);
                    var lanes = NasdaqIntegratedComparisonV3Tests.ProjectArm(context.Reservation.Control, trace, post)
                        .GetProperty("rows").EnumerateArray().ToDictionary(l => l.GetProperty("key").GetString()!);
                    Assert.Equal(cuts.Length, lanes.Count);
                    foreach (var cut in cuts)
                    {
                        Assert.All(cut.Membership, t => Assert.True(t.AvailableUtc <= cut.Gate.Cross.AsOfUtc));
                        Assert.Equal(cut.Gate.Cross.AsOfUtc, lanes[cut.Gate.Key].GetProperty("known").GetDateTimeOffset());
                    }
                    foreach (var run in report.Runs)
                    {
                        Assert.False(run.EntryAuthorized || run.CanonicalAdmissionPermitted || run.OperationalSignal);
                        var expected = cuts.Where(c => run.Policy switch
                        {
                            NasdaqH4Policy.Mandatory => c.Gate.Passed,
                            NasdaqH4Policy.ContradictionOnly => c.Gate.Decision != IntegratedH4Decision.Contrary,
                            _ => true
                        }).Select(c => c.Gate.Key);
                        var retained = run.Reservation.Control.Lanes;
                        Assert.Equal(expected.Order(), retained.Select(l => l.Key).Order());
                        foreach (var lane in retained)
                            Assert.Same(context.Reservation.Control.Lanes.Single(l => l.Key == lane.Key), lane);
                        runs.Add(Describe(arm, run, context, retained.Select(l => lanes[l.Key]).ToArray(), cuts.Length));
                    }
                }
                Assert.Equal(6, runs.Count);
                lines.Add(JsonSerializer.Serialize(new { day, scope.DatasetId, hash, row.Horizon, cuts, runs }, Json));
            }
        }
        Assert.Equal(11, lines.Count);
        var september = lines.Select(line => JsonSerializer.Deserialize<JsonElement>(line)).ToArray();
        lines.Add(JsonSerializer.Serialize(new { ExtensionSeal, Control,
            block1 = Metrics(september.Take(3)), block2 = Metrics(september.Skip(3)),
            extension = Metrics(september), joint = Metrics(original.Concat(september)) }, Json));
        var text = string.Join('\n', lines) + "\n";
        var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        output.WriteLine("September LF SHA-256 " + digest);
        var path = Document(Extension + ".ndjson");
        if (Environment.GetEnvironmentVariable("MONEYWAY_SEPTEMBER_EXPORT") == "1")
        {
            using var file = new FileStream(path, FileMode.CreateNew);
            file.Write(Encoding.UTF8.GetBytes(text));
        }
        else Assert.Equal(Read(path, digest), text);
    }

    private static object Metrics(IEnumerable<JsonElement> days)
    {
        var samples = days.SelectMany(d => d.GetProperty("runs").EnumerateArray().Select(r => new Sample(
            d.GetProperty("day").Deserialize<DateOnly>(), r.GetProperty("arm").Deserialize<NasdaqIntegratedArm>(Json),
            r.GetProperty("policy").Deserialize<NasdaqH4Policy>(Json),
            r.GetProperty("contexts").Deserialize<IntegratedH4Decision[]>(Json)!,
            r.GetProperty("decision").GetProperty("outcome").Deserialize<NasdaqResearchSimulationOutcome>(Json))));
        return samples.GroupBy(s => new { s.Arm, s.Policy }).Select(g => new
        {
            g.Key, total = IntegratedEconomics.Measure(g.Select(s => (s.Day, s.Outcome))),
            byContext = g.GroupBy(s => string.Join(",", s.Contexts)).Select(c => new
                { labels = c.Key, total = IntegratedEconomics.Measure(c.Select(s => (s.Day, s.Outcome))) })
        });
    }
}
