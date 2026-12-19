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

public sealed class NasdaqStopSynchronizationDevelopmentTests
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

    private sealed record PriorDay(DateOnly Day, PriorRow[] Inventory, JsonElement[] Results);
    private sealed record PriorRow(string Key, PriorPath[] Paths);
    private sealed record PriorPath(char Arm, decimal? Price, string[]? Ids, PriorBranch[] Branches);
    private sealed record PriorBranch(string MarketEventId, string ReferenceKey, DateTimeOffset? Aligned, string? Protection);

    private static string Read(string path, string hash)
    {
        var text = File.ReadAllText(path).Replace("\r\n", "\n");
        Assert.Equal(hash, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))));
        return text;
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void CompareStopPolicies()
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
        var pinned = Read(results + ".ndjson", "b34d1394bacb702ec7ca664801c183c9a605fdac43c8d270688815e0560d711a")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonSerializer.Deserialize<PriorDay>(l, Json)!)
            .ToDictionary(d => d.Day);
        results = Path.Combine(docs, "nasdaq-structural-tp-v1");
        Read(results + "-protocol.md", "51e4e9cc4e107d419261215cd146aa160903364c573c1f174dfaa4be494828b0");
        var exits = Read(results + ".ndjson", "0de37e48cdb813488ac9ba0854e36a8a5dc7d5e709316454d157b1e392eaf7e9")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonSerializer.Deserialize<JsonElement>(l))
            .ToDictionary(d => d.GetProperty("day").Deserialize<DateOnly>());
        results = Path.Combine(docs, "nasdaq-stop-synchronization-v1");
        Read(results + "-protocol.md", "777385cd3c7e4da8c593140976e9328807f07a5198b4b1c58da165fafea9d965");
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
                output.Add(JsonSerializer.Serialize(Replay(day, scope, hash, frames, session, index, pinned[day], exits[day]), Json));
            }
        }
        Assert.Equal(64, output.Count);
        var result = string.Join("\n", output) + "\n";
        if (Environment.GetEnvironmentVariable("MONEYWAY_SYNC_EXPORT") is { } export)
        {
            using var file = new FileStream(export, FileMode.CreateNew);
            file.Write(Encoding.UTF8.GetBytes(result));
        }
        else Assert.Equal(File.ReadAllText(results + ".ndjson").Replace("\r\n", "\n"), result);
    }

    private static object Replay(DateOnly day, NasdaqRetrospectiveScope scope, string hash,
        Dictionary<string, CandleSeries> frames, Session session, Index index, PriorDay prior, JsonElement exits)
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
        var entries = new[] { "AA", "AB", "AC", "AD", "BA", "BB", "BC", "BD", "EA" }
            .ToDictionary(p => p, _ => new List<NasdaqIntegratedEntryReport>());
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
            var priorPaths = prior.Inventory.Single(r => r.Key == key).Paths;
            var priorB = priorPaths.Single(p => p.Arm == 'B');
            var priorD = priorPaths.Single(p => p.Arm == 'D');
            Assert.Equal(priorB.Branches, priorD.Branches);
            if (priorB.Branches.Length > 0) Assert.Equal(priorB.Ids, priorD.Ids);
            var cache = new Dictionary<(decimal?, DateTimeOffset?, bool), NasdaqDownstreamReport>();
            NasdaqObservedCandle? Hit(decimal price, DateTimeOffset start) => market.FirstOrDefault(m =>
                m.Candle.OpenTimeUtc >= start && (buy ? m.Candle.High >= price : m.Candle.Low <= price));
            foreach (var arm in "ABE")
            {
                var choice = arm is 'A' or 'E' ? armA : NasdaqSessionObjective.Select(arm, levels, close, at, opening);
                var objective = choice.Selected;
                var hit = objective == null ? null : Hit(objective.Price, objective.SelectedAtUtc);
                var veto = hit != null && hit.AvailableAtUtc <= confirm;
                var diagnostic = arm == 'E' && objective == null &&
                    (policy?.Status == "FavorableTargetUnavailable" || policy?.Contact?.AvailableAtUtc <= opening);
                var expected = priorPaths.Single(p => p.Arm == arm);
                Assert.Equal(expected.Ids, objective?.References.Select(r => r.Id).ToArray());
                Assert.Equal(expected.Price, objective?.Price);
                var seen = 0;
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
                        seen++;
                        var pinnedBranch = expected.Branches.Single(b => b.MarketEventId == branch.MarketEvent.MarketEventId &&
                            b.ReferenceKey == branch.MarketEvent.ReferenceKey);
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
                            Assert.Equal(terminal.AsOfUtc, pinnedBranch.Aligned);
                            var signal = market.Single(m => m.AvailableAtUtc == terminal.AsOfUtc).Candle;
                            var feed = evidence.Concat(request.M5.Candles.Select(c =>
                                new NasdaqObservedCandle(c, c.CloseTimeUtc, $"M5/{c.OpenTimeUtc:O}"))).ToArray();
                            ExitStudy Inspect(IEnumerable<NasdaqObservedCandle> rows) =>
                                NasdaqStructuralExit.Inspect(day, signal, branch.Trigger.Direction, objective, sessions, rows, hash);
                            var study = Inspect(feed.Where(r => r.AvailableAtUtc <= terminal.AsOfUtc));
                            Assert.Equal(JsonSerializer.Serialize(study, Json), JsonSerializer.Serialize(Inspect(feed), Json));
                            var control = study.Choices[0];
                            Assert.Equal(pinnedBranch.Protection, control.State);
                            Assert.Equal(entry?.Geometry ?? observed.Geometry, control.Geometry);
                            Assert.Equal(entry?.ActiveStop?.Id ?? observed.StopId, study.StopId);
                            Assert.Equal(entry?.ProposedTarget?.SelectedIds ?? observed.TargetIds, control.Ids);
                            var priorRows = exits.GetProperty("inventory").EnumerateArray()
                                .Where(r => r.GetProperty("arm").GetString() == arm.ToString()).ToArray();
                            var identity = branch.MarketEvent;
                            var pinnedStudy = priorRows.Single(r => r.GetProperty("key").GetString() == key &&
                                r.GetProperty("marketEventId").GetString() == identity.MarketEventId &&
                                r.GetProperty("referenceKey").GetString() == identity.ReferenceKey).GetProperty("study");
                            Assert.True(JsonElement.DeepEquals(pinnedStudy, JsonSerializer.SerializeToElement(study, Json)));
                            if (arm == 'E')
                            {
                                if (baseline.Resolved) entries["EA"].Add(entry!);
                                continue;
                            }
                            var anchor = lane.Replacement!.Anchor;
                            var peers = priorRows.Where(r => r.GetProperty("study").GetProperty("at").GetDateTimeOffset() == study.At &&
                                r.GetProperty("study").GetProperty("buy").GetBoolean() == buy)
                                .Select(r => r.GetProperty("key").GetString()!).Where(k => k != key).Distinct().ToArray();
                            var reservation = Original($"{arm}{arm}").GetProperty("reservation");
                            if (study.StopId == null && reservation.ValueKind != JsonValueKind.Null)
                                Assert.Equal(JsonValueKind.Null, reservation.GetProperty("reservedAtUtc").ValueKind);
                            StopComparison Compare(NasdaqDownstreamBranch path, NasdaqObservedCandle[] rows, DateTimeOffset t) =>
                                NasdaqStopSynchronization.Compare(day, path, anchor.Candle, objective!, sessions, rows,
                                    hash, arm, t, baseline.Resolved, peers, null);
                            var prefix = Compare(bounded.Branches.Single(), feed.Where(r => r.AvailableAtUtc <= study.At).ToArray(), study.At);
                            Assert.Equal(JsonSerializer.Serialize(prefix, Json), JsonSerializer.Serialize(Compare(branch, feed, study.At), Json));
                            var comparison = Compare(branch, feed, end);
                            Assert.Equal(JsonSerializer.Serialize(prefix.Initial, Json), JsonSerializer.Serialize(comparison.Initial, Json));
                            Assert.Equal(study.Choices[arm - 'A'].Geometry, comparison.Initial[0].Geometry);
                            inventory.Add(new
                            {
                                key, arm, baseline.Resolved, identity.MarketEventId, identity.ReferenceKey,
                                crossing = crossing.Candle.OpenTimeUtc, crossingKnown = at, anchor = anchor.Candle.OpenTimeUtc,
                                branch.TriggerValidity, trigger = branch.Trigger.ConfirmedAtUtc, observed.Fvg,
                                zone = terminal.Continuation!.Formation.Id, observed.Pullback, objective = objective!.Price,
                                lane.Blockers, study.At, study.Signal, study.Buy, study.StopReason, study.Stops,
                                study.PendingExtreme, comparison
                            });
                            if (!baseline.Resolved) continue;
                            Assert.NotNull(entry);
                            void Include(NasdaqIntegratedEntryReport source, StopChoice selection)
                            {
                                var list = entries[$"{arm}{selection.Policy}"];
                                if (selection.Geometry == null)
                                {
                                    if (arm == 'A') list.Add(source);
                                    return;
                                }
                                Assert.NotNull(source.ProposedTarget);
                                list.Add(source with
                                {
                                    ActiveStop = selection.Pivot, Geometry = selection.Geometry, State = "DocumentaryGeometry",
                                    ProposedTarget = source.ProposedTarget with
                                    {
                                        SelectedIds = selection.Target.Ids, TargetPrice = selection.Target.Price,
                                        RewardDistancePoints = selection.Geometry.RewardPoints,
                                        ReasonCode = $"{NasdaqStopSynchronization.Id}/{arm}/{selection.Policy}"
                                    }
                                });
                            }
                            foreach (var selection in comparison.Initial) Include(entry, selection);
                            if (comparison.Wait is { Decision: { Geometry: not null } fresh, Frozen: { } stop })
                            {
                                var cut = branch.Cuts.Single(c => c.AsOfUtc == fresh.At);
                                var scan = cut.Scan!;
                                var decision = cut with
                                {
                                    Evidence = branch.Cuts.TakeWhile(c => c.AsOfUtc <= fresh.At).SelectMany(c => c.Evidence).ToArray(),
                                    Scan = scan with { Attempts = scan.Attempts.Where(a => a.StartUtc >= stop.ConfirmedAtUtc).ToArray() }
                                };
                                var updated = bounded with { Branches = [branch with { Cuts = [decision] }] };
                                var retry = NasdaqIntegratedEntry.Evaluate(updated, fresh.At);
                                Assert.Equal(stop, retry.ActiveStop);
                                Assert.Equal(fresh.At, retry.SignalCloseUtc);
                                Include(retry, fresh);
                            }
                        }
                        else Assert.Null(pinnedBranch.Aligned);
                    }
                }
                Assert.Equal(expected.Branches.Length, seen);
            }
        }
        JsonElement Original(string pair) => exits.GetProperty("results").EnumerateArray()
            .Single(r => r.GetProperty("arm").GetString() == pair);
        var post = Slice("M1", prep.AddHours(-6), session.Horizon);
        var observations = post.Candles.Concat(request.M5.Candles).Select(c =>
            new NasdaqObservedCandle(c, c.CloseTimeUtc, $"{c.Timeframe}/{c.OpenTimeUtc:O}"));
        var results = entries.Select(pair =>
        {
            var ordered = pair.Value.OrderBy(e => e.AsOfUtc).ToArray();
            var simulation = ordered.Length == 0 ? null : pair.Key == "EA"
                ? NasdaqObjectiveOutcome.Evaluate(ordered, observations, session.Horizon)
                : NasdaqIntegratedTradeOutcome.Evaluate(ordered, observations, session.Horizon);
            if (pair.Key[1] == 'A')
            {
                var arm = pair.Key == "BA" ? "BB" : pair.Key;
                var check = JsonSerializer.SerializeToElement(new { arm, simulation?.Reservation,
                    simulation?.Reason, simulation?.Outcome }, Json);
                Assert.True(JsonElement.DeepEquals(Original(arm), check), $"{day} {check}");
            }
            return new { arm = pair.Key, simulation?.Reservation, simulation?.Reason, simulation?.Outcome };
        }).ToArray();
        return new { day, hash, index.Trace, session.Horizon, inventory, results };
    }
}
