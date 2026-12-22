using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MoneyWay.Application.MarketData.Replay;
using MoneyWay.Application.StrategyDefinitions.Nasdaq;
using MoneyWay.Application.StrategyReplay;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;
using static MoneyWay.Worker.NasdaqRetrospectiveDevelopmentCommand;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private const string Seal = "80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }, MaxDepth = 128
    };

    private sealed record Dataset(string DatasetId, string Path, string PacketSha256, DateOnly[] Sessions,
        Dictionary<string, NasdaqRetrospectiveSourcePin> Sources);

    private static string Read(string path, string seal)
    {
        var content = File.ReadAllText(path).Replace("\r\n", "\n");
        Assert.Equal(seal, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content))));
        return content;
    }

    private const string Name = "nasdaq-h4-contextual-vs-mandatory-filter-v1";
    private const string Protocol = "7c2cb6a9d9444cd31f323b5c9fc27cedead39cf26d2f708dc1a9ad0ca25b3ac7";
    private const string V2 = "31bb3ae05e22e46854d6422c734e65d42438ac1f673ce5a7a3e9101aa9a20c79";
    private const string V3 = "b59e5a8c904cad97a1223e979405882f262e36ae5571b62530124e10743bc267";

    private sealed record Sample(DateOnly Day, NasdaqIntegratedArm Arm, NasdaqH4Policy Policy,
        IntegratedH4Decision[] Contexts, NasdaqResearchSimulationOutcome? Outcome);

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void ComparePolicies()
    {
        var root = Environment.GetEnvironmentVariable("MONEYWAY_BINDING_DEVELOPMENT_ROOT")!;
        var docs = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../..", "docs/research"));
        string P(string file) => Path.Combine(docs, file);
        Read(P(Name + "-protocol.md"), Protocol);
        using var inventory = JsonDocument.Parse(Read(P("nasdaq-integrated-development-v1.json"), Seal));
        var datasets = inventory.RootElement.GetProperty("population").Deserialize<Dataset[]>(Json)!;
        Dictionary<DateOnly, JsonElement> Index(string file, string hash) =>
            Read(P(file + ".ndjson"), hash).Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(l => JsonSerializer.Deserialize<JsonElement>(l)).Where(d => d.TryGetProperty("day", out _))
                .ToDictionary(d => d.GetProperty("day").Deserialize<DateOnly>());
        var v2 = Index("nasdaq-integrated-development-v2", V2);
        var v3 = Index("nasdaq-integrated-v3-causal-comparison-v1", V3);
        var lines = new List<string>();
        var totals = new List<Sample>();
        var controls = Index("nasdaq-causal-convergent-setup-identity-reservation-v1",
            "e606bef7db258a4fbd64007667d0c16fdf701ce5ea34a773fc6951bdb9c3e782");
        var membership = Index("nasdaq-h4-causal-structural-turn-membership-v1",
            "0375e0875ad19941265e47b711c99dfdfaa9b82bc6d04eb36b1e8b64b5cdccf5");
        var alternatives = new HashSet<string>();
        var keys = new HashSet<string>();
        foreach (var dataset in datasets)
        {
            var hash = dataset.PacketSha256;
            var packet = JsonSerializer.Deserialize<Packet>(NasdaqEvidenceSources.ReadPinned(
                Path.Combine(root, dataset.Path), hash), Json)!;
            ValidateIdentity(packet);
            var scope = NasdaqRetrospectiveAuthorization.Load().Resolve(hash, packet.Sessions);
            Assert.Equal(dataset.Sessions, packet.Sessions);
            Assert.Equal(4, packet.Frames.Length);
            foreach (var frame in packet.Frames)
                Assert.Equal(dataset.Sources[frame.Timeframe], new NasdaqRetrospectiveSourcePin(frame.OriginalSha256, frame.MetadataSha256));
            var frames = packet.Frames.ToDictionary(f => f.Timeframe, f => Project(f, 3, scope));
            foreach (var day in dataset.Sessions)
            {
                var prior = v3[day];
                Assert.Equal(hash, prior.GetProperty("hash").GetString());
                Assert.Equal(hash, v2[day].GetProperty("hash").GetString());
                var runs = new List<object>();
                NasdaqH4PolicyCut[]? cuts = null;
                foreach (var (arm, report, _, _) in Replay(day, scope, hash, frames,
                    prior.GetProperty("horizon").GetDateTimeOffset()))
                {
                    cuts ??= report.Cuts;
                    Assert.Equal(JsonSerializer.Serialize(cuts, Json), JsonSerializer.Serialize(report.Cuts, Json));
                    Assert.True(JsonElement.DeepEquals(prior.GetProperty("gates"),
                        JsonSerializer.SerializeToElement(cuts.Select(c => c.Gate), Json)));
                    var baseline = prior.GetProperty("arms")[(int)arm - 1].GetProperty("ab");
                    Assert.True(JsonElement.DeepEquals(v2[day].GetProperty("arms")[(int)arm], baseline));
                    var original = baseline.GetProperty("rows").EnumerateArray().ToArray();
                    var contextual = report.Runs.Single(r => r.Policy == NasdaqH4Policy.Contextual);
                    foreach (var run in report.Runs)
                    {
                        Assert.False(run.EntryAuthorized || run.GrantsStrategicProgression ||
                            run.OperationalSignal || run.CanonicalAdmissionPermitted);
                        var result = run.Result;
                        var lanes = run.Reservation.Control.Lanes;
                        var group = run.Reservation.Group;
                        var cutMap = cuts.ToDictionary(c => c.Gate.Key);
                        var retained = original.Where(row =>
                        {
                            var gate = cutMap[row.GetProperty("key").GetString()!].Gate;
                            return run.Policy switch
                            {
                                NasdaqH4Policy.Mandatory => gate.Passed,
                                NasdaqH4Policy.ContradictionOnly => gate.Decision != IntegratedH4Decision.Contrary,
                                _ => true
                            };
                        }).ToArray();
                        Assert.Equal(retained.Select(r => r.GetProperty("key").GetString()), lanes.Select(l => l.Key));
                        foreach (var (row, lane) in retained.Zip(lanes))
                        {
                            Assert.Same(contextual.Reservation.Control.Lanes.Single(l => l.Key == lane.Key), lane);
                            Assert.Equal(row.GetProperty("terminal").GetString(), lane.Terminal);
                            Assert.True(JsonElement.DeepEquals(row.GetProperty("geometry"),
                                JsonSerializer.SerializeToElement(lane.Entry?.Geometry, Json)));
                        }
                        if (run.Policy != NasdaqH4Policy.ContradictionOnly)
                        {
                            var expected = controls[day].GetProperty("runs").EnumerateArray().Single(r =>
                                r.GetProperty("arm").GetString() == arm.ToString() &&
                                r.GetProperty("filtered").GetBoolean() == (run.Policy == NasdaqH4Policy.Mandatory));
                            Assert.True(JsonElement.DeepEquals(expected.GetProperty("c"),
                                JsonSerializer.SerializeToElement(Decision(result), Json)), day.ToString());
                            Assert.True(JsonElement.DeepEquals(expected.GetProperty("group"),
                                JsonSerializer.SerializeToElement(group, Json)));
                        }
                        if (result?.Outcome?.EntryUtc != null)
                        {
                            Assert.Single(result.Reservation.FirstCandidateIds);
                            Assert.Single(run.Contexts);
                            Assert.NotEmpty(run.FirstOrigins);
                            Assert.Equal(1, result.Outcome.SupportingPathCount);
                        }
                        if (day == new DateOnly(2026, 10, 29))
                        {
                            Assert.Equal(ConvergenceStatus.Equivalent, group!.Status);
                            Assert.Equal(2, run.FirstOrigins.Length);
                            Assert.Equal(0.161197m, decimal.Round(result!.Outcome!.GrossR!.Value, 6));
                        }
                        if (day == new DateOnly(2026, 8, 24) && run.Policy != NasdaqH4Policy.Mandatory)
                        {
                            Assert.Contains("SweepOrderUnresolved", group!.Reasons);
                            Assert.Equal("ConflictingSetupEvidence", result!.Reason);
                        }
                        if (day == new DateOnly(2026, 8, 13) && run.Policy == NasdaqH4Policy.Contextual)
                        {
                            Assert.Contains("OrderingUnresolved", group!.Reasons);
                            Assert.Equal("ConflictingSetupEvidence", result!.Reason);
                        }
                        totals.Add(new(day, arm, run.Policy, run.Contexts, result?.Outcome));
                        runs.Add(Describe(arm, run, contextual, retained, cuts.Length));
                    }
                }
                Assert.NotNull(cuts);
                foreach (var cut in cuts)
                {
                    var g = cut.Gate;
                    Assert.True(keys.Add(g.Key));
                    if (g.Decision == IntegratedH4Decision.OppositeAlternative) Assert.True(alternatives.Add(g.Key));
                    var source = membership[day].GetProperty("comparisons").EnumerateArray().Single(r =>
                        r.GetProperty("id").GetString() == g.Key && r.GetProperty("stage").GetString() == "Cross");
                    Assert.Equal(g.Cross.AsOfUtc, source.GetProperty("at").GetDateTimeOffset());
                    var episode = source.GetProperty("comparison").GetProperty("results")[1];
                    Assert.Equal(g.Cross.F.ToString(), episode.GetProperty("f").GetString());
                    Assert.Equal(g.Cross.E.ToString(), episode.GetProperty("e").GetString());
                    Assert.All(cut.Membership, turn => Assert.True(turn.AvailableUtc <= g.Cross.AsOfUtc));
                }
                lines.Add(JsonSerializer.Serialize(new { day, hash, horizon = prior.GetProperty("horizon"), cuts, runs }, Json));
            }
        }
        Assert.Equal(64, lines.Count);
        Assert.Equal(136, keys.Count);
        Assert.Equal(5, alternatives.Count);
        Assert.Equal(384, totals.Count);
        var metrics = totals.GroupBy(s => new { s.Arm, s.Policy }).Select(g => new
        {
            g.Key, total = IntegratedEconomics.Measure(g.Select(s => (s.Day, s.Outcome))),
            months = g.GroupBy(s => s.Day.Month).Select(m => new { month = m.Key,
                total = IntegratedEconomics.Measure(m.Select(s => (s.Day, s.Outcome))) })
        });
        var context = totals.Where(s => s.Policy == NasdaqH4Policy.Contextual).GroupBy(s => s.Arm)
            .SelectMany(g => Enum.GetValues<IntegratedH4Decision>().Where(d => d != IntegratedH4Decision.NoVisibleProbe)
                .Select(d => new { arm = g.Key, decision = d, attempts = g.Count(s => s.Contexts.SequenceEqual([d])),
                    total = IntegratedEconomics.Measure(g.Select(s => (s.Day, s.Contexts.SequenceEqual([d]) ? s.Outcome : null))) }));
        lines.Add(JsonSerializer.Serialize(new { experiment = NasdaqH4PolicyComparison.Id, Protocol, metrics, context }, Json));
        var text = string.Join('\n', lines) + "\n";
        var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        output.WriteLine("H4 policy LF SHA-256 " + digest);
        var path = P(Name + ".ndjson");
        if (Environment.GetEnvironmentVariable("MONEYWAY_H4_POLICY_EXPORT") == "1")
        {
            using var file = new FileStream(path, FileMode.CreateNew);
            file.Write(Encoding.UTF8.GetBytes(text));
        }
        else Assert.Equal(Read(path, digest), text);
    }

    private static object Describe(NasdaqIntegratedArm arm, NasdaqH4PolicyRun run,
        NasdaqH4PolicyRun contextual, JsonElement[] retained, int crossings)
    {
        var lanes = run.Reservation.Control.Lanes;
        var group = run.Reservation.Group;
        var result = run.Result;
        int Count(string name) => retained.Count(r => r.GetProperty(name).ValueKind is not
            (JsonValueKind.Null or JsonValueKind.False));
        return new { arm, run.Policy, paths = lanes.Select(l => new { l.Key, l.Terminal }),
            funnel = new { crossings, retained = lanes.Length, structural = Count("structural"),
                confirmed = Count("confirmed"), resolved = Count("resolved"), fvg = Count("fvg"),
                pullback = Count("pullback"), aligned = Count("aligned"), geometry = Count("geometry") },
            run.FirstOrigins, run.Contexts, group = group?.Status, group?.Reasons, group?.ReservationId,
            group?.OpportunityId, decision = Decision(result),
            pair = NasdaqIntegratedComparisonV3.Pair(contextual.Result?.Outcome, result?.Outcome) };
    }

    private static object Decision(NasdaqIntegratedOutcomeReport? result) =>
        new { result?.Reservation, result?.Reason, result?.Outcome };

    private static IEnumerable<(NasdaqIntegratedArm Arm, NasdaqH4PolicyReport Report,
        NasdaqIntegratedTrace Trace, CandleSeries Post)>
        Replay(DateOnly day, NasdaqRetrospectiveScope scope, string hash, Dictionary<string, CandleSeries> frames, DateTimeOffset horizon,
            bool verifyFuture = false)
    {
        var prep = NasdaqRetrospectiveScope.Preparation(day);
        var end = prep.AddMinutes(210);
        var limit = new[] { prep.AddHours(16), scope.RawEnd.AddHours(-3) }.Min();
        CandleSeries Slice(string key, DateTimeOffset from, DateTimeOffset until)
        {
            var s = frames[key];
            return new(s.ProviderId, s.Symbol, s.Timeframe, s.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc <= until));
        }
        var request = new NasdaqConditionalLifecycleRequest(day, end, Slice("H1", prep.AddHours(-15), prep),
            Slice("M5", prep.AddHours(-6), end), Slice("M1", prep.AddHours(-6), end),
            $"{scope.DatasetId} | {hash} | ADR0030 | offset 3h");
        var post = Slice("M1", prep.AddHours(-6), limit);
        var cursor = new CanonicalMultiTimeframeReplayCursor([request.H1, request.M5, request.M1,
            Slice("H4", scope.RawStart.AddHours(-3), end)]);
        var prefixes = new List<NasdaqIntegratedPrefix>();
        while (cursor.TryAdvance(out var frame) && frame!.AsOfUtc < end)
        {
            if (frame.AsOfUtc < prep) continue;
            var context = new CreateStrategyReplayContextUseCase().ExecuteCanonical(MoneyWayNasdaqStrategyDefinition.Instance, frame);
            prefixes.Add(NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, context, hash));
        }
        // The 08:30 snapshot closes the last pre-window bar. Eligibility requires expectedMinutes > 0.
        var opening = prep.AddMinutes(30);
        Assert.Equal(210, prefixes.Count);
        var trace = NasdaqIntegratedCausalLifecycle.Run(day, new(NasdaqIntegratedCoverage.StrictDevelopment), end,
            prefixes.Where(p => p.AsOfUtc != opening));
        var complete = request.H1.Candles.Count == 15 && request.M1.Candles.Count == 570 &&
            request.M5.Candles.Count == 114 && trace.Steps.Count == 209 && trace.Stop == "ExclusiveWindowEnd";
        Assert.True(complete, $"{day}: {trace.Stop}");
        var observations = post.Candles.Concat(request.M5.Candles).Select(c =>
            new NasdaqObservedCandle(c, c.CloseTimeUtc, $"{c.Timeframe}/{c.OpenTimeUtc:O}")).ToArray();
        if (day == new DateOnly(2026, 10, 29))
        {
            // H4 context cannot compensate for an incomplete intraday prefix.
            Assert.Throws<ArgumentException>(() => NasdaqH4PolicyComparison.Run(scope.DatasetId,
                NasdaqIntegratedArm.B, trace, prefixes.Skip(1).ToArray(), observations, horizon, hash));
        }
        foreach (var arm in new[] { NasdaqIntegratedArm.B, NasdaqIntegratedArm.C })
        {
            var report = NasdaqH4PolicyComparison.Run(scope.DatasetId, arm, trace, prefixes, observations, horizon, hash);
            if (verifyFuture || day == new DateOnly(2026, 10, 29))
            {
                // Later exit observations cannot change a gate or the identity frozen at reservation.
                var shortened = NasdaqH4PolicyComparison.Run(scope.DatasetId, arm, trace, prefixes,
                    observations.Where(o => o.AvailableAtUtc <= end).ToArray(), horizon, hash);
                Assert.Equal(JsonSerializer.Serialize(report.Cuts, Json), JsonSerializer.Serialize(shortened.Cuts, Json));
                Assert.Equal(report.Runs.Select(r => r.Reservation.Group?.ReservationId),
                    shortened.Runs.Select(r => r.Reservation.Group?.ReservationId));
                if (verifyFuture)
                {
                    foreach (var (full, prefix) in report.Runs.Zip(shortened.Runs))
                    {
                        Assert.Equal(full.FirstOrigins, prefix.FirstOrigins);
                        Assert.Equal(full.Result?.Reservation.ReservedAtUtc, prefix.Result?.Reservation.ReservedAtUtc);
                        Assert.Equal(full.Reservation.Control.Lanes.Select(l => (l.Key, l.Terminal)),
                            prefix.Reservation.Control.Lanes.Select(l => (l.Key, l.Terminal)));
                    }
                }
            }
            yield return (arm, report, trace, post);
        }
    }
}
