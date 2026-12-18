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

public sealed class NasdaqArbitrationResolutionDevelopmentTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed record Candidate(string CandidateId, string Category, DateTimeOffset Crossing, string Window,
        bool Resolved, string[] Blockers, JsonElement Geometry, string Stop);
    private sealed record Milestones(DateTimeOffset Cross, string Episode, DateTimeOffset? Confirm,
        DateTimeOffset? Fvg, DateTimeOffset? Aligned, DateTimeOffset? Entry, DateTimeOffset? Invalid);
    private sealed record Index(DateOnly Day, string Trace, string Packet, Dictionary<string, Milestones> Rows);
    private sealed record Session(DateOnly Day, Candidate[] Candidates);
    private sealed record Dataset(string Path, string PacketSha256, DateOnly[] Sessions);

    private static string Read(string path, string hash)
    {
        var text = File.ReadAllText(path).Replace("\r\n", "\n");
        Assert.Equal(hash, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))));
        return text;
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void FridayPublicationHasTwoReferencesButOnlyTwoMarketEvents()
    {
        var root = Environment.GetEnvironmentVariable("MONEYWAY_BINDING_DEVELOPMENT_ROOT")!;
        const string seal = "fe5f8718ae482a9748b38772ea5e3fd6f74032a708460b385a1a29b5b5ce3ea4";
        var bytes = File.ReadAllBytes(Path.Combine(root, "demo-v1-conditional-tail-handoff-20261218-v1",
            "publication", seal + ".json"));
        Assert.Equal(seal, Convert.ToHexStringLower(SHA256.HashData(bytes)));
        using var document = JsonDocument.Parse(bytes);
        var demo = document.RootElement.GetProperty("demo");
        Assert.Equal(19922, demo.GetProperty("boundary").GetProperty("sequence").GetInt32());
        var lanes = demo.GetProperty("latest").GetProperty("lanes");
        Assert.Equal("UnresolvedSameSideAnchorReplacement", lanes[0].GetProperty("lifecycle").GetProperty("blocker").GetString());
        var v3 = lanes[1].GetProperty("lifecycle");
        Assert.Equal("AmbiguousFirstTrigger", v3.GetProperty("blocker").GetString());
        var groups = v3.GetProperty("nominal_projection").GetProperty("confirmation_branches").EnumerateArray().ToArray();
        Assert.Equal(2, groups.Select(g => g.GetProperty("reference_id").GetString()).Distinct().Count());
        var claims = groups.SelectMany(g => g.GetProperty("confirmations").EnumerateArray()).ToArray();
        Assert.Equal(4, claims.Length);
        Assert.Equal(2, claims.Select(c => c.GetProperty("market_event_id").GetString()).Distinct().Count());
        Assert.All(claims, claim =>
        {
            Assert.Equal("Bearish", claim.GetProperty("direction").GetString());
            Assert.Equal(new DateTimeOffset(2026, 12, 18, 15, 0, 0, TimeSpan.Zero),
                claim.GetProperty("confirmed_at_utc").GetDateTimeOffset());
        });
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void CompareCompleteAffectedDays()
    {
        var root = Environment.GetEnvironmentVariable("MONEYWAY_BINDING_DEVELOPMENT_ROOT")!;
        var docs = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../..", "docs/research"));
        var path = Path.Combine(docs, "nasdaq-integrated-development-v1");
        var inventory = Read(path + "-sessions.ndjson", "57798ddb0c7323a9b572ae87ad34a3071587b7ae9ec7cc406b067e1acfe9bacb");
        var sessions = inventory.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => JsonSerializer.Deserialize<Session>(line, Json)!).ToDictionary(s => s.Day);
        Assert.Equal(64, sessions.Count);
        using var protocol = JsonDocument.Parse(Read(path + ".json", "80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38"));
        var output = new List<string>();
        var research = Path.Combine(docs, "nasdaq-directional-models-v1");
        Read(research + "-protocol.md", "2454e708f6b5d737be4e5881b74c3272d4cc89df88911a774d9479aa23545833");
        var stages = Read(research + "-stages.ndjson", "86cc50a87d6e155c20fee8076a5526d1fec0f968cd800c359ebc32ebaaa1a0af")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonSerializer.Deserialize<Index>(l, Json)!)
            .ToDictionary(x => x.Day);
        Assert.Equal(136, stages.Values.Sum(x => x.Rows.Count));
        const string tied = "TriggerArbitrationUnresolved";
        var results = Path.Combine(docs, "nasdaq-arbitration-resolution-v1");
        Read(results + "-protocol.md", "e89a279518a1170f98887346792db63674e002591ec8bc3ab426f5449c2dbb74");
        Read(research + "-paired.ndjson", "04429def04e407b4b567d46df7d8e6671f0cd4449f41c9297ac80370669ecb6b");
        foreach (var dataset in protocol.RootElement.GetProperty("population").Deserialize<Dataset[]>(Json)!)
        {
            var hash = dataset.PacketSha256;
            var packet = JsonSerializer.Deserialize<Packet>(NasdaqEvidenceSources.ReadPinned(
                Path.Combine(root, dataset.Path), hash), Json)!;
            ValidateIdentity(packet);
            Assert.Equal(dataset.Sessions, packet.Sessions);
            var scope = NasdaqRetrospectiveAuthorization.Load().Resolve(hash, packet.Sessions);
            var frames = packet.Frames.ToDictionary(f => f.Timeframe, f => Project(f, 3, scope));
            foreach (var day in packet.Sessions)
            {
                var session = sessions[day];
                var index = stages[day];
                Assert.Equal(hash, index.Packet);
                if (!session.Candidates.Any(c => c.Stop == tied)) continue;
                foreach (var run in new[] { "integrated-v1-2", "integrated-v1-3" })
                {
                    using var stream = File.OpenRead(Path.Combine(root, run, FormattableString.Invariant($"{day:yyyy-MM-dd}.json.gz")));
                    Assert.Equal(index.Trace, Convert.ToHexStringLower(SHA256.HashData(stream)));
                }
                output.Add(JsonSerializer.Serialize(Replay(day, scope, hash, frames, session, index), Json));
            }
        }
        Assert.Equal(20, output.Count);
        Assert.Equal(28, sessions.Values.SelectMany(s => s.Candidates).Count(c => c.Stop == tied));
        var result = string.Join("\n", output) + "\n";
        if (Environment.GetEnvironmentVariable("MONEYWAY_ARBITRATION_EXPORT") is { } export)
        {
            using var file = new FileStream(export, FileMode.CreateNew);
            file.Write(Encoding.UTF8.GetBytes(result));
        }
        else Assert.Equal(File.ReadAllText(results + ".ndjson").Replace("\r\n", "\n"), result);
    }

    private static object Replay(DateOnly day, NasdaqRetrospectiveScope scope, string hash,
        Dictionary<string, CandleSeries> frames, Session session, Index index)
    {
        var prep = NasdaqRetrospectiveScope.Preparation(day);
        var end = prep.AddMinutes(210);
        CandleSeries Slice(string key, DateTimeOffset from, DateTimeOffset until)
        {
            var s = frames[key];
            return new(s.ProviderId, s.Symbol, s.Timeframe, s.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc <= until));
        }
        var request = new NasdaqConditionalLifecycleRequest(day, end, Slice("H1", prep.AddHours(-15), prep),
            Slice("M5", prep.AddHours(-6), end), Slice("M1", prep.AddHours(-6), end),
            $"{scope.DatasetId} | {hash} | ADR0030 | offset 3h");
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
        var groups = trace.Steps.SelectMany(s => s.References.Where(r => r.CandidateId != null)
                .Select(r => (Step: s, Lane: r))).GroupBy(x => x.Lane.CandidateId).ToArray();
        Assert.Equal(session.Candidates.Length, groups.Length);
        var affected = new List<object>();
        var peers = new List<object>();
        var decisions = new List<ArbitrationDecisionKey>();
        foreach (var group in groups)
        {
            var key = group.Key!;
            var candidate = session.Candidates.Single(c => c.CandidateId == key);
            var milestones = index.Rows[key];
            Assert.Equal(candidate.Crossing, group.First().Lane.Crossing!.Candle.OpenTimeUtc);
            Assert.Equal(milestones.Cross, group.First().Step.AsOfUtc);
            var first = group.FirstOrDefault(x => x.Lane.Replacement is { Compatible: true });
            Assert.Equal(milestones.Confirm, first.Step?.AsOfUtc);
            Assert.Equal(candidate.Resolved, first.Lane?.DocumentaryReady == true);
            Assert.Equal(JsonValueKind.Null, candidate.Geometry.ValueKind);
            if (first.Step is null)
            {
                peers.Add(new { key, candidate.Stop });
                continue;
            }
            var step = first.Step;
            var lane = first.Lane!;
            var upstream = trace with { Steps = trace.Steps.TakeWhile(s => s.Sequence <= step.Sequence).ToArray(), Stop = "AsOfUtc" };
            var source = prefixes.Where(p => p.Sequence >= step.Sequence).ToArray();
            var downstream = NasdaqIntegratedDownstream.Run(upstream, lane.Category, source, end.AddMinutes(-1));
            Assert.Equal("AsOfUtc", downstream.Stop);
            var branches = downstream.Branches;
            if (candidate.Resolved)
            {
                var path = Assert.Single(branches);
                Assert.Equal(milestones.Aligned, path.FirstComplete?.AsOfUtc);
                if (path.FirstComplete is { } decision)
                {
                    var bounded = downstream with { Branches = [path with
                        { Cuts = path.Cuts.TakeWhile(c => c.Sequence <= decision.Sequence).ToArray() }] };
                    var entry = NasdaqIntegratedEntry.Evaluate(bounded, decision.AsOfUtc);
                    Assert.Equal(candidate.Stop, entry.State);
                    Assert.Null(entry.Geometry);
                }
                peers.Add(new { key, candidate.Stop, milestones.Confirm, milestones.Aligned });
                continue;
            }
            Assert.Equal("TriggerArbitrationUnresolved", candidate.Stop);
            Assert.True(branches.Count > 1);
            var active = lane.Replacement!;
            var arbitration = active.Arbitration;
            var resolution = NasdaqArbitrationResolution.Resolve(lane, step.AsOfUtc);
            Assert.False(resolution.AttemptReserved);
            var initial = NasdaqIntegratedDownstream.Run(upstream, lane.Category, source.Take(1), step.AsOfUtc);
            var paths = branches.Select((b, i) =>
            {
                var market = b.MarketEvent;
                var final = NasdaqArbitrationResolution.Observe(downstream, b, end.AddMinutes(-1));
                if (resolution.Independent && final.Geometry is { } geometry)
                    decisions.Add(new(key, active.Anchor.EvidenceId, market.MarketEventId, market.ReferenceKey,
                        b.TriggerValidity, final.Continuation!, final.Realignment!.Value,
                        b.FirstComplete!.Scan!.FirstRealignmentUtc!.Value.ToString("O"),
                        final.StopId + "/" + string.Join("/", final.TargetIds!), geometry));
                Assert.Equal(NasdaqArbitrationResolution.Observe(initial, initial.Branches[i], step.AsOfUtc),
                    NasdaqArbitrationResolution.Observe(downstream, b, step.AsOfUtc));
                var changes = new List<object>();
                string? previous = null;
                foreach (var cut in b.Cuts)
                {
                    var value = NasdaqArbitrationResolution.Observe(downstream, b, cut.AsOfUtc);
                    var bounded = b with { Cuts = b.Cuts.TakeWhile(c => c.Sequence <= cut.Sequence).ToArray() };
                    var early = NasdaqArbitrationResolution.Observe(downstream with { Branches = [bounded] }, bounded, cut.AsOfUtc);
                    Assert.Equal(JsonSerializer.Serialize(value, Json), JsonSerializer.Serialize(early, Json));
                    if (previous == value.State) continue;
                    changes.Add(new { cut.AsOfUtc, value.State });
                    previous = value.State;
                }
                return new
                {
                    market.MarketEventId, market.ReferenceKey, b.Trigger.Kind, b.TriggerValidity,
                    assertions = market.Assertions.Select(x => new { x.Evidence.ConfirmationId, x.AvailableAtUtc,
                        x.Evidence.FrozenStructuralReference, x.Evidence.Origin }),
                    changes, final
                };
            }).ToArray();
            affected.Add(new
            {
                key, lane.Category, lane.Price, lane.Direction, lane.Crossing, lane.OriginalAnchor,
                active.Anchor, active.FreezeUtc, step.AsOfUtc, lane.EvaluatedM5, lane.CandidateValidity,
                lane.Target, lane.Blockers, arbitration.Reason, resolution, paths
            });
        }
        var conflicts = decisions.GroupBy(d => d.Cut).OrderBy(g => g.Key).Select(g => new
        {
            cut = g.Key, state = NasdaqArbitrationResolution.Reconcile(g, g.Key)
        });
        return new { day, hash, index.Trace, peers, affected, conflicts, reserved = false, outcome = (string?)null };
    }
}
