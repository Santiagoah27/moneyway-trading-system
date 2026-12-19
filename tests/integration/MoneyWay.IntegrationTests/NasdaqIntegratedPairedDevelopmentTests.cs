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

public sealed class NasdaqIntegratedPairedDevelopmentTests
{
    private const string Seal = "80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }, MaxDepth = 128
    };

    private sealed record Dataset(string Path, string PacketSha256, DateOnly[] Sessions,
        Dictionary<string, NasdaqRetrospectiveSourcePin> Sources);

    private static string Read(string path, string seal)
    {
        var content = File.ReadAllText(path).Replace("\r\n", "\n");
        Assert.Equal(seal, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content))));
        return content;
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void VerifyControlThenCompare()
    {
        var root = Environment.GetEnvironmentVariable("MONEYWAY_BINDING_DEVELOPMENT_ROOT")!;
        var docs = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../..", "docs/research"));
        var path = Path.Combine(docs, "nasdaq-integrated-development-v2");
        Read(path + "-protocol.md", "1a38ac1c718380aba591530daffd8b47db54e9c999e5f82632e7f87ad7ade913");
        var protocol = Read(Path.Combine(docs, "nasdaq-integrated-development-v1.json"), Seal);
        Dictionary<DateOnly, JsonElement> Index(string file, string hash) =>
            Read(Path.Combine(docs, file + ".ndjson"), hash).Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(l => JsonSerializer.Deserialize<JsonElement>(l)).ToDictionary(d => d.GetProperty("day").Deserialize<DateOnly>());
        var stages = Index("nasdaq-directional-models-v1-stages", "86cc50a87d6e155c20fee8076a5526d1fec0f968cd800c359ebc32ebaaa1a0af");
        var baseline = Index("nasdaq-integrated-development-v1-sessions", "57798ddb0c7323a9b572ae87ad34a3071587b7ae9ec7cc406b067e1acfe9bacb");
        var control = new Dictionary<DateOnly, JsonElement>();
        var output = new List<string>();
        using var document = JsonDocument.Parse(protocol);
        var datasets = document.RootElement.GetProperty("population").Deserialize<Dataset[]>(Json)!;
        Assert.Equal(64, datasets.SelectMany(d => d.Sessions).Distinct().Count());

        foreach (var verify in new[] { true, false })
        {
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
                    var stage = stages[day];
                    Assert.Equal(hash, stage.GetProperty("packet").GetString());
                    var digest = stage.GetProperty("trace").GetString()!;
                    var runs = Replay(day, scope, hash, frames, counts, verify, digest, baseline[day]);
                    if (verify) control.Add(day, runs.Single());
                    else output.Add(JsonSerializer.Serialize(new { day, hash, digest, controls = counts,
                        horizon = baseline[day].GetProperty("horizon"), arms = runs.Prepend(control[day]) }, Json));
                }
            }
            if (verify) Gate(control.Values.ToArray());
        }
        Assert.Equal(64, output.Count);
        var text = string.Join("\n", output) + "\n";
        if (Environment.GetEnvironmentVariable("MONEYWAY_PAIRED_EXPORT") is { } export)
        {
            using var file = new FileStream(export, FileMode.CreateNew);
            file.Write(Encoding.UTF8.GetBytes(text));
        }
        else Assert.Equal(File.ReadAllText(path + ".ndjson").Replace("\r\n", "\n"), text);
    }

    private static void Gate(JsonElement[] days)
    {
        Assert.Equal(64, days.Length);
        var rows = days.SelectMany(d => d.GetProperty("rows").EnumerateArray()).ToArray();
        Assert.Equal(136, rows.Length);
        Assert.Equal(136, rows.Select(r => r.GetProperty("key").GetString()).Distinct().Count());
        int Count(string name) => rows.Count(r => r.GetProperty(name).ValueKind is not (JsonValueKind.Null or JsonValueKind.False));
        Assert.Equal(new[] { 74, 46, 27, 23, 11, 3 },
            new[] { "confirmed", "resolved", "fvg", "pullback", "aligned", "geometry" }.Select(Count).ToArray());
        Assert.Equal(2, days.Count(d => d.GetProperty("reserved").ValueKind != JsonValueKind.Null));
        var trade = Assert.Single(days.Select(d => d.GetProperty("outcome")),
            x => x.ValueKind == JsonValueKind.Object && x.GetProperty("entryUtc").ValueKind != JsonValueKind.Null);
        Assert.Equal("TakeProfit", trade.GetProperty("status").GetString());
        Assert.Equal(0.290248m, decimal.Round(trade.GetProperty("grossR").GetDecimal(), 6));
    }

    private static JsonElement[] Replay(DateOnly day, NasdaqRetrospectiveScope scope, string hash,
        Dictionary<string, CandleSeries> frames, int[] controls, bool verify, string digest, JsonElement baseline)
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
        var paired = verify ? NasdaqHistoricalLifecycleComparison.CompareSession(request, post, 3) : null;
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

        var horizon = baseline.GetProperty("horizon").GetDateTimeOffset();
        var observations = post.Candles.Concat(request.M5.Candles).Select(c =>
            new NasdaqObservedCandle(c, c.CloseTimeUtc, $"{c.Timeframe}/{c.OpenTimeUtc:O}")).ToArray();
        var arms = verify ? new[] { NasdaqIntegratedArm.A } : [NasdaqIntegratedArm.B, NasdaqIntegratedArm.C];
        return arms.Select(arm =>
        {
            var run = NasdaqIntegratedExperimentV2.Run(arm, trace, prefixes, observations, horizon, hash);
            Assert.False(run.CanonicalAdmissionPermitted || run.OperationalSignal || run.EntryAuthorized);
            var simulation = run.Simulation;
            var reserved = simulation?.Reservation.ReservedAtUtc;
            var outcome = simulation?.Outcome;
            var rows = new List<object>();
            foreach (var lane in run.Lanes)
            {
                var group = trace.Steps.SelectMany(s => s.References.Where(r => r.CandidateId == lane.Key)
                    .Select(r => (s.AsOfUtc, Ref: r))).ToArray();
                var first = group[0].Ref;
                var last = group[^1].Ref;
                var branch = lane.Path?.Branches.Single();
                var entry = lane.Entry;
                var confirmed = group.FirstOrDefault(x => x.Ref.Replacement is { Compatible: true, Claims.Count: > 0 }).Ref;
                var attempt = entry?.Geometry != null && entry.AsOfUtc == reserved;
                var anchors = group.Where(x => x.Ref.Replaced).Select(x => new
                    { x.AsOfUtc, anchor = x.Ref.Replacement?.Anchor.Candle.OpenTimeUtc });
                var target = lane.Objective.Selected;
                var cuts = branch?.Cuts ?? [];
                var aligned = entry?.SignalCloseUtc;
                rows.Add(new
                {
                    lane.Key, first.Category, first.Price, crossing = first.Crossing!.Candle.OpenTimeUtc,
                    known = first.Crossing.AvailableAtUtc, first.Preparation, first.Window, first.Episode,
                    original = last.OriginalAnchor?.Candle.OpenTimeUtc, anchors,
                    active = last.Replacement?.Anchor.Candle.OpenTimeUtc, last.DemonstratedIntervals,
                    structural = last.Progress != "StructuralAvailabilityUnavailable" && last.Replacement != null,
                    confirmed = confirmed != null, confirmation = confirmed?.EvaluatedM5?.AvailableAtUtc,
                    claims = confirmed?.Replacement?.Claims.Select(x => x.Id),
                    arbitration = confirmed?.Replacement?.Arbitration.Reason,
                    resolved = group.Any(x => x.Ref.DocumentaryReady), trigger = branch?.Trigger.Kind,
                    branch?.TriggerValidity, marketEvent = branch?.MarketEvent.MarketEventId,
                    objective = new { lane.Objective.Status, lane.SelectedAt, target?.Price,
                        ids = target?.References.Select(r => r.Id), lane.Contact },
                    fvg = cuts.FirstOrDefault(c => c.Continuation != null)?.AsOfUtc,
                    pullback = cuts.FirstOrDefault(c => c.Scan?.Attempts.Count > 0)?.AsOfUtc,
                    aligned, stop = entry?.ActiveStop, lane.Tp, entry?.Geometry, lane.Terminal, attempt,
                    result = attempt ? simulation!.Reason : null,
                    transitions = cuts.Where((c, i) => i == 0 || cuts[i - 1].State != c.State)
                        .Select(c => new { c.AsOfUtc, c.State, zone = c.Continuation?.Formation.Id }),
                    blockers = (lane.Path?.Source ?? last).Blockers.Concat(entry?.Blockers ?? []).Distinct()
                });
            }
            if (verify)
            {
                Assert.NotNull(paired);
                Assert.Equal(horizon, paired.ContinuousObservationCutUtc);
                var paths = run.Lanes.Select(l => l.Path).OfType<NasdaqDownstreamReport>().ToList();
                var entries = run.Lanes.Select(l => l.Entry).OfType<NasdaqIntegratedEntryReport>().ToList();
                // Hash the exact V1 wire representation without storing another set of replay files.
                using var sha = SHA256.Create();
                using (var sink = new CryptoStream(Stream.Null, sha, CryptoStreamMode.Write))
                using (var zip = new System.IO.Compression.GZipStream(sink, System.IO.Compression.CompressionLevel.Fastest))
                    JsonSerializer.Serialize(zip, new { Seal, hash, trace, paths, entries, simulation, paired }, Json);
                Assert.Equal(digest, Convert.ToHexStringLower(sha.Hash!));
                Assert.Equal(baseline.GetProperty("candidates").EnumerateArray().Select(x => x.GetProperty("candidateId").GetString()),
                    run.Lanes.Select(l => l.Key));
                Assert.True(JsonElement.DeepEquals(baseline.GetProperty("integrated"),
                    JsonSerializer.SerializeToElement(new { simulation?.Reservation.ReservedAtUtc, simulation?.Reason, simulation?.Outcome }, Json)));
            }
            return JsonSerializer.SerializeToElement(new { arm, run.ConfigurationId, rows, reserved,
                simulation?.Reason, outcome, excursion = Excursion(outcome, post) }, Json);
        }).ToArray();
    }

    private static object? Excursion(NasdaqResearchSimulationOutcome? trade, CandleSeries minutes)
    {
        if (trade?.EntryPrice is not { } price || trade.ExitEvidenceCloseUtc is not { } exit) return null;
        var bars = minutes.Candles.Where(c => c.OpenTimeUtc >= trade.EntryUtc && c.CloseTimeUtc < exit).ToArray();
        if (bars.Length == 0) return null;
        var buy = trade.Direction == M5FvgDirection.Bullish;
        return new { minutes = bars.Length, mfe = bars.Max(c => buy ? c.High - price : price - c.Low),
            mae = bars.Max(c => buy ? price - c.Low : c.High - price) };
    }
}
