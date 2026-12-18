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

public sealed class NasdaqScInvalidationDevelopmentTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed record Candidate(string CandidateId, string Category, DateTimeOffset Crossing, string Window,
        string? Trigger, bool Resolved, string[] Blockers, JsonElement Geometry, string Stop);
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
    public void CompareScPolicies()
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

        var results = Path.Combine(docs, "nasdaq-arbitration-resolution-v1");
        Read(results + "-protocol.md", "e89a279518a1170f98887346792db63674e002591ec8bc3ab426f5449c2dbb74");
        Read(research + "-paired.ndjson", "04429def04e407b4b567d46df7d8e6671f0cd4449f41c9297ac80370669ecb6b");
        var shared = new HashSet<string>();
        foreach (var line in Read(results + ".ndjson", "4cdb4ed18fe27903aa9cc2f1a3693a564d32a89d76e3f4b4fe3771fb5f2d6cc2")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            using var day = JsonDocument.Parse(line);
            foreach (var c in day.RootElement.GetProperty("affected").EnumerateArray())
                if (c.GetProperty("resolution").GetProperty("shared").GetBoolean())
                    Assert.True(shared.Add(c.GetProperty("key").GetString()!));
        }
        var original = sessions.Values.SelectMany(s => s.Candidates).Where(c => c.Trigger == "StructuralChange")
            .Select(c => c.CandidateId).ToHashSet();
        Assert.Equal(22, original.Count);
        Assert.Equal(19, shared.Count);
        Assert.False(shared.Overlaps(original));
        var population = original.Union(shared).ToHashSet();
        results = Path.Combine(docs, "nasdaq-sc-invalidation-v1");
        Read(results + "-protocol.md", "4f0e3b53784c9e6ee028302334f1d81de542d17edb155c5050174d56a46b28ce");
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
                if (!session.Candidates.Any(c => population.Contains(c.CandidateId))) continue;
                foreach (var run in new[] { "integrated-v1-2", "integrated-v1-3" })
                {
                    using var stream = File.OpenRead(Path.Combine(root, run, FormattableString.Invariant($"{day:yyyy-MM-dd}.json.gz")));
                    Assert.Equal(index.Trace, Convert.ToHexStringLower(SHA256.HashData(stream)));
                }
                output.Add(JsonSerializer.Serialize(Replay(day, scope, hash, frames, session, index, population), Json));
            }
        }
        Assert.Equal(30, output.Count);
        var result = string.Join("\n", output) + "\n";
        if (Environment.GetEnvironmentVariable("MONEYWAY_SC_EXPORT") is { } export)
        {
            using var file = new FileStream(export, FileMode.CreateNew);
            file.Write(Encoding.UTF8.GetBytes(result));
        }
        else Assert.Equal(File.ReadAllText(results + ".ndjson").Replace("\r\n", "\n"), result);
    }

    private static object Replay(DateOnly day, NasdaqRetrospectiveScope scope, string hash,
        Dictionary<string, CandleSeries> frames, Session session, Index index, HashSet<string> population)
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
        var entries = new List<(NasdaqIntegratedEntryReport Entry, ScValidityCut? Gate)>();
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
            NasdaqIntegratedEntryReport? entry = null;
            if (candidate.Resolved && Assert.Single(branches).FirstComplete is { } decision)
            {
                var path = branches[0];
                var bounded = downstream with { Branches = [path with
                    { Cuts = path.Cuts.TakeWhile(c => c.Sequence <= decision.Sequence).ToArray() }] };
                entry = NasdaqIntegratedEntry.Evaluate(bounded, decision.AsOfUtc);
                Assert.Equal(candidate.Stop, entry.State);
                Assert.Equal(candidate.Geometry.ValueKind == JsonValueKind.Object, entry.Geometry != null);
            }
            if (!population.Contains(key))
            {
                peers.Add(new { key, candidate.Stop, candidate.Trigger });
                if (entry is not null) entries.Add((entry, null));
                continue;
            }

            var sc = branches.Single(b => b.Trigger.Kind == M5ConfirmationKind.StructuralChange);
            var active = lane.Replacement!.Anchor;
            var trigger = lane.EvaluatedM5!;
            var side = sc.Trigger.Direction;
            var reference = sc.Trigger.FrozenStructuralReference!;
            var control = NasdaqArbitrationResolution.Observe(downstream, sc, end.AddMinutes(-1));
            var stop = sc.Cuts.FirstOrDefault(c => c.State is not
                ("WaitingForContinuationFvg" or "WaitingForPullback" or "WaitingForRealignment")) ?? sc.Cuts.Last();
            var timeline = new List<ScValidityCut>();
            var all = source.Last().Rows;
            ScValidityCut At(DateTimeOffset t, IEnumerable<NasdaqObservedCandle> rows) =>
                NasdaqScInvalidation.Evaluate(active, trigger, reference, side, rows, t);
            foreach (var p in source.TakeWhile(p => p.AsOfUtc <= stop.AsOfUtc))
            {
                var state = At(p.AsOfUtc, p.Rows);
                Assert.Equal(state, At(p.AsOfUtc, all));
                if (p.AsOfUtc.Minute % 5 == 0 || p.AsOfUtc == stop.AsOfUtc ||
                    p.AsOfUtc == control.Pullback || p.AsOfUtc == control.Fvg) timeline.Add(state);
            }
            Assert.Equal(stop.AsOfUtc, timeline.Last().At);
            if (entry != null)
            {
                Assert.Equal(entry.AsOfUtc, control.Realignment);
                Assert.Equal(entry.Geometry, control.Geometry);
                entries.Add((entry, timeline.Last()));
            }
            var observed = all.Where(r => r.AvailableAtUtc <= stop.AsOfUtc).ToArray();
            var minutes = observed.Where(r => r.Candle.Timeframe == new Timeframe(1, TimeframeUnit.Minute))
                .OrderBy(r => r.Candle.OpenTimeUtc).ToArray();
            var buy = side == M5FvgDirection.Bullish;
            bool Touch(Candle c, decimal price) => buy ? c.High >= price : c.Low <= price;
            var target = lane.Target!;
            var contact = target.Contact ?? (target.Selected is { } objective ? minutes.FirstOrDefault(r =>
                r.Candle.OpenTimeUtc >= objective.SelectedAtUtc && Touch(r.Candle, objective.Price)) : null);
            var firstWick = minutes.FirstOrDefault(r => r.Candle.OpenTimeUtc >= step.AsOfUtc &&
                (buy ? r.Candle.Low < reference.Price : r.Candle.High > reference.Price));
            var structural = new List<object>();
            if (control.Realignment is { } at)
            {
                var bars = observed.Where(r => r.Candle.Timeframe == new Timeframe(5, TimeframeUnit.Minute))
                    .Select(r => r.Candle).OrderBy(c => c.OpenTimeUtc);
                var signal = minutes.Single(r => r.Candle.CloseTimeUtc == at).Candle;
                var selected = NasdaqScInvalidation.DescribeTarget(new(signal.ProviderId, signal.Symbol,
                    new(5, TimeframeUnit.Minute), bars), signal, side, hash);
                Assert.Equal(control.TargetIds, selected.SelectedIds);
                foreach (var r in selected.Candidates.Where(c => selected.SelectedIds.Contains(c.Id)))
                {
                    var hit = minutes.FirstOrDefault(m => m.Candle.OpenTimeUtc >= r.Pivot!.ExtremeCloseUtc &&
                        Touch(m.Candle, r.Price!.Value));
                    structural.Add(new { r.Id, r.Price, r.AvailableAtUtc, r.Pivot!.ExtremeOpenUtc,
                        contact = hit?.AvailableAtUtc, evidence = hit?.EvidenceId });
                }
            }
            var siblings = branches.Where(b => b.Trigger.Kind == M5ConfirmationKind.IFVG)
                .Select(b => new { b.MarketEvent.MarketEventId, b.MarketEvent.ReferenceKey,
                    result = NasdaqArbitrationResolution.Observe(downstream, b, end.AddMinutes(-1)) });
            affected.Add(new
            {
                key, candidate.Category, candidate.Resolved, candidate.Stop, lane.CandidateValidity, lane.Blockers,
                lane.Price, lane.Crossing, active, reference, trigger, side, sc.MarketEvent.MarketEventId,
                sc.MarketEvent.ReferenceKey, assertions = sc.MarketEvent.Assertions.Select(a => a.Evidence.ConfirmationId),
                status = target.Status, target.Selected, considered = target.Considered.Select(c => new { c.Id, c.Price, c.Category }),
                contact, structural, firstWick, control, siblings, timeline
            });
        }
        Assert.Equal(session.Candidates.Count(c => population.Contains(c.CandidateId)), affected.Count);
        var reservations = Enumerable.Range(0, 5).Select(i =>
        {
            var preserved = entries.Where(x => x.Gate == null || i == 4 ||
                x.Gate.Policies()[i].State == ScValidity.Valid).Select(x => x.Entry).OrderBy(x => x.AsOfUtc).ToArray();
            var reservation = preserved.Length == 0 ? null :
                NasdaqIntegratedTradeOutcome.Evaluate(preserved, [], preserved.Last().AsOfUtc).Reservation;
            return new { arm = "ABCDE"[i], reservation, ids = preserved.Where(e => e.Geometry != null)
                .Select(e => e.Downstream.Source.CandidateId) };
        }).ToArray();
        return new { day, hash, index.Trace, affected, peers, reservations };
    }
}
