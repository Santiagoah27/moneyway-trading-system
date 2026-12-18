using System.Globalization;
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

public sealed class NasdaqIntegratedDevelopmentStudy
{
    private const string Seal = "80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }, MaxDepth = 128
    };

    private sealed record Dataset(string Path, string PacketSha256, DateOnly[] Sessions,
        Dictionary<string, NasdaqRetrospectiveSourcePin> Sources);

    public sealed class StudyFactAttribute : FactAttribute
    {
        public StudyFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("MONEYWAY_STUDY_OUTPUT") is null)
                Skip = "Opt-in replay requires pinned packets, protocol and a fresh output directory.";
        }
    }

    [StudyFact]
    public void ReplayFrozenInventory()
    {
        var folder = Environment.GetEnvironmentVariable("MONEYWAY_STUDY_OUTPUT");
        Assert.NotNull(folder);
        var root = Environment.GetEnvironmentVariable("MONEYWAY_BINDING_DEVELOPMENT_ROOT")!;
        var protocol = File.ReadAllText(Environment.GetEnvironmentVariable("MONEYWAY_STUDY_PROTOCOL")!).Replace("\r\n", "\n");
        Assert.Equal(Seal, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(protocol))));
        using var document = JsonDocument.Parse(protocol);
        var datasets = document.RootElement.GetProperty("population").Deserialize<Dataset[]>(Json)!;
        Assert.Equal(64, datasets.SelectMany(d => d.Sessions).Distinct().Count());
        Assert.False(Directory.Exists(folder));
        Directory.CreateDirectory(folder);
        using var output = new StreamWriter(Path.Combine(folder, "sessions.ndjson")) { AutoFlush = true };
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
            var controls = new[] { 0, 2 }.Select(offset => Project(packet.Frames.Single(f => f.Timeframe == "H1"), offset, scope)).ToArray();
            foreach (var day in dataset.Sessions)
            {
                var prep = NasdaqRetrospectiveScope.Preparation(day);
                var counts = controls.Select(s => s.Candles.Count(c => c.OpenTimeUtc >= prep.AddHours(-15) && c.CloseTimeUtc <= prep)).ToArray();
                var result = Replay(day, scope, hash, frames, counts, folder);
                output.WriteLine(JsonSerializer.Serialize(result, Json));
            }
        }
    }

    private static object Replay(DateOnly day, NasdaqRetrospectiveScope scope, string hash,
        Dictionary<string, CandleSeries> frames, int[] controls, string folder)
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
        var paired = NasdaqHistoricalLifecycleComparison.CompareSession(request, post, 3);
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
        var finalCoverage = NasdaqCausalCrossingM5Binding.Evaluate(day, end, request.M1.ProviderId,
            request.M1.Symbol, request.H1.Candles.Concat(request.M5.Candles).Concat(request.M1.Candles)
                .Select(c => new NasdaqObservedCandle(c, c.CloseTimeUtc, $"{c.Timeframe}/{c.OpenTimeUtc:O}")), hash);
        Assert.All(finalCoverage.Bindings, binding =>
        {
            Assert.NotNull(binding.Contrast);
            var last = trace.Steps[^1].References.Single(r => r.Category == binding.Category);
            Assert.Equal(binding.Contrast.DemonstratedCrossingIntervals, last.DemonstratedIntervals);
        });
        Assert.All(controls, count => Assert.True(count < 15));
        Assert.All(trace.Steps.Skip(30), step => Assert.Equal(4, step.References.Count));
        // Recompute an early decision without exposing any later prefix to the lifecycle.
        var early = opening.AddMinutes(5);
        var truncated = NasdaqIntegratedCausalLifecycle.Run(day, trace.Configuration, early,
            prefixes.Where(p => p.AsOfUtc != opening && p.AsOfUtc <= early));
        Assert.Equal(JsonSerializer.Serialize(truncated.Steps, Json),
            JsonSerializer.Serialize(trace.Steps.Where(s => s.AsOfUtc <= early), Json));
        var entries = new List<NasdaqIntegratedEntryReport>();
        var paths = new List<NasdaqDownstreamReport>();
        var candidates = new List<object>();
        foreach (var group in trace.Steps.SelectMany(s => s.References.Where(r => r.CandidateId != null)
            .Select(r => (Step: s, Ref: r))).GroupBy(x => x.Ref.CandidateId))
        {
            var last = group.Last().Ref;
            var first = group.FirstOrDefault(x => x.Ref.DocumentaryReady, group.Last());
            var branch = first.Ref;
            NasdaqIntegratedEntryReport? entry = null;
            NasdaqDownstreamBranch? path = null;
            if (branch.DocumentaryReady)
            {
                var upstream = trace with { Steps = trace.Steps.TakeWhile(s => s.Sequence <= first.Step.Sequence).ToArray(), Stop = "AsOfUtc" };
                var downstream = NasdaqIntegratedDownstream.Run(upstream, branch.Category,
                    prefixes.Where(p => p.Sequence >= first.Step.Sequence), end.AddMinutes(-1));
                paths.Add(downstream);
                path = downstream.Branches.Single();
                if (path.FirstComplete is { } decision)
                {
                    var bounded = downstream with { Branches = [path with
                        { Cuts = path.Cuts.TakeWhile(c => c.Sequence <= decision.Sequence).ToArray() }] };
                    entry = NasdaqIntegratedEntry.Evaluate(bounded, decision.AsOfUtc);
                    entries.Add(entry);
                }
            }
            candidates.Add(new
            {
                last.CandidateId, last.Category, last.DemonstratedIntervals, crossing = last.Crossing!.Candle.OpenTimeUtc,
                first = group.First().Ref.FirstMaterialBlocker, last.Window,
                equality = last.Progress == "StructuralAvailabilityUnavailable" &&
                    last.OriginalAnchor?.Candle.OpenTimeUtc == last.Crossing.Candle.OpenTimeUtc,
                revisions = group.Count(x => x.Ref.Replaced), last.CandidateValidity,
                confirmed = group.Any(x => x.Ref.Replacement?.Compatible == true && x.Ref.Replacement.Claims.Count > 0),
                resolved = branch.DocumentaryReady, trigger = path?.Trigger.Kind,
                fvg = path?.Cuts.Any(c => c.Continuation != null) == true,
                pullback = path?.Cuts.Any(c => c.Scan?.Attempts.Count > 0) == true,
                aligned = entry != null, geometry = entry?.Geometry,
                stop = entry?.State ?? path?.Cuts.LastOrDefault()?.State ?? last.Progress,
                blockers = group.SelectMany(x => x.Ref.Blockers).Concat(entry?.Blockers ?? []).Distinct().ToArray()
            });
        }
        var horizon = paired.ContinuousObservationCutUtc;
        var observations = post.Candles.Concat(request.M5.Candles).Select(c =>
            new NasdaqObservedCandle(c, c.CloseTimeUtc, $"{c.Timeframe}/{c.OpenTimeUtc:O}"));
        var simulation = entries.Count == 0 ? null : NasdaqIntegratedTradeOutcome.Evaluate(entries, observations, horizon);
        using (var file = File.Create(Path.Combine(folder, day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".json.gz")))
        using (var zip = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            JsonSerializer.Serialize(zip, new { Seal, hash, trace, paths, entries, simulation, paired }, Json);
        object Control(NasdaqHistoricalLifecycleComparison.CandidateResult arm) =>
            new { arm.FirstBlocker, arm.Simulation.ReservedAtUtc, arm.Outcome };
        return new { day, complete, controls, trace.Stop, candidates, horizon, v2 = Control(paired.V2), v3 = Control(paired.V3),
            integrated = new { simulation?.Reservation.ReservedAtUtc, simulation?.Reason, simulation?.Outcome } };
    }
}
