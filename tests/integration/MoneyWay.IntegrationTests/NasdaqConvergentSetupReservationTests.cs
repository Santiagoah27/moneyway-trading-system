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

public sealed class NasdaqConvergentSetupReservationTests(Xunit.Abstractions.ITestOutputHelper output)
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

    private const string Name = "nasdaq-causal-convergent-setup-identity-reservation-v1";
    private const string Protocol = "c37e0e4e279da7f6fb3d036c3fb43d0664a1e9d8f316a40c844241b34e95c9c5";
    private const string V2 = "31bb3ae05e22e46854d6422c734e65d42438ac1f673ce5a7a3e9101aa9a20c79";
    private const string V3 = "b59e5a8c904cad97a1223e979405882f262e36ae5571b62530124e10743bc267";

    private sealed record Sample(DateOnly Day, NasdaqIntegratedArm Arm, bool Filtered,
        NasdaqResearchSimulationOutcome? A, NasdaqResearchSimulationOutcome? C);

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void CompareReservations()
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
        var groups = new List<(DateOnly Day, bool Filtered)>();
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
                foreach (var gate in prior.GetProperty("gates").EnumerateArray())
                    Assert.True(keys.Add(gate.GetProperty("key").GetString()!));
                var runs = new List<object>();
                foreach (var comparison in Replay(day, scope, hash, frames, prior))
                {
                    var arm = comparison.Input.Diagnostic.Arm;
                    var baseline = prior.GetProperty("arms")[(int)arm - 1];
                    Assert.True(JsonElement.DeepEquals(v2[day].GetProperty("arms")[(int)arm], baseline.GetProperty("ab")));
                    var expected = baseline.GetProperty(comparison.Filtered ? "c" : "ab");
                    var report = comparison.Report;
                    var control = report.Control;
                    var a = control.Simulation;
                    var c = report.Experimental;
                    var group = report.Group;
                    Assert.False(report.GrantsStrategicProgression || report.OperationalSignal ||
                        report.EntryAuthorized || report.CanonicalAdmissionPermitted);
                    var rows = expected.GetProperty("rows").EnumerateArray().ToArray();
                    Assert.Equal(rows.Select(r => r.GetProperty("key").GetString()), control.Lanes.Select(l => l.Key));
                    foreach (var (row, lane) in rows.Zip(control.Lanes))
                    {
                        Assert.Equal(row.GetProperty("terminal").GetString(), lane.Terminal);
                        Assert.True(JsonElement.DeepEquals(row.GetProperty("geometry"),
                            JsonSerializer.SerializeToElement(lane.Entry?.Geometry, Json)));
                    }
                    Assert.Equal(expected.GetProperty("reserved").Deserialize<DateTimeOffset?>(), a?.Reservation.ReservedAtUtc);
                    Assert.Equal(expected.GetProperty("reason").GetString(), a?.Reason);
                    Assert.True(JsonElement.DeepEquals(expected.GetProperty("outcome"), JsonSerializer.SerializeToElement(a?.Outcome, Json)));
                    Assert.Equal(JsonSerializer.Serialize(Decision(a), Json), JsonSerializer.Serialize(Decision(report.Diagnostic), Json));
                    Assert.Equal(a?.Reservation.ReservedAtUtc, c?.Reservation.ReservedAtUtc);
                    if (group != null)
                    {
                        groups.Add((day, comparison.Filtered));
                        Assert.Equal("ConflictingSetupEvidence", a!.Reason);
                        Assert.Equal(2, group.Members.Length);
                        Assert.Equal(group.AsOfUtc, a.Reservation.ReservedAtUtc);
                        if (comparison.Filtered) Assert.All(group.Members, m => Assert.Equal(IntegratedH4Decision.Passed, m.H4));
                    }
                    if (group?.Status != ConvergenceStatus.Equivalent)
                        Assert.Equal(JsonSerializer.Serialize(Decision(a), Json), JsonSerializer.Serialize(Decision(c), Json));
                    else
                    {
                        Assert.Single(c!.Reservation.FirstCandidateIds);
                        Assert.Single(c.Entries, e => e.Geometry != null && e.EvidenceAvailableUtc == group.AsOfUtc);
                        // Negative controls on the actual bounded evidence. No new outcome is simulated.
                        VerifyIndividualVetoes(comparison.Input, comparison.Filtered, group);
                    }
                    totals.Add(new(day, arm, comparison.Filtered, a?.Outcome, c?.Outcome));
                    int Count(string name) => rows.Count(r => r.GetProperty(name).ValueKind is not (JsonValueKind.Null or JsonValueKind.False));
                    runs.Add(new { arm, comparison.Filtered, control.ConfigurationId,
                        keys = control.Lanes.Select(l => l.Key), funnel = new { candidates = rows.Length,
                            structural = Count("structural"), confirmation = Count("confirmed"), arbitration = Count("resolved"),
                            fvg = Count("fvg"), pullback = Count("pullback"), aligned = Count("aligned"), geometry = Count("geometry") },
                        group, report.FirstDivergenceUtc, aEqualsB = true, ab = Decision(a), c = Decision(c),
                        pair = NasdaqIntegratedComparisonV3.Pair(a?.Outcome, c?.Outcome) });
                }
                lines.Add(JsonSerializer.Serialize(new { day, hash, horizon = prior.GetProperty("horizon"), runs }, Json));
            }
        }
        Assert.Equal(64, lines.Count);
        Assert.Equal(136, keys.Count);
        Assert.Equal(256, totals.Count);
        Assert.Equal(8, groups.Count);
        Assert.Equal(new[] { new DateOnly(2026, 8, 13), new DateOnly(2026, 8, 24), new DateOnly(2026, 10, 29) },
            groups.Select(g => g.Day).Distinct().Order().ToArray());
        Assert.All(groups.Where(g => g.Filtered), g => Assert.Equal(new DateOnly(2026, 10, 29), g.Day));
        object Measure(IEnumerable<Sample> rows) => new
        {
            ab = IntegratedEconomics.Measure(rows.Select(x => (x.Day, x.A))),
            c = IntegratedEconomics.Measure(rows.Select(x => (x.Day, x.C)))
        };
        var metrics = totals.GroupBy(s => new { s.Arm, s.Filtered }).Select(g =>
        {
            var control = IntegratedEconomics.Measure(g.Select(s => (s.Day, s.A)));
            Assert.Equal(g.Key.Filtered ? 0 : 2, control.Trades);
            if (!g.Key.Filtered) Assert.Equal(1.116269m, decimal.Round(control.GrossR!.Value, 6));
            return new { g.Key, total = Measure(g), months = g.GroupBy(s => s.Day.Month)
                .Select(m => new { month = m.Key, metrics = Measure(m) }) };
        });
        lines.Add(JsonSerializer.Serialize(new { experiment = NasdaqConvergentSetupReservation.Id,
            Protocol, V2, V3, metrics }, Json));
        var text = string.Join('\n', lines) + "\n";
        var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        output.WriteLine("Reservation LF SHA-256 " + digest);
        var path = P(Name + ".ndjson");
        if (Environment.GetEnvironmentVariable("MONEYWAY_RESERVATION_EXPORT") == "1")
        {
            using var file = new FileStream(path, FileMode.CreateNew);
            file.Write(Encoding.UTF8.GetBytes(text));
        }
        else Assert.Equal(Read(path, digest), text);
    }

    private static void VerifyIndividualVetoes(IntegratedComparisonResult input, bool filtered, NasdaqConvergence group)
    {
        var original = filtered ? input.Filtered : input.Diagnostic;
        var key = group.Members[0].CandidateId;
        var lane = original.Lanes.Single(l => l.Key == key);
        var entry = lane.Entry!;
        var path = entry.Downstream;
        var source = path.Source;
        var used = source.Target! with { Status = "ActiveTargetReached", Contact = entry.Signal };
        void Veto(NasdaqIntegratedEntryReport modified, string expected)
        {
            var control = original with { Lanes = original.Lanes.Select(l => l.Key == key ? l with { Entry = modified } : l).ToArray() };
            var sample = filtered ? input with { Filtered = control } : input with { Diagnostic = control };
            var blocked = NasdaqConvergentSetupReservation.Identify(sample, filtered, group.AsOfUtc)!;
            Assert.Null(blocked.ReservationId);
            Assert.Contains(expected, blocked.Reasons);
        }
        Veto(entry with { Downstream = path with { Source = source with { Target = used } } }, "InvalidatedOrUncertain");
        Veto(entry with { Downstream = path with { Source = source with
            { Invalidation = new("OppositeTakeObserved", entry.Signal, [], null) } } }, "InvalidatedOrUncertain");
        Veto(entry with { Signal = entry.Signal! with { AvailableAtUtc = group.AsOfUtc.AddTicks(1) } },
            "LateOrUnverifiedDependency");
        Veto(entry with { Downstream = path with { Source = source with { DocumentaryReady = false } } },
            "EligibilityUnresolved");
        var branch = path.Branches.Single();
        var missing = branch with { Cuts = branch.Cuts.Select((cut, i) => i == 0 ? cut with { Evidence = [] } : cut).ToArray() };
        Veto(entry with { Downstream = path with { Branches = [missing] } }, "InsufficientCoverage");
        if (filtered)
        {
            var sample = input with { Gates = input.Gates.Select(g => g.Key == key
                ? g with { Decision = IntegratedH4Decision.Contrary } : g).ToArray() };
            var blocked = NasdaqConvergentSetupReservation.Identify(sample, true, group.AsOfUtc)!;
            Assert.Null(blocked.ReservationId);
            Assert.Contains("H4NotPassed", blocked.Reasons);
        }
    }

    private static object Decision(NasdaqIntegratedOutcomeReport? result) =>
        new { result?.Reservation, result?.Reason, result?.Outcome };

    private static IEnumerable<(IntegratedComparisonResult Input, bool Filtered, NasdaqReservationComparison Report)>
        Replay(DateOnly day, NasdaqRetrospectiveScope scope, string hash, Dictionary<string, CandleSeries> frames, JsonElement baseline)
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
        var horizon = baseline.GetProperty("horizon").GetDateTimeOffset();
        var observations = post.Candles.Concat(request.M5.Candles).Select(c =>
            new NasdaqObservedCandle(c, c.CloseTimeUtc, $"{c.Timeframe}/{c.OpenTimeUtc:O}")).ToArray();
        foreach (var arm in new[] { NasdaqIntegratedArm.B, NasdaqIntegratedArm.C })
        {
            var comparison = NasdaqIntegratedComparisonV3.Run(scope.DatasetId, arm, trace, prefixes, observations, horizon, hash);
            Assert.True(JsonElement.DeepEquals(baseline.GetProperty("gates"), JsonSerializer.SerializeToElement(comparison.Gates, Json)));
            foreach (var filtered in new[] { false, true })
            {
                var report = NasdaqConvergentSetupReservation.Run(comparison, filtered, observations, horizon);
                if (report.Group is { } group)
                {
                    var reversed = report.Control with { Lanes = report.Control.Lanes.Reverse().ToArray() };
                    var permutation = filtered ? comparison with { Filtered = reversed } : comparison with { Diagnostic = reversed };
                    var bounded = NasdaqConvergentSetupReservation.Identify(permutation, filtered, group.AsOfUtc);
                    Assert.Equal(JsonSerializer.Serialize(group, Json), JsonSerializer.Serialize(bounded, Json));
                    Assert.Null(NasdaqConvergentSetupReservation.Identify(comparison, filtered, group.AsOfUtc.AddTicks(-1)));
                    var check = NasdaqConvergentSetupReservation.Run(permutation, filtered, observations, horizon);
                    Assert.Equal(JsonSerializer.Serialize(Decision(report.Experimental), Json),
                        JsonSerializer.Serialize(Decision(check.Experimental), Json));
                }
                yield return (comparison, filtered, report);
            }
        }
    }
}
