using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Worker;
using static MoneyWay.Worker.NasdaqRetrospectiveDevelopmentCommand;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private const string OriginName = "nasdaq-causal-sc-origin-structural-invalidation-v1";
    private const string OriginSeal = "f38096f8e03afb79fd7c83936c20540f22896ca19fccfb9319f4b1cc55026f9d";
    private const string V4Result = "4382b622288a20f8ba59ab307a25898796ed929aaa56953d055b3e6619546eac";

    private static ScOriginBinding Rebind(DateOnly day, string packet, JsonElement candidate,
        NasdaqObservedCandle[] rows)
    {
        var original = candidate.GetProperty("original").GetString();
        var last = candidate.GetProperty("confirmation").GetDateTimeOffset();
        var category = candidate.GetProperty("category").GetString()!;
        var first = rows.Single(r => r.EvidenceId == original);
        var cuts = new List<NasdaqFollowUpCut>();
        for (var at = first.AvailableAtUtc; at <= last; at = at.AddMinutes(5))
            cuts.Add(NasdaqCrossingConfirmationFollowUp.Evaluate(day, at, cuts.Count + 1, category,
                first.Candle.ProviderId, first.Candle.Symbol, rows.Where(r => r.AvailableAtUtc <= at), packet));
        var sc = NasdaqScOrigin.Bind(day, candidate.GetProperty("key").GetString()!, packet, cuts);
        Assert.Equal(candidate.GetProperty("sc")[0].GetString(), sc.TriggerId);
        Assert.Equal(candidate.GetProperty("active").GetString(), sc.Anchor.EvidenceId);
        Assert.Equal(candidate.GetProperty("revisions").Deserialize<string[]>(), sc.Anchors.Skip(1).Select(a => a.EvidenceId));
        Assert.Equal(candidate.GetProperty("cross").GetDateTimeOffset(), cuts[0].Binding.Contrast!.FirstDemonstratedCrossing!.Evidence.AvailableAtUtc);
        Assert.Equal(last, sc.ObservedAtUtc);
        Assert.True(sc.ObservedAtUtc > candidate.GetProperty("cross").GetDateTimeOffset());
        return sc;
    }

    private sealed record ComparisonDay(DateOnly Day, string Window, string Objective, ScOriginPolicy Policy,
        ContinuationSlot Slot, bool Conditioned, int Candidates, int Applicable, int Pending, int Lost, int Collisions,
        int Pullbacks, int Aligned);

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void ScOriginDevelopmentComparison()
    {
        Read(Document(OriginName + "-protocol.md"), OriginSeal);
        var frozen = Days(V4Name, V4Result);
        var lines = new List<string>();
        var records = new List<ComparisonDay>();
        var policies = Enum.GetValues<ScOriginPolicy>();
        foreach (var (scope, data) in Population())
        {
            var frames = data.Frames.ToDictionary(f => f.Timeframe, f => Project(f, 3, scope));
            var packet = scope.PacketSha256 ?? "6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b";
            foreach (var day in scope.Sessions)
            {
                var prep = NasdaqRetrospectiveScope.Preparation(day);
                var rows = new[] { "H1", "M5", "M1" }.SelectMany(name => frames[name].Candles
                    .Where(c => c.OpenTimeUtc >= prep.AddHours(name == "H1" ? -15 : -6) &&
                        c.CloseTimeUtc <= (name == "H1" ? prep : prep.AddMinutes(210)))
                    .Select(c => new NasdaqObservedCandle(c, c.CloseTimeUtc,
                        FormattableString.Invariant($"{name}/{c.OpenTimeUtc.AddHours(3).ToUnixTimeSeconds()}")))).ToArray();
                var control = frozen[day];
                Assert.Equal(packet, control.GetProperty("hash").GetString());
                var windows = new List<object>();
                foreach (var window in new[] { "audited", "research" })
                {
                    var evidence = control.GetProperty(window);
                    var candidates = evidence.GetProperty("candidates").EnumerateArray().ToArray();
                    var applicable = candidates.Where(c => c.GetProperty("order").GetString() == "StructuralChange")
                        .Select(c => Rebind(day, packet, c, rows)).ToDictionary(c => c.CandidateId);
                    var runs = new List<object>();
                    foreach (var run in evidence.GetProperty("runs").EnumerateArray())
                    {
                        var objective = run.GetProperty("objective").GetString()!;
                        var slot = run.GetProperty("slot").Deserialize<ContinuationSlot>(Json)!;
                        var routes = run.GetProperty("routes").EnumerateArray().ToDictionary(r => r.GetProperty("key").GetString()!);
                        var cuts = new Dictionary<string, ScOriginCut[]>();
                        var inventory = candidates.Select(c =>
                        {
                            var key = c.GetProperty("key").GetString()!;
                            var route = routes[key];
                            var path = route.GetProperty("path");
                            DateTimeOffset? Time(string property) => path.GetProperty(property).Deserialize<DateTimeOffset?>();
                            var pull = Time("pull");
                            var aligned = Time("observed");
                            var entry = slot.Keys.Contains(key) ? slot.Outcome?.EntryUtc : null;
                            if (applicable.TryGetValue(key, out var sc))
                            {
                                var until = entry ?? Time("at") ?? sc.ObservedAtUtc;
                                Assert.True(until < evidence.GetProperty("exclusiveEndUtc").GetDateTimeOffset());
                                var evaluations = policies.Select(policy =>
                                {
                                    ScOriginCut Evaluate(IEnumerable<NasdaqObservedCandle> source) =>
                                        NasdaqScOrigin.Evaluate(sc, policy, source, until, pull, aligned, entry);
                                    var result = Evaluate(rows);
                                    Assert.Equal(JsonSerializer.Serialize(result, Json),
                                        JsonSerializer.Serialize(Evaluate(rows.Where(r => r.AvailableAtUtc <= until)), Json));
                                    Assert.NotEqual("Unavailable", result.State);
                                    Assert.All(result.Events, e => Assert.True(e.Reference.Known < e.ObservedAtUtc &&
                                        e.ObservedAtUtc <= until && e.ObservedAtUtc > sc.ObservedAtUtc));
                                    return result;
                                }).ToArray();
                                cuts.Add(key, evaluations);
                            }
                            return new { key, category = c.GetProperty("category"), direction = c.GetProperty("direction"),
                                cross = c.GetProperty("cross"), order = c.GetProperty("order"), scEvents = c.GetProperty("sc"),
                                route, pull, aligned, entry };
                        }).ToArray();
                        var comparisons = policies.Select(policy =>
                        {
                            var decisions = cuts.ToDictionary(p => p.Key, p => p.Value.Single(d => d.Policy == policy));
                            var paired = NasdaqScOrigin.PairedSlot(slot, decisions);
                            bool Survives(string key, DateTimeOffset? time) => time != null &&
                                (!decisions.TryGetValue(key, out var d) || d.Lost == null || d.Lost > time);
                            var result = new ComparisonDay(day, window, objective, policy, paired,
                                paired.Outcome?.EntryUtc != null && paired.Keys.Any(k => decisions.GetValueOrDefault(k)?.Conditional == true),
                                candidates.Length, decisions.Count, decisions.Values.Count(d => d.Conditional),
                                decisions.Values.Count(d => d.Lost != null), decisions.Values.Count(d => d.Collision),
                                inventory.Count(i => Survives(i.key, i.pull)), inventory.Count(i => Survives(i.key, i.aligned)));
                            records.Add(result);
                            return result;
                        }).ToArray();
                        runs.Add(new { objective, inventory, cuts, comparisons });
                    }
                    windows.Add(new { window, applicable, runs });
                }
                lines.Add(JsonSerializer.Serialize(new { day, packet, windows, canonicalAdmissionPermitted = false,
                    operationalSignal = false, brokerExecution = false, humanValidationRequired = true }, Json));
            }
        }
        Assert.Equal(75, lines.Count);
        var summaries = records.GroupBy(r => (r.Window, r.Objective, r.Policy)).Select(g =>
        {
            Assert.Equal(75, g.Count());
            Assert.Equal(152, g.Sum(x => x.Candidates));
            Assert.Equal(g.Key.Window == "audited" ? 21 : 24, g.Sum(x => x.Applicable));
            var economics = IntegratedEconomics.Measure(g.Select(x => (x.Day, x.Slot.Outcome)));
            if (g.Key.Policy == ScOriginPolicy.Control)
                Assert.Equal(g.Key.Objective == "A" ? 1.979031m : 0.979031m, decimal.Round(economics.GrossR!.Value, 6));
            return new { g.Key.Window, g.Key.Objective, g.Key.Policy, applied = g.Sum(x => x.Applicable),
                pending = g.Sum(x => x.Pending), invalidated = g.Sum(x => x.Lost), collisions = g.Sum(x => x.Collisions),
                pullbacks = g.Sum(x => x.Pullbacks), aligned = g.Sum(x => x.Aligned),
                conditioned = g.Count(x => x.Conditioned), economics };
        }).ToArray();
        Assert.Equal(36, summaries.Length);
        var digest = Publish(".ndjson", string.Join('\n', lines) + "\n");
        Publish("-metrics.json", JsonSerializer.Serialize(new { OriginSeal, V4Result, digest, summaries },
            new JsonSerializerOptions(Json) { WriteIndented = true, NewLine = "\n" }) + "\n");

        string Publish(string suffix, string content)
        {
            var path = Document(OriginName + suffix);
            var bytes = Encoding.UTF8.GetBytes(content);
            var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            output.WriteLine(suffix + " " + hash);
            if (Environment.GetEnvironmentVariable("MONEYWAY_SC_ORIGIN_EXPORT") == "1")
            {
                using var file = new FileStream(path, FileMode.CreateNew);
                file.Write(bytes);
            }
            else Assert.Equal(Read(path, hash), content);
            return hash;
        }
    }
}
