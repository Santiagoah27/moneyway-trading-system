using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private const string TimingName = "nasdaq-causal-m1-m5-protection-timing-same-close-v1";
    private const string TimingSeal = "69af76b062db84a8dabf76bdaf4a65483df13f36614617adb9e2e93d98298d89";
    private const string PersistenceTrace = "208f2aa1a5067b6beb525ae09193af6ef824477fda56d005a5e0d791c9af2acf";
    private static readonly DateOnly OctoberSeventh = new(2026, 10, 7);

    private sealed record TimingDay(DateOnly Day, NasdaqV4Window Window, NasdaqV4Objective Objective,
        int Candidates, int InitialGeometries, ProtectionResult Result, string Change, string? Trigger,
        decimal? AdditionalR, double? LatencyMinutes);

    private static object CompareTiming(NasdaqV4Market market, NasdaqV4Window window, NasdaqV4Report? report,
        NasdaqIntegratedPrefix[] prefixes, JsonElement control, JsonElement source, List<TimingDay> results)
    {
        var objective = source.GetProperty("objective").Deserialize<NasdaqV4Objective>(Json);
        var v4 = control.GetProperty("runs").EnumerateArray().Single(r =>
            r.GetProperty("objective").GetString() == objective.ToString());
        var original = v4.GetProperty("slot").Deserialize<ContinuationSlot>(Json)!;
        Assert.Equal(v4.GetProperty("slot").GetRawText(), source.GetProperty("originalSlot").GetRawText());
        var inventory = source.GetProperty("inventory").EnumerateArray().ToDictionary(x => x.GetProperty("key").GetString()!);
        var initial = inventory.Values.Count(x => x.GetProperty("original").GetProperty("geometry").ValueKind != JsonValueKind.Null);
        var run = report?.Runs.Single(x => x.Objective == objective);
        var candidates = control.GetProperty("candidates").EnumerateArray().ToDictionary(x => x.GetProperty("key").GetString()!);
        Assert.Equal(candidates.Keys.Order(), inventory.Keys.Order());
        var origins = run?.Routes.Where(r => r.Decision.Entry?.Downstream.Branches.Single().Trigger.Kind ==
            M5ConfirmationKind.StructuralChange).ToDictionary(r => r.Key, r =>
                Rebind(market.Day, market.PacketSha256, candidates[r.Key], prefixes[^1].Rows.ToArray()));
        var controls = source.GetProperty("comparisons").EnumerateArray().Select(c => c.GetProperty("result"))
            .Where(r => r.GetProperty("arm").GetString() is "B" or "C")
            .Select(r => r.Deserialize<PersistenceRun>(Json)!).ToDictionary(r => (r.Arm, r.Policy));
        var arms = new List<TimingDay>();
        foreach (var policy in new[] { ScOriginPolicy.Control, ScOriginPolicy.B1, ScOriginPolicy.B2 })
        {
            var strict = controls[(PersistenceArm.C, policy)];
            var variants = strict.Trails.Length > 0
                ? NasdaqProtectionTiming.Compare(market, report!, run!, prefixes, origins!, strict)
                : Enum.GetValues<ProtectionPolicy>().Select(t =>
                    new ProtectionResult(t, policy, [], original, [])).ToArray();
            foreach (var result in variants)
            {
                var timing = result.Timing;
                var slot = result.Slot;
                if (timing != ProtectionPolicy.P1T0)
                {
                    var expected = timing == ProtectionPolicy.P1T1 ? controls[(PersistenceArm.B, policy)] : strict;
                    Assert.Equal(JsonSerializer.Serialize(expected.Slot, Json), JsonSerializer.Serialize(slot, Json));
                    Assert.Equal(expected.EntryVetoes, result.EntryVetoes);
                    foreach (var path in result.Paths)
                    {
                        var trail = expected.Trails.Single(t => t.Key == path.Key);
                        Assert.Equal(trail.Terminal, path.Terminal);
                        Assert.Equal(trail.Cuts.SingleOrDefault(x => x.Eligible)?.At,
                            path.Events.SingleOrDefault(e => e.Status == "Eligible")?.AsOfUtc);
                        Assert.Equal(JsonSerializer.Serialize(trail.Cuts[^1].Geometry, Json),
                            JsonSerializer.Serialize(path.Choice, Json));
                    }
                }
                Assert.False(result.EntryAuthorized || result.CanonicalAdmissionPermitted || result.OperationalSignal);
                var open = result.EntryEffectiveAtUtc;
                var end = control.GetProperty("exclusiveEndUtc").GetDateTimeOffset();
                Assert.True(slot.Reserved == null || slot.Reserved < end);
                Assert.True(open == null || open > slot.Reserved && open < end);
                foreach (var path in result.Paths)
                {
                    Assert.All(path.Events, x => Assert.True(x.AsOfUtc < end && !(x.AsOfUtc > slot.Reserved)));
                    Assert.All(path.Events.SkipLast(1), e => Assert.Empty(e.Vetoes));
                    if (path.Choice?.Geometry is { } g)
                    {
                        Assert.True(g.RiskPoints > 0 && g.RewardPoints > 0);
                        Assert.Equal(path.Events[^1].Stop!.Price, g.Stop);
                        Assert.Equal(path.Events[^1].AsOfUtc, path.GeometryAvailableAtUtc);
                    }
                }
                if (original.Outcome?.EntryUtc != null)
                    Assert.Equal(JsonSerializer.Serialize(original, Json), JsonSerializer.Serialize(slot, Json));
                var change = open == null ? "None" : original.Outcome?.EntryUtc == null ? "New" : "Preserved";
                var trigger = open == null ? null : slot.Keys.Select(k => inventory[k].GetProperty("order").GetString())
                    .Distinct().Single();
                var first = result.Paths.Where(t => slot.Keys.Contains(t.Key)).Min(t => (DateTimeOffset?)t.First);
                var row = new TimingDay(market.Day, window, objective, inventory.Count, initial, result,
                    change, trigger, change == "New" ? slot.Outcome!.GrossR : null, (open - first)?.TotalMinutes);
                CheckTimingWitnesses(row);
                arms.Add(row);
                results.Add(row);
            }
        }
        return new { objective, original, arms = arms.Select(r => new
            { r.Result, r.Change, r.Trigger, r.AdditionalR, r.LatencyMinutes }) };
    }

    private static void CheckTimingWitnesses(TimingDay row)
    {
        if (row.Objective != NasdaqV4Objective.B) return;
        var r = row.Result;
        var p1 = r.Timing is ProtectionPolicy.P1T0 or ProtectionPolicy.P1T1;
        var entry = r.EntryEffectiveAtUtc;
        DateTimeOffset Time(int hour, int minute) => new(2026, row.Day.Month, row.Day.Day,
            hour + 5, minute, 0, TimeSpan.Zero);
        switch (row.Day.Month, row.Day.Day)
        {
            case (7, 22):
                Assert.Equal(-1m, r.Slot.Outcome!.GrossR);
                Assert.Equal(Time(9, p1 ? 43 : 54), entry);
                break;
            case (8, 11):
                Assert.Equal("IFVG", row.Trigger);
                Assert.Equal(Time(9, 48), entry);
                break;
            case (8, 13):
                Assert.Null(entry);
                Assert.Equal(2, r.Slot.Keys.Length);
                Assert.Equal("ConflictingSetupEvidence", r.Slot.Reason);
                break;
            case (8, 25):
                Assert.Equal(p1 ? Time(9, 53) : Time(10, 12), entry);
                var early = Assert.Single(r.Paths).Events.Single(e => e.AsOfUtc == Time(9, 52)).Clock!;
                Assert.True(early.Early && !early.Joint);
                break;
            case (8, 26):
                Assert.Null(entry);
                Assert.All(r.Paths, t => Assert.Contains("ContinuationInverted", t.Events[^1].Vetoes));
                break;
            case (9, 4) when r.Policy != ScOriginPolicy.Control:
                Assert.Null(entry);
                Assert.Contains(r.Paths, t => t.Events[^1].Vetoes.Contains("ScOriginInvalidated"));
                break;
            case (10, 7):
                var path = Assert.Single(r.Paths);
                Assert.Equal(Time(8, 57), path.First);
                var joint = path.Events.Single(e => e.AsOfUtc == Time(9, 15));
                Assert.Equal(30976.6m, joint.Stop!.Price);
                Assert.Equal(Time(9, 12), joint.Clock!.PullbackStartEffectiveAtUtc);
                Assert.True(joint.Clock.Early && joint.Clock.Joint);
                Assert.Equal(Time(9, r.Timing == ProtectionPolicy.P1T1 ? 16 : 18), entry);
                break;
        }
    }

    private static IntegratedEconomics TimingEconomics(IEnumerable<TimingDay> rows, string? trigger = null) =>
        IntegratedEconomics.Measure(rows.Select(d => (d.Day, trigger == null || d.Trigger == trigger
            ? d.Result.Slot.Outcome : null)));

    private static object TimingSummary(IGrouping<(NasdaqV4Window Window, NasdaqV4Objective Objective,
        ScOriginPolicy Policy, ProtectionPolicy Timing), TimingDay> g)
    {
        Assert.Equal(75, g.Count());
        Assert.Equal(152, g.Sum(d => d.Candidates));
        var trails = g.SelectMany(d => d.Result.Paths).ToArray();
        Assert.Equal(g.Key.Objective == NasdaqV4Objective.A ? 11 : 20, trails.Length);
        object CountTrails(Func<ProtectionPath, bool> test)
        {
            var set = trails.Where(test).ToArray();
            var events = set.DistinctBy(t => t.TriggerId).ToArray();
            return new { associations = set.Length, events = events.Length,
                sessions = set.DistinctBy(t => t.Key[..8]).Count(),
                sc = events.Count(t => t.Kind == "StructuralChange"), ifvg = events.Count(t => t.Kind == "IFVG") };
        }
        object CountMinutes(Func<ProtectionEvent, bool> test)
        {
            var set = trails.SelectMany(t => t.Events.Where(x => x.AsOfUtc > t.First && test(x))
                .Select(x => (t.Direction, x.AsOfUtc, t.Key, t.TriggerId))).ToArray();
            return new { associations = set.Length, m1 = set.DistinctBy(x => (x.Direction, x.AsOfUtc)).Count(),
                setups = set.DistinctBy(x => x.TriggerId).Count(), keys = set.DistinctBy(x => x.Key).Count() };
        }
        var best = g.Where(d => d.Result.Slot.Outcome?.GrossR != null)
            .OrderByDescending(d => d.Result.Slot.Outcome!.GrossR).ThenBy(d => d.Day).First().Day;
        var later = trails.Count(t => t.GeometryAvailableAtUtc != null);
        return new
        {
            g.Key.Window, g.Key.Objective, g.Key.Policy, g.Key.Timing, candidates = g.Sum(d => d.Candidates),
            missing = CountTrails(_ => true),
            waiting = CountTrails(t => t.Events[0].Status == "FirstUnprotected"),
            protectedLater = CountTrails(t => t.Events.Any(e => e.Arrival != null)),
            cancelled = CountTrails(t => t.Events[^1].Vetoes.Length != 0),
            collisions = CountTrails(t => t.Terminal == "MaterialEventsAtSameCut"),
            conflicts = g.Count(d => d.Result.Slot.Reason == "ConflictingSetupEvidence"),
            terminals = trails.GroupBy(t => t.Terminal).ToDictionary(x => x.Key, x => x.Count()),
            realignments = CountMinutes(x => x.Aligned),
            early = CountMinutes(x => x.Clock?.Early == true),
            joint = CountMinutes(x => x.Clock?.Joint == true),
            after = CountMinutes(x => x.Clock?.Joint == false),
            eligible = CountMinutes(x => x.Status == "Eligible"),
            eligibleJoint = CountMinutes(x => x.Status == "Eligible" && x.Clock!.Joint),
            latencyMinutes = g.Average(d => d.LatencyMinutes),
            geometries = g.Sum(d => d.InitialGeometries) + later, later,
            reservations = g.Count(d => d.Result.ReservationAtUtc != null),
            preserved = g.Count(d => d.Change == "Preserved"), added = g.Count(d => d.Change == "New"),
            economics = TimingEconomics(g),
            withoutOctober7 = TimingEconomics(g.Where(d => d.Day != OctoberSeventh)),
            best, withoutBest = TimingEconomics(g.Where(d => d.Day != best)),
            monthly = g.GroupBy(d => d.Day.Month).OrderBy(m => m.Key).Select(m => new
                { month = m.Key, economics = TimingEconomics(m) }),
            sc = TimingEconomics(g, "StructuralChange"), ifvg = TimingEconomics(g, "IFVG")
        };
    }

    private static object TimingEffects(IGrouping<(NasdaqV4Window Window, NasdaqV4Objective Objective,
        ScOriginPolicy Policy), TimingDay> g)
    {
        IntegratedEconomics Cell(ProtectionPolicy rule) => TimingEconomics(g.Where(d => d.Result.Timing == rule));
        var a = Cell(ProtectionPolicy.P0T0);
        var b = Cell(ProtectionPolicy.P0T1);
        var c = Cell(ProtectionPolicy.P1T0);
        var d = Cell(ProtectionPolicy.P1T1);
        Assert.Equal(a, b);
        object Contrast(IntegratedEconomics x, IntegratedEconomics y) =>
            new { trades = x.Trades - y.Trades, frequency = x.Frequency - y.Frequency, grossR = x.GrossR - y.GrossR };
        return new
        {
            g.Key.Window, g.Key.Objective, g.Key.Policy,
            pAtT0 = Contrast(c, a), pAtT1 = Contrast(d, b), tAtP0 = Contrast(b, a), tAtP1 = Contrast(d, c),
            interaction = new { trades = d.Trades - c.Trades - (b.Trades - a.Trades),
                frequency = d.Frequency - c.Frequency - (b.Frequency - a.Frequency),
                grossR = d.GrossR - c.GrossR - (b.GrossR - a.GrossR) }
        };
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void ProtectionTimingDevelopmentComparison()
    {
        Read(Document(PersistenceName + "-protocol.md"), PersistenceSeal);
        Read(Document(TimingName + "-protocol.md"), TimingSeal);
        var history = Days(PersistenceName, PersistenceTrace);
        Read(Document(StopName + ".ndjson"), StopTrace);
        Read(Document(StopName + "-protocol.md"), StopSeal);
        Read(Document(OriginName + "-protocol.md"), OriginSeal);
        Read(Document(OriginName + ".ndjson"), ScTrace);
        var frozen = Days(V4Name, V4Result);
        var lines = new List<string>();
        var results = new List<TimingDay>();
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
                Assert.Equal(hash, frozen[day].GetProperty("hash").GetString());
                var horizon = frozen[day].GetProperty("horizon").GetDateTimeOffset();
                var windows = new List<object>();
                foreach (var window in Enum.GetValues<NasdaqV4Window>())
                {
                    var expected = frozen[day].GetProperty(window == NasdaqV4Window.Research ? "research" : "audited");
                    var source = history[day].GetProperty("windows").EnumerateArray().Single(w =>
                        w.GetProperty("window").GetString() == window.ToString());
                    var runs = source.GetProperty("runs").EnumerateArray().ToArray();
                    var prefixes = new List<NasdaqIntegratedPrefix>();
                    NasdaqV4Report? report = null;
                    if (runs.SelectMany(r => r.GetProperty("inventory").EnumerateArray()).Any(c =>
                        c.GetProperty("original").GetProperty("state").GetString() == "ActiveStructuralStopUnavailable"))
                    {
                        report = NasdaqIntegratedV4.Replay(market, window, horizon, context =>
                        {
                            var prefix = NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, context, hash);
                            prefixes.Add(prefix);
                            return prefix;
                        });
                        VerifyV4(report);
                        Assert.Equal(expected.GetRawText(), JsonSerializer.Serialize(V4Evidence(report), Json));
                    }
                    var paired = runs.Select(r => CompareTiming(market, window, report, prefixes.ToArray(),
                        expected, r, results)).ToArray();
                    windows.Add(new { window, end = source.GetProperty("exclusiveEndUtc"), paired });
                }
                lines.Add(JsonSerializer.Serialize(new { day, hash, horizon, windows, canonicalAdmissionPermitted = false,
                    operationalSignal = false, brokerExecution = false, humanValidationRequired = true }, Json));
            }
        }
        Assert.Equal(75, lines.Count);
        var summaries = results.GroupBy(r => (r.Window, r.Objective, r.Result.Policy, r.Result.Timing))
            .Select(TimingSummary).ToArray();
        var effects = results.GroupBy(r => (r.Window, r.Objective, r.Result.Policy)).Select(TimingEffects).ToArray();
        Assert.Equal(48, summaries.Length);
        var digest = Publish(".ndjson", string.Join('\n', lines) + "\n");
        Publish("-metrics.json", JsonSerializer.Serialize(new { NasdaqProtectionTiming.Id, TimingSeal,
            PersistenceTrace, PersistenceSeal, V4Result, digest, summaries, effects },
            new JsonSerializerOptions(Json) { WriteIndented = true, NewLine = "\n" }) + "\n");

        string Publish(string suffix, string content)
        {
            var path = Document(TimingName + suffix);
            var bytes = Encoding.UTF8.GetBytes(content);
            var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            output.WriteLine(suffix + " " + hash);
            if (Environment.GetEnvironmentVariable("MONEYWAY_TIMING_EXPORT") == "1")
            {
                using var file = new FileStream(path, FileMode.CreateNew);
                file.Write(bytes);
            }
            else Assert.Equal(Read(path, hash), content);
            return hash;
        }
    }
}
