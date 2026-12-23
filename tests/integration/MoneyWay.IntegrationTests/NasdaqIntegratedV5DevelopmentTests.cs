using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private const string V5Name = "nasdaq-integrated-v5-causal-lifecycle-v1";
    private const string V5Manifest = "5e3ea5d19f6ec34903106f38cc0d020c4b0588104d27346ee978be869fb00c56";
    private const string TargetMetrics = "560fa1408314ad26146508a699853b80080146a265d83664ca6a7c0b0e37832b";

    private static IEnumerable<(NasdaqV4Market Market, DateTimeOffset Horizon)> V5Sessions()
    {
        foreach (var (scope, data) in Population())
        {
            var frames = data.Frames.ToDictionary(f => f.Timeframe,
                f => NasdaqRetrospectiveDevelopmentCommand.Project(f, 3, scope));
            var hash = scope.PacketSha256 ?? "6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b";
            foreach (var day in scope.Sessions)
            {
                var prep = NasdaqRetrospectiveScope.Preparation(day);
                var end = prep.AddMinutes(210);
                var limit = new[] { prep.AddHours(16), scope.RawEnd.AddHours(-3) }.Min();
                CandleSeries Slice(string name, DateTimeOffset from, DateTimeOffset until)
                {
                    var s = frames[name];
                    return new(s.ProviderId, s.Symbol, s.Timeframe,
                        s.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc <= until));
                }
                var market = new NasdaqV4Market(scope.DatasetId, day, hash,
                    Slice("H4", scope.RawStart.AddHours(-3), end), Slice("H1", prep.AddHours(-15), prep),
                    Slice("M5", prep.AddHours(-6), end), Slice("M1", prep.AddHours(-6), limit));
                var horizon = end;
                foreach (var c in market.M1.Candles.Where(c => c.OpenTimeUtc >= end))
                {
                    if (c.OpenTimeUtc != horizon || c.CloseTimeUtc != horizon.AddMinutes(1)) break;
                    horizon = c.CloseTimeUtc;
                }
                yield return (market, horizon);
            }
        }
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void V5PrefixAndIsolation()
    {
        const NasdaqV4Window window = NasdaqV4Window.AuditedWindow;
        var matrix = NasdaqIntegratedV5.Matrix(window);
        var samples = V5Sessions().Where(s => s.Market.Day is { Month: 8, Day: 25 } or { Month: 10, Day: 7 }).ToArray();
        Assert.Equal(2, samples.Length);
        var previous = new Dictionary<DateOnly, string>();
        foreach (var (market, horizon) in samples.Concat(samples.Reverse()))
        {
            var day = market.Day;
            var repeat = previous.ContainsKey(day);
            NasdaqV5Report Run(NasdaqV4Market source, DateTimeOffset at, IEnumerable<NasdaqV5Configuration> configs) =>
                NasdaqIntegratedV5.Replay(source, window, at, c =>
                    NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, c, market.PacketSha256), configs);
            var full = Run(market, horizon, repeat ? matrix.Reverse() : matrix);
            var serialized = JsonSerializer.Serialize(full.Runs, Json);
            if (repeat)
            {
                Assert.Equal(previous[day], serialized);
                continue;
            }
            previous.Add(day, serialized);
            var end = full.Acquisition.ExclusiveEndUtc;
            CandleSeries Through(CandleSeries s, DateTimeOffset time) => new(s.ProviderId, s.Symbol, s.Timeframe,
                s.Candles.Where(c => c.CloseTimeUtc <= time));
            var bounded = market with { M1 = Through(market.M1, end), M5 = Through(market.M5, end),
                H4 = Through(market.H4, end) };
            var restricted = Run(bounded, end, matrix.Take(2));
            var suffix = Run(market, end, matrix.Take(2).Reverse());
            Assert.Equal(JsonSerializer.Serialize(restricted.Runs, Json), JsonSerializer.Serialize(suffix.Runs, Json));
            foreach (var early in restricted.Runs)
            {
                var late = full.Runs.Single(x => x.Configuration == early.Configuration);
                Assert.Equal(JsonSerializer.Serialize(early.Timeline.Where(x => x.AvailableAtUtc < end), Json),
                    JsonSerializer.Serialize(late.Timeline.Where(x => x.AvailableAtUtc < end), Json));
                Assert.Equal(early.Slot.Outcome!.EntryUtc, late.Slot.Outcome!.EntryUtc);
                Assert.Equal(early.Slot.Outcome.StopPivotId, late.Slot.Outcome.StopPivotId);
                Assert.Equal(early.Slot.Outcome.TargetReferenceIds, late.Slot.Outcome.TargetReferenceIds);
            }
            Assert.Throws<ArgumentException>(() => Run(bounded with { M1 = Through(market.M1, end.AddMinutes(-2)) },
                end, matrix));
            Assert.Throws<ArgumentException>(() => Run(bounded, end.AddMinutes(-1), matrix));
            Assert.Throws<ArgumentException>(() => NasdaqIntegratedV5.Replay(market, window, end, c =>
                NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, c, market.PacketSha256) with { Day = day.AddDays(1) }));
        }
    }

    private static void MatchV5(JsonElement expected, object actual, string location)
    {
        var observed = JsonSerializer.SerializeToElement(actual, Json);
        if (JsonElement.DeepEquals(expected, observed)) return;
        var a = JsonSerializer.Serialize(expected, Json);
        var b = observed.GetRawText();
        var first = a.Zip(b).TakeWhile(p => p.First == p.Second).Count();
        var start = Math.Max(0, first - 90);
        throw new InvalidOperationException($"{location} at {first}: {new string(a.Skip(start).Take(220).ToArray())} vs " +
            new string(b.Skip(start).Take(220).ToArray()));
    }

    private static void V5Historical(NasdaqV4Report report, NasdaqV5Run run)
    {
        var config = run.Configuration;
        var slot = run.Slot;
        var trade = slot.Outcome;
        var day = report.Day;
        var paths = run.Timing.Paths;
        Assert.False(run.EntryAuthorized || run.BrokerExecution || run.OperationalSignal || run.CanonicalAdmissionPermitted);
        Assert.Null(run.NetR);
        Assert.Equal(run.Timeline.OrderBy(t => t.AvailableAtUtc), run.Timeline);
        Assert.All(run.Timeline, t => Assert.True(t.AvailableAtUtc <= report.AsOfUtc));
        Assert.True(run.Timeline.Count(t => t.To == "Opened") <= 1);
        Assert.All(paths, p =>
        {
            Assert.All(p.Events.SkipLast(1), e => Assert.Empty(e.Vetoes));
            if (p.Events.Any(e => e.Vetoes.Length > 0))
            {
                Assert.Null(p.GeometryAvailableAtUtc);
                Assert.DoesNotContain(p.Key, slot.Keys);
            }
        });
        foreach (var signal in run.Signals)
        {
            var s = signal.Source;
            Assert.True(s.Crossing < s.TriggerAt && s.TriggerAt <= s.Pullback && s.Observed < s.Signal);
            Assert.True(s.Protection <= s.Signal && s.Signal < report.ExclusiveEndUtc);
            Assert.True(s.SelectedAt <= s.Signal);
            Assert.Equal(new[] { QualityPolicy.A, QualityPolicy.B }, signal.Choices.Select(c => c.Policy));
            Assert.All(signal.Choices.Where(c => c.Selection.Geometry != null), c =>
            {
                Assert.Equal(s.Stop, c.Selection.Geometry!.Stop);
                Assert.All(c.Selection.Ids, id =>
                {
                    var level = signal.Levels.Single(l => l.Id == id);
                    Assert.True(level.Known <= s.Signal && level.Status == "Untouched" && level.FirstContact == null);
                });
            });
        }
        if (trade?.EntryUtc != null)
        {
            Assert.Equal(slot.Reserved!.Value.AddMinutes(1), trade.EntryUtc);
            Assert.True(trade.EntryUtc < report.ExclusiveEndUtc);
            var item = run.Signals.Single(x => x.Source.Key == slot.Keys.Single());
            Assert.Equal(item.Source.StopId, trade.StopPivotId);
            Assert.Equal(item.Source.Stop, trade.Stop);
            Assert.Equal(item.Choices.Single(x => x.Policy == config.Target).Selection.Price, trade.Target);
            Assert.True(trade.EntryEvidenceCloseUtc <= report.AsOfUtc);
            if (trade.ExitEvidenceCloseUtc != null) Assert.True(trade.ExitEvidenceCloseUtc <= report.AsOfUtc);
        }
        if (config.Objective != NasdaqV4Objective.B || config.Timing != ProtectionPolicy.P1T1 ||
            config.Sc == ScOriginPolicy.Control) return;
        switch (day.Month, day.Day)
        {
            case (7, 22) or (9, 18): Assert.Equal(-1m, trade!.GrossR); break;
            case (8, 13):
                Assert.Equal("ConflictingSetupEvidence", slot.Reason);
                Assert.Null(trade);
                var conflicts = run.Timeline.Where(t => t.To == "NoOpening").ToArray();
                Assert.Equal(2, conflicts.Length);
                Assert.All(conflicts, t => Assert.Equal(slot.Reserved, t.AvailableAtUtc));
                break;
            case (8, 25):
                Assert.True(run.Exit.Persistent);
                Assert.True(paths.Single().Events.Single(e => e.Status == "Eligible").Clock!.Early);
                Assert.Equal(29187.3m, trade!.EntryPrice);
                if (config.Target == QualityPolicy.B)
                {
                    Assert.Equal(NasdaqResearchTradeStatus.Incomplete, trade.Status);
                    Assert.Null(trade.GrossR);
                }
                break;
            case (8, 26) or (9, 4):
                Assert.Null(slot.Reserved);
                if (day.Month == 8)
                {
                    var supports = run.Timeline.Where(t => t.Reason == "SupportObserved").ToArray();
                    Assert.NotEmpty(supports);
                    Assert.All(supports, t => Assert.Contains(run.Timeline, later => later.Key == t.Key &&
                        later.AvailableAtUtc > t.AvailableAtUtc && later.Vetoes.Contains("ContinuationInverted")));
                }
                Assert.Contains(paths, p => p.Events[^1].Vetoes.Contains(day.Month == 8 ?
                    "ContinuationInverted" : "ScOriginInvalidated"));
                break;
            case (8, 31): Assert.Equal(29386.1m, trade!.Target); break;
            case (10, 2): Assert.Equal(config.Target == QualityPolicy.A ? 30966.1m : 30832.2m, trade!.Target); break;
            case (10, 7):
                var clock = paths.Single().Events.Single(e => e.Status == "Eligible").Clock!;
                Assert.True(clock.Joint);
                Assert.Equal(clock.ProtectionAvailableAtUtc, clock.RealignmentAvailableAtUtc);
                Assert.Equal(30976.6m, trade!.Stop);
                break;
        }
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void IntegratedV5Development()
    {
        Read(Document(V5Name + "-manifest.md"), V5Manifest);
        Read(Document(ManagementName + "-protocol.md"), ManagementSeal);
        Read(Document(ManagementName + ".ndjson"), "0038794b084397ae9894bd02cc4b0f949bccc170d314adbe5993970de029a495");
        Read(Document(QualityName + "-protocol.md"), QualitySeal);
        Read(Document(V4Name + "-protocol.md"), V4Protocol);
        var original = Days(V4Name, V4Result);
        var prices = Days(QualityName, QualityTrace);
        var clocks = Days(TimingName, TimingTrace);
        var lines = new List<string>();
        var results = new List<QualityDay>();
        var stages = new List<V5Count>();
        var sessions = new HashSet<DateOnly>();
        foreach (var (market, horizon) in V5Sessions())
        {
            var day = market.Day;
            Assert.True(sessions.Add(day));
            Assert.Equal(original[day].GetProperty("horizon").GetDateTimeOffset(), horizon);
            Assert.Equal(original[day].GetProperty("hash").GetString(), market.PacketSha256);
            var windows = new List<object>();
            foreach (var window in new[] { NasdaqV4Window.AuditedWindow, NasdaqV4Window.Research })
            {
                var frames = new List<NasdaqIntegratedPrefix>();
                var result = NasdaqIntegratedV5.Replay(market, window, horizon, context =>
                {
                    var frame = NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, context, market.PacketSha256);
                    frames.Add(frame);
                    return frame;
                });
                var report = result.Acquisition;
                VerifyV4(report);
                var location = $"{day:yyyy-MM-dd}/{window}";
                var property = window == NasdaqV4Window.Research ? "research" : "audited";
                MatchV5(original[day].GetProperty(property), V4Evidence(report), location + "/V4");
                Assert.Equal(12, result.Runs.Length);
                Assert.Equal(4, report.Levels.Length);
                JsonElement Source(JsonElement root, string key, NasdaqV4Objective o) =>
                    root.GetProperty("windows").EnumerateArray().Single(w => w.GetProperty("window").GetString() == window.ToString())
                        .GetProperty(key).EnumerateArray().Single(r => r.GetProperty("objective").GetString() == o.ToString());
                var series = new List<object>();
                var tables = new Dictionary<string, object>();
                string Index(object value)
                {
                    var id = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value, Json)));
                    tables.TryAdd(id, value);
                    return id;
                }
                foreach (var route in report.Runs)
                {
                    var objective = route.Objective;
                    var prior = Source(prices[day], "comparison", objective);
                    var known = Source(clocks[day], "paired", objective);
                    void Record(QualityArm arm, string timing, ScOriginPolicy sc, NasdaqV5Run? current)
                    {
                        var label = current?.Configuration.Id ?? $"{report.ConfigurationId}/Session-{objective}";
                        var expected = prior.GetProperty("contexts").EnumerateArray().Single(x =>
                            x.GetProperty("timing").GetString() == timing && x.GetProperty("sc").GetString() == sc.ToString());
                        var target = expected.GetProperty("arms").EnumerateArray().Single(x =>
                            x.GetProperty("policy").GetString() == arm.Policy.ToString());
                        MatchV5(target, arm, location + "/" + label);
                        if (current != null)
                        {
                            V5Historical(report, current);
                            var clock = known.GetProperty("arms").EnumerateArray().Select(a => a.GetProperty("result"))
                                .Single(p => p.GetProperty("timing").GetString() == timing &&
                                    p.GetProperty("policy").GetString() == sc.ToString());
                            MatchV5(clock, current.Timing, location + "/" + label + "/timing");
                            Assert.Equal(expected.GetProperty("bindings").GetArrayLength(), current.Signals.Length);
                            foreach (var signal in current.Signals)
                            {
                                var s = signal.Source;
                                var id = FormattableString.Invariant($"{s.Key}/{s.Signal:O}");
                                var frozen = prior.GetProperty("inventory").GetProperty(id).Deserialize<QualityInventory>(Json)!;
                                MatchV5(JsonSerializer.SerializeToElement(frozen with
                                {
                                    Choices = frozen.Choices.Where(c => c.Policy is QualityPolicy.A or QualityPolicy.B).ToArray()
                                }, Json), signal, location + "/" + id);
                            }
                        }
                        results.Add(new(day, window, objective, timing, sc, report.Candidates.Length, arm));
                        V5Funnel(stages, report, route, current, label, arm);
                        series.Add(new { label, arm, timing = current == null ? null : Index(current.Timing.Paths),
                            signals = current == null ? null : Index(current.Signals.Select(s => new { s.Source, s.Choices }).ToArray()),
                            timeline = current == null ? null : Index(current.Timeline) });
                    }
                    var baseline = NasdaqTargetLifecycle.Compare(market, report, route, frames.ToArray(),
                        new Dictionary<string, ScOriginBinding>(), null);
                    Record(baseline.Arms.Single(a => a.Policy == QualityPolicy.A), "V4", ScOriginPolicy.Control, null);
                    foreach (var item in result.Runs.Where(r => r.Configuration.Objective == objective))
                        Record(item.Exit, item.Configuration.Timing.ToString(), item.Configuration.Sc, item);
                }
                var preWindow = report.Trace.Steps.SelectMany(s => s.References.SelectMany(r =>
                    r.Events.Where(e => e.Relation == NasdaqLiquidityPriceRelation.PreWindowExceedance)
                        .Select(e => new { r.Category, e.Evidence.EvidenceId, e.Evidence.AvailableAtUtc, observed = s.AsOfUtc })));
                windows.Add(new { window, property, report.ExclusiveEndUtc, preWindow, series, tables });
            }
            lines.Add(JsonSerializer.Serialize(new { day, market.Dataset, market.PacketSha256, horizon, windows,
                brokerExecution = false, canonicalAdmissionPermitted = false, operationalSignal = false }, Json));
            if (lines.Count % 15 == 0) output.WriteLine($"Verified {lines.Count} dates");
        }
        Assert.Equal(75, sessions.Count);
        var ledger = string.Join('\n', lines) + "\n";
        var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(ledger)));
        var metrics = JsonSerializer.Serialize(V5Metrics(results, stages, digest),
            new JsonSerializerOptions(Json) { WriteIndented = true, NewLine = "\n" }) + "\n";
        foreach (var (suffix, content) in new[] { (".ndjson", ledger), ("-metrics.json", metrics) })
        {
            var bytes = Encoding.UTF8.GetBytes(content);
            var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            output.WriteLine(suffix + " " + hash);
            var path = Document(V5Name + suffix);
            if (Environment.GetEnvironmentVariable("MONEYWAY_V5_EXPORT") == "1")
            {
                using var file = new FileStream(path, FileMode.CreateNew);
                file.Write(bytes);
            }
            else Assert.Equal(Read(path, hash), content);
        }
    }
}
