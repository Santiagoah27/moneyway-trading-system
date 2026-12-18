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

public sealed class NasdaqDirectionalComparisonTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed record Candidate(string CandidateId, string Category, DateTimeOffset Crossing, string Window,
        bool Resolved, string[] Blockers, JsonElement Geometry, string Stop);
    private sealed record Milestones(DateTimeOffset Cross, string Episode, DateTimeOffset? Confirm,
        DateTimeOffset? Fvg, DateTimeOffset? Aligned, DateTimeOffset? Entry, DateTimeOffset? Invalid);
    private sealed record Index(DateOnly Day, string Packet, Dictionary<string, Milestones> Rows);
    private sealed record Session(DateOnly Day, Candidate[] Candidates);
    private sealed record Dataset(string Path, string PacketSha256, DateOnly[] Sessions);

    private static string Read(string path, string hash)
    {
        var text = File.ReadAllText(path).Replace("\r\n", "\n");
        Assert.Equal(hash, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))));
        return text;
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void ComparePinnedDirectionalModels()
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
                Assert.Equal(hash, stages[day].Packet);
                output.Add(JsonSerializer.Serialize(Compare(sessions[day], stages[day], frames, scope.RawStart.AddHours(-3)), Json));
            }
        }
        Assert.Equal(64, output.Count);
        var result = string.Join("\n", output) + "\n";
        if (Environment.GetEnvironmentVariable("MONEYWAY_DIRECTION_EXPORT") is { } export)
        {
            using var file = new FileStream(export, FileMode.CreateNew);
            file.Write(Encoding.UTF8.GetBytes(result));
        }
        else Assert.Equal(File.ReadAllText(research + "-paired.ndjson").Replace("\r\n", "\n"), result);
    }

    private static object Diagnose(NasdaqH4DirectionReport report) => new
    {
        report.RequiredBars, report.Blocker, report.Directions,
        missing = Enumerable.Range(1, report.RequiredBars).Select(i => report.ExpectedCloseUtc.AddHours(-4 * i))
            .Except(report.Sources.Select(r => r.Observation.Candle.OpenTimeUtc)),
        profiles = report.Profiles.Select(p =>
        {
            var e = p.Evidence;
            var m = e.StructureEvidence;
            return new
            {
                m.Profile.LeftBars, m.Status, m.HighRelation, m.LowRelation, m.Classification,
                highs = m.ConfirmedPivots.Count(x => x.Kind == H4PivotKind.High),
                lows = m.ConfirmedPivots.Count(x => x.Kind == H4PivotKind.Low),
                pending = e.ProvisionalReferences.Count, e.ContextReason, persistent = p.Persistent.Status,
                wick = p.Wickfill.Scenario.Decision.Status, retained = p.Retained.Decision.Status,
                events = e.ContextEvents.Select(x => new { x.Kind, x.ObservedAtUtc, x.Direction }),
                p.Directions
            };
        })
    };

    private static object Compare(Session session, Index index, Dictionary<string, CandleSeries> frames, DateTimeOffset from)
    {
        var prep = NasdaqRetrospectiveScope.Preparation(session.Day);
        var end = prep.AddMinutes(210);
        var hourly = prep.AddHours(-15);
        var london = prep.AddHours(-6);
        CandleSeries Slice(string key, DateTimeOffset start)
        {
            var s = frames[key];
            return new(s.ProviderId, s.Symbol, s.Timeframe,
                s.Candles.Where(c => c.OpenTimeUtc >= start && c.CloseTimeUtc <= end));
        }
        CandleSeries[] input = [Slice("H4", from), Slice("H1", hourly), Slice("M5", london), Slice("M1", london)];
        var cursor = new CanonicalMultiTimeframeReplayCursor(input);
        var cuts = new HashSet<DateTimeOffset> { prep };
        foreach (var x in index.Rows.Values)
            foreach (var t in new[] { x.Cross, x.Confirm, x.Fvg, x.Aligned })
                if (t.HasValue) cuts.Add(t.Value);
        var contexts = new Dictionary<DateTimeOffset, StrategyReplayContext>();
        while (cursor.TryAdvance(out var frame) && frame!.AsOfUtc < end)
            if (cuts.Contains(frame.AsOfUtc))
                contexts.Add(frame.AsOfUtc, new CreateStrategyReplayContextUseCase()
                    .ExecuteCanonical(MoneyWayNasdaqStrategyDefinition.Instance, frame));
        Assert.Equal(cuts.Count, contexts.Count);

        NasdaqObservedCandle Row(string key, Candle c) =>
            new(c, c.CloseTimeUtc, FormattableString.Invariant($"{key}/{c.OpenTimeUtc.AddHours(3).ToUnixTimeSeconds()}"));
        string[] names = ["H4", "H1", "M5"];
        var all = names.SelectMany((key, i) => input[i].Candles.Select(c => Row(key, c))).ToArray();
        var snapshot = NasdaqIntegratedLifecycleEvidence.FromDevelopment(session.Day, contexts[prep], index.Packet);
        var h4 = snapshot.Preparation;
        var episode = snapshot.Episode;
        var start = prep.AddHours(-4 * episode.RequiredBars);
        NasdaqObservedCandle[] Visible(DateTimeOffset at) => names.SelectMany((key, i) =>
            contexts[at].TryGetFrame(input[i].Timeframe, out var f) && f is not null
                ? f.AvailableCandles.Select(c => Row(key, c)) : []).ToArray();
        var timeline = cuts.Order().ToDictionary(t => t, t =>
        {
            var rows = Visible(t);
            DirectionalState Check(int period, DateTimeOffset begin)
            {
                var result = NasdaqDirectionalModels.Structure(period, begin, t, rows);
                Assert.Equal(JsonSerializer.Serialize(result, Json),
                    JsonSerializer.Serialize(NasdaqDirectionalModels.Structure(period, begin, t, all), Json));
                return result;
            }
            return (A: Check(240, start), B1: Check(60, hourly), B15: Check(15, london));
        });
        Assert.Equal(session.Candidates.Length, index.Rows.Count);
        var paired = new List<object>();
        foreach (var candidate in session.Candidates)
        {
            var x = index.Rows[candidate.CandidateId];
            Assert.Equal(candidate.Crossing.AddMinutes(1), x.Cross);
            var prefix = NasdaqIntegratedLifecycleEvidence.FromDevelopment(session.Day, contexts[x.Cross], index.Packet);
            var binding = NasdaqCausalCrossingM5Binding.Evaluate(session.Day, x.Cross, input[0].ProviderId, input[0].Symbol,
                prefix.Rows, index.Packet).Bindings.Single(b => b.Category == candidate.Category);
            Assert.EndsWith("/" + binding.Contrast!.FirstDemonstratedCrossing!.Evidence.EvidenceId, candidate.CandidateId);
            var level = binding.Reference!;
            var side = level.HighSide ? H4ResearchDirection.Sell : H4ResearchDirection.Buy;
            var ev = new DirectionalEvent(side, level.Price, x.Cross, x.Confirm, candidate.Resolved, x.Invalid, x.Entry);
            string Original(NasdaqH4DirectionReport report, string expected)
            {
                var actual = (report with { Probe = new(side, x.Cross, candidate.CandidateId) }).Compatibility;
                Assert.Equal(expected, actual.ToString());
                return actual switch
                {
                    H4Compatibility.DirectionSupported => "Supported",
                    H4Compatibility.DirectionContradicted => "Contradicted",
                    H4Compatibility.InsufficientCoverage => "Unavailable",
                    _ => "Indeterminate"
                };
            }
            // Only relate the immutable preparation snapshot to the side once the crossing is visible.
            Assert.Equal(h4.Directions, prefix.Window.Directions);
            Assert.Equal(episode.Directions, prefix.Episode.Directions);
            Assert.Equal(h4.ExpectedCloseUtc, prefix.Window.ExpectedCloseUtc);
            var original = Original(prefix.Window, candidate.Window);
            var extended = Original(prefix.Episode, x.Episode);
            var observations = new List<object>();
            void Stage(string stage, DateTimeOffset? instant)
            {
                if (instant is not { } t) return;
                var (a, b, q) = timeline[t];
                var c = NasdaqDirectionalModels.Rejection(ev, t, Visible(t));
                Assert.Equal(JsonSerializer.Serialize(c, Json),
                    JsonSerializer.Serialize(NasdaqDirectionalModels.Rejection(ev, t, all), Json));
                var d = NasdaqDirectionalModels.Adaptive(a, b, q, c);
                var arms = new Dictionary<string, string>
                {
                    ["H4"] = original, ["Episode"] = extended, ["A"] = a.Relative(side), ["B1"] = b.Relative(side),
                    ["B15"] = q.Relative(side), ["C"] = c.Relative(side), ["D"] = d.Relative(side), ["E"] = "Bypass"
                };
                observations.Add(new { stage, t, arms, rejection = c.Reason, regime = d.Reason,
                    passes = arms.Where(k => NasdaqDirectionalModels.Passes(k.Value, t, ev)).Select(k => k.Key) });
            }
            Stage("Preparation", prep);
            Stage("Cross", x.Cross);
            Stage("Confirmation", x.Confirm);
            Stage("Fvg", x.Fvg);
            Stage("Realignment", x.Aligned);
            if (x.Entry != null)
            {
                Assert.True(x.Aligned < x.Entry);
                Stage("Decision", x.Aligned);
            }
            paired.Add(new { candidate.CandidateId, side, level.Price, candidate.Stop, candidate.Blockers,
                candidate.Geometry, x.Invalid, observations });
        }
        return new { session.Day, index.Packet, original = Diagnose(h4), episode = Diagnose(episode),
            evidence = timeline.Select(p => new { t = p.Key, p.Value.A, p.Value.B1, p.Value.B15 }), paired };
    }
}
