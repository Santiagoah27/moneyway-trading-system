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

public sealed class NasdaqSessionObjectiveDevelopmentTests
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
    private sealed record Session(DateOnly Day, Candidate[] Candidates, DateTimeOffset Horizon, JsonElement Integrated);
    private sealed record Dataset(string Path, string PacketSha256, DateOnly[] Sessions);

    private static string Read(string path, string hash)
    {
        var text = File.ReadAllText(path).Replace("\r\n", "\n");
        Assert.Equal(hash, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))));
        return text;
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void CompareTargetPolicies()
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
        Read(results + ".ndjson", "4cdb4ed18fe27903aa9cc2f1a3693a564d32a89d76e3f4b4fe3771fb5f2d6cc2");
        Read(Path.Combine(docs, "nasdaq-sc-invalidation-v1.ndjson"), "6e7e4e03e27693b4d55acbf02508521b0248637300180ed15cb902cb8146c0a2");
        results = Path.Combine(docs, "nasdaq-session-target-v1");
        Read(results + "-protocol.md", "64fa8e39f4dfbbe6af671c5074a6eb402a413a1fa6a80fb4abddca785924c313");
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
                foreach (var run in new[] { "integrated-v1-2", "integrated-v1-3" })
                {
                    using var stream = File.OpenRead(Path.Combine(root, run, FormattableString.Invariant($"{day:yyyy-MM-dd}.json.gz")));
                    Assert.Equal(index.Trace, Convert.ToHexStringLower(SHA256.HashData(stream)));
                }
                output.Add(JsonSerializer.Serialize(Replay(day, scope, hash, frames, session, index), Json));
            }
        }
        Assert.Equal(64, output.Count);
        var result = string.Join("\n", output) + "\n";
        if (Environment.GetEnvironmentVariable("MONEYWAY_OBJECTIVE_EXPORT") is { } export)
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
        var inventory = new List<object>();
        var entries = "ABCDE".ToDictionary(p => p, _ => new List<NasdaqIntegratedEntryReport>());
        var m1 = new Timeframe(1, TimeframeUnit.Minute);
        var market = prefixes.Last().Rows.Where(r => r.Candle.Timeframe == m1).OrderBy(r => r.AvailableAtUtc).ToArray();
        var evidence = market.Concat(Slice("H1", prep.AddHours(-15), end).Candles
            .Concat(Slice("H4", scope.RawStart.AddHours(-3), end).Candles)
            .Select(c => new NasdaqObservedCandle(c, c.CloseTimeUtc, $"{c.Timeframe}/{c.OpenTimeUtc:O}"))).ToArray();
        var initial = prefixes.Single(p => p.AsOfUtc == opening.AddMinutes(1));
        var sessions = new[] { "AH", "AL", "LH", "LL" }.Select(category =>
            NasdaqCrossingConfirmationFollowUp.Evaluate(day, initial.AsOfUtc, initial.Sequence, category,
                new("oanda-global-markets-mt5-demo"), new("US100"), initial.Rows, initial.Provenance).Binding.Reference!).ToArray();
        Assert.All(sessions, r => Assert.NotNull(r));
        foreach (var group in groups)
        {
            var key = group.Key!;
            var baseline = session.Candidates.Single(c => c.CandidateId == key);
            var original = group.First().Lane;
            var crossing = original.Crossing!;
            var at = crossing.AvailableAtUtc;
            var close = crossing.Candle.Close;
            var buy = original.Category is "AL" or "LL";
            Assert.Equal(index.Rows[key].Cross, at);
            ObjectiveLevel[] Inventory(IEnumerable<NasdaqObservedCandle> input) =>
                NasdaqSessionObjective.Inventory(day, at, close, buy, sessions, input, hash);
            var levels = Inventory(evidence.Where(r => r.AvailableAtUtc <= at));
            Assert.Equal(JsonSerializer.Serialize(levels, Json), JsonSerializer.Serialize(Inventory(evidence), Json));
            var first = group.FirstOrDefault(x => x.Lane.Replacement is { Compatible: true });
            var confirm = first.Step?.AsOfUtc;
            Assert.Equal(index.Rows[key].Confirm, confirm);
            var frozen = group.FirstOrDefault(x => x.Lane.Target != null);
            var policy = frozen.Lane?.Target;
            var armA = new ObjectiveChoice(policy?.Status ?? "NotEvaluated", policy?.Selected);
            var independent = first.Step != null && NasdaqArbitrationResolution.Resolve(first.Lane!, first.Step.AsOfUtc).Independent;
            Assert.Equal(baseline.Resolved, first.Lane?.DocumentaryReady == true);
            var paths = new List<object>();
            var cache = new Dictionary<(decimal?, DateTimeOffset?, bool), NasdaqDownstreamReport>();
            decimal Close(DateTimeOffset time) => market.Single(m => m.AvailableAtUtc == time).Candle.Close;
            NasdaqObservedCandle? Hit(decimal price, DateTimeOffset start) => market.FirstOrDefault(m =>
                m.Candle.OpenTimeUtc >= start && (buy ? m.Candle.High >= price : m.Candle.Low <= price));
            foreach (var arm in "ABCDE")
            {
                var choice = arm is 'A' or 'E' ? armA : NasdaqSessionObjective.Select(arm, levels, close, at, opening);
                var objective = choice.Selected;
                var hit = objective == null ? null : Hit(objective.Price, objective.SelectedAtUtc);
                var veto = hit != null && hit.AvailableAtUtc <= confirm;
                var diagnostic = arm == 'E' && objective == null &&
                    (policy?.Status == "FavorableTargetUnavailable" || policy?.Contact?.AvailableAtUtc <= opening);
                var branches = new List<object>();
                if (!veto && first.Step != null && (baseline.Resolved || independent))
                {
                    var step = first.Step;
                    var lane = first.Lane!;
                    var token = (objective?.Price, objective?.SelectedAtUtc, arm is 'A' or 'E');
                    if (!cache.TryGetValue(token, out var downstream))
                    {
                        var target = arm is 'A' or 'E' ? lane.Target :
                            new NasdaqIntegratedTarget(choice.Status, objective, null, objective?.References ?? [], []);
                        var modified = step with { References = step.References.Select(r => r.CandidateId == key
                            ? r with { Target = target } : r).ToArray() };
                        var upstream = trace with { Steps = trace.Steps.TakeWhile(s => s.Sequence < step.Sequence)
                            .Append(modified).ToArray(), Stop = "AsOfUtc" };
                        downstream = NasdaqIntegratedDownstream.Run(upstream, lane.Category,
                            prefixes.Where(p => p.Sequence >= step.Sequence), end.AddMinutes(-1));
                        Assert.Equal("AsOfUtc", downstream.Stop);
                        cache.Add(token, downstream);
                    }
                    foreach (var branch in downstream.Branches)
                    {
                        var observed = NasdaqArbitrationResolution.Observe(downstream, branch, end.AddMinutes(-1));
                        var terminal = branch.Cuts.FirstOrDefault(c => c.State is not
                            ("WaitingForContinuationFvg" or "WaitingForPullback" or "WaitingForRealignment")) ?? branch.Cuts.Last();
                        NasdaqIntegratedEntryReport? entry = null;
                        if (terminal.State == "DocumentaryRealignment" || diagnostic && terminal.State == "TargetNotEstablished")
                        {
                            var bounded = downstream with { Branches = [branch with
                                { Cuts = branch.Cuts.TakeWhile(c => c.Sequence <= terminal.Sequence).ToArray() }] };
                            if (diagnostic) entry = NasdaqObjectiveControl.Evaluate(bounded, terminal.AsOfUtc);
                            else if (baseline.Resolved) entry = NasdaqIntegratedEntry.Evaluate(bounded, terminal.AsOfUtc);
                            if (entry != null && baseline.Resolved) entries[arm].Add(entry);
                            if (arm == 'A' && baseline.Resolved) Assert.Equal(baseline.Stop, entry!.State);
                        }
                        branches.Add(new
                        {
                            branch.MarketEvent.MarketEventId, branch.MarketEvent.ReferenceKey, branch.Trigger.Kind,
                            terminal.AsOfUtc, terminal.State, observed.Fvg, observed.Pullback,
                            aligned = entry?.SignalCloseUtc ?? observed.Realignment,
                            protection = entry?.State ?? observed.ProtectionState,
                            geometry = entry?.Geometry ?? observed.Geometry,
                            contacts = entry?.TargetContacts,
                            distance = objective != null && observed.Geometry != null ?
                                Math.Abs(objective.Price - Close(terminal.AsOfUtc)) : (decimal?)null
                        });
                    }
                }
                paths.Add(new
                {
                    arm, choice.Status, diagnostic, veto, objective?.Price, objective?.SelectedAtUtc,
                    ids = objective?.References.Select(r => r.Id), contact = hit?.AvailableAtUtc, hitId = hit?.EvidenceId,
                    distance = objective == null ? (decimal?)null : Math.Abs(objective.Price - Close(objective.SelectedAtUtc)),
                    atConfirmation = !veto && objective != null && confirm.HasValue ?
                        Math.Abs(objective.Price - Close(confirm.Value)) : (decimal?)null, branches
                });
            }
            inventory.Add(new
            {
                key, original.Category, original.Price, buy, at, close, confirm, baseline.Resolved, independent,
                baseline.Stop, original.FirstMaterialBlocker, original.Crossing!.EvidenceId,
                selection = frozen.Step?.AsOfUtc, considered = policy?.Considered.Select(r => r.Id),
                historical = policy?.Contact?.AvailableAtUtc, group.Last().Lane.CandidateValidity,
                levels = levels.Select(l => new
                {
                    l.Reference.Id, l.Reference.Category, l.Reference.Price, l.Reference.SourceTimeframe, l.Reference.HighSide,
                    l.Reference.FormationAtUtc, l.Reference.AvailableAtUtc, l.Status, l.Favorable, l.FirstGap,
                    sources = l.Reference.SourceCandles.Select(c => c.OpenTimeUtc),
                    contact = l.Contact?.AvailableAtUtc, evidence = l.Contact?.EvidenceId,
                    later = l.Status == "Intact" ? HitSide(l.Reference) : null
                }), paths
            });
            object? HitSide(ContextualLiquidityReference r)
            {
                var m = market.FirstOrDefault(m => m.Candle.OpenTimeUtc >= at &&
                    (r.HighSide ? m.Candle.High >= r.Price : m.Candle.Low <= r.Price));
                return m == null ? null : new { m.EvidenceId, m.AvailableAtUtc };
            }
        }
        var post = Slice("M1", prep.AddHours(-6), session.Horizon);
        var observations = post.Candles.Concat(request.M5.Candles).Select(c =>
            new NasdaqObservedCandle(c, c.CloseTimeUtc, $"{c.Timeframe}/{c.OpenTimeUtc:O}"));
        var results = entries.Select(pair =>
        {
            var ordered = pair.Value.OrderBy(e => e.AsOfUtc).ToArray();
            var simulation = ordered.Length == 0 ? null : pair.Key == 'E'
                ? NasdaqObjectiveOutcome.Evaluate(ordered, observations, session.Horizon)
                : NasdaqIntegratedTradeOutcome.Evaluate(ordered, observations, session.Horizon);
            if (pair.Key == 'A')
            {
                if (simulation != null)
                {
                    var mirror = NasdaqObjectiveOutcome.Evaluate(ordered, observations, session.Horizon);
                    Assert.Equal(simulation.Reason, mirror.Reason);
                    Assert.Equal(JsonSerializer.Serialize(simulation.Outcome, Json), JsonSerializer.Serialize(mirror.Outcome, Json));
                }
                var check = JsonSerializer.SerializeToElement(new { simulation?.Reservation.ReservedAtUtc,
                    simulation?.Reason, simulation?.Outcome }, Json);
                Assert.True(JsonElement.DeepEquals(session.Integrated, check), $"{day} {check} vs {session.Integrated}");
            }
            return new { arm = pair.Key, simulation?.Reservation, simulation?.Reason, simulation?.Outcome };
        }).ToArray();
        return new { day, hash, index.Trace, session.Horizon, inventory, results };
    }
}
