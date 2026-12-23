using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;
using static MoneyWay.Application.Research.Nasdaq.NasdaqContextualStopComparison;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private const string StopName = "nasdaq-m5-contextual-structural-stop-loss-resolution-v1";
    private const string StopSeal = "5ae69535a8894677c13fbd184547add15f870b1adfd72384ef88cbd8bd1430b8";
    private const string ScTrace = "2c73a9da9dcc0579ddd43074b2a5c3578b35b1ffd3aa3583e6f95772dbdc7943";

    private sealed record ProtectionCase(string Key, string Event, string Kind, ContextualStopChoice Choice,
        bool Blocked, bool Recovered, bool Survives, bool Geometry, bool Changed, bool Conflict,
        decimal? Risk, decimal? Reward, decimal? Ratio, string Classification);
    private sealed record ProtectionDay(DateOnly Day, NasdaqV4Window Window, NasdaqV4Objective Objective,
        StopArm Arm, ScOriginPolicy Policy, int Candidates, ContinuationSlot Slot, string Transition,
        decimal? Risk, decimal? Reward, decimal? Ratio, ProtectionCase[] Cases);

    private static object CompareStops(NasdaqV4Market market, NasdaqV4Report report, NasdaqV4Run run,
        NasdaqIntegratedPrefix[] prefixes, JsonElement control, List<ProtectionDay> results)
    {
        var rows = prefixes[^1].Rows.ToArray();
        var originals = control.GetProperty("candidates").EnumerateArray().ToDictionary(c => c.GetProperty("key").GetString()!);
        var origins = new Dictionary<string, ScOriginBinding>();
        var resolved = new Dictionary<string, StopResolution>();
        var waits = new Dictionary<string, ContextualStopWait>();
        var events = new Dictionary<string, string>();
        var inventory = run.Routes.Select(r =>
        {
            var c = report.Candidates.Single(x => x.Key == r.Key);
            var entry = r.Decision.Entry;
            var branch = entry?.Downstream.Branches.Single();
            if (entry != null)
            {
                var stop = Inspect(c, entry);
                resolved.Add(r.Key, stop);
                events.Add(r.Key, branch!.MarketEvent.MarketEventId);
                if (c.Order == "StructuralChange")
                    origins.Add(r.Key, Rebind(report.Day, report.PacketSha256, originals[r.Key], rows));
                else
                {
                    Assert.Equal("IFVG", c.Order);
                    Assert.Equal(branch.Trigger.OriginZone!.Formation.Id, entry.Decision!.Origin!.Formation.Id);
                }
                Assert.All(stop.Choices, x => Assert.True(x.Pivot == null ||
                    x.Pivot.ConfirmedAtUtc <= entry.AsOfUtc && x.Pivot.ExtremeCloseUtc < x.Pivot.ConfirmedAtUtc));
                if (entry.ActiveStop == null)
                {
                    var wait = Diagnose(entry, prefixes, report.ExclusiveEndUtc, origins.GetValueOrDefault(r.Key));
                    Assert.True(wait.First == null || wait.First.At > entry.AsOfUtc && wait.First.At < report.ExclusiveEndUtc);
                    Assert.False(wait.EntryAuthorized);
                    CheckDelayedEvidence(market, r, wait, report.Window);
                    waits.Add(r.Key, wait);
                }
            }
            return new
            {
                r.Key, c.Reference.Category, c.Reference.Direction, c.Reference.Price, c.Order,
                crossingId = c.Reference.Crossing!.EvidenceId, active = c.Reference.Replacement?.Anchor.EvidenceId,
                memory = c.Memory.State, triggerId = branch?.MarketEvent.MarketEventId,
                trigger = branch?.Trigger.ConfirmedAtUtc, reference = branch?.MarketEvent.ReferenceKey,
                origin = branch?.Trigger.OriginZone?.Formation.Id, anchor = entry?.Downstream.Source.Replacement!.Anchor,
                r.FirstBlocker, objective = r.Objective.Selected?.Price,
                bogota = entry?.AsOfUtc.ToOffset(TimeSpan.FromHours(-5)), signalClose = entry?.Signal?.Candle.Close,
                original = Progress(r.Decision.Cuts, entry, r.Decision.State)
            };
        }).ToArray();
        var variants = new List<object>();
        foreach (var arm in Enum.GetValues<StopArm>())
        {
            var slot = Reserve(report, run, market, resolved, arm);
            if (market.Day == new DateOnly(2026, 9, 4) && arm is StopArm.B2x2 or StopArm.B3x3)
            {
                const string sell = "20260904/AH/M1/1788539760";
                Assert.Equal(sell, Assert.Single(slot.Keys));
                Assert.Equal(29653.1m, resolved[sell].Choices.Single(x => x.Arm == arm).Pivot!.Price);
                Assert.Equal("TargetTouchedBeforeModeledEntry", slot.Reason);
                Assert.Null(slot.Outcome?.EntryUtc);
            }
            if (arm is StopArm.A or StopArm.B1x1)
                Assert.Equal(JsonSerializer.Serialize(run.Slot, Json), JsonSerializer.Serialize(slot, Json));
            foreach (var policy in new[] { ScOriginPolicy.Control, ScOriginPolicy.B1, ScOriginPolicy.B2 })
            {
                var cuts = origins.ToDictionary(x => x.Key, x =>
                {
                    var at = resolved[x.Key].AsOfUtc;
                    var open = slot.Keys.Contains(x.Key) ? slot.Outcome?.EntryUtc : null;
                    var result = NasdaqScOrigin.Evaluate(x.Value, policy, rows, open ?? at, alignment: at, entry: open);
                    Assert.NotEqual("Unavailable", result.State);
                    return result;
                });
                var paired = NasdaqScOrigin.PairedSlot(slot, cuts);
                Assert.Equal(slot.Reserved, paired.Reserved);
                Assert.Equal(slot.Keys, paired.Keys);
                Assert.True(paired.Outcome?.EntryUtc == null || paired.Outcome.EntryUtc < report.ExclusiveEndUtc);
                var original = run.Slot.Outcome?.EntryUtc;
                var actual = paired.Outcome?.EntryUtc;
                var transition = actual == null ? original == null ? "None" : "Removed" :
                    original == null ? "New" : original == actual && run.Slot.Keys.SequenceEqual(paired.Keys)
                        ? "Preserved" : "Replaced";
                var cases = run.Routes.Where(r => r.Decision.Entry != null).Select(r =>
                {
                    var entry = r.Decision.Entry!;
                    var choice = resolved[r.Key].Choices.Single(x => x.Arm == arm);
                    var survives = !(cuts.GetValueOrDefault(r.Key)?.Lost <= entry.AsOfUtc);
                    var blocked = entry.ActiveStop == null;
                    var recovered = blocked && choice.Pivot != null;
                    var changed = choice.Pivot != entry.ActiveStop;
                    decimal? risk = choice.Pivot == null ? null : Math.Abs(entry.Signal!.Candle.Close - choice.Pivot.Price);
                    decimal? reward = entry.ProposedTarget!.TargetPrice is { } price ?
                        Math.Abs(entry.Signal!.Candle.Close - price) : null;
                    var geometry = risk > 0 && reward > 0;
                    var kind = report.Candidates.Single(c => c.Key == r.Key).Order;
                    var classification = !survives || paired.Keys.Contains(r.Key) && paired != slot ? "ScConditioned" :
                        paired.Keys.Contains(r.Key) && transition is "New" or "Replaced" ? "NewExperimentalEntry" :
                        paired.Keys.Contains(r.Key) && paired.Reason == "ConflictingSetupEvidence" || choice.Ambiguous ?
                            "MaterialConflict" : recovered ? "Recovered" :
                        choice.Pivot == null && waits.GetValueOrDefault(r.Key)?.First != null ? "LaterOnly" :
                        choice.Pivot == null ? "InsufficientEvidence" : changed ? "ChangedReference" : "Unchanged";
                    return new ProtectionCase(r.Key, events[r.Key], kind, choice, blocked, recovered, survives, geometry,
                        changed, resolved[r.Key].ProfileConflict, risk, reward, geometry ? reward / risk : null, classification);
                }).ToArray();
                decimal? risk = actual == null ? null : Math.Abs(paired.Outcome!.EntryPrice!.Value - paired.Outcome.Stop!.Value);
                decimal? reward = actual == null ? null : Math.Abs(paired.Outcome!.Target!.Value - paired.Outcome.EntryPrice!.Value);
                var row = new ProtectionDay(report.Day, report.Window, run.Objective, arm, policy,
                    run.Routes.Length, paired, transition, risk, reward, reward / risk, cases);
                results.Add(row);
                variants.Add(new { row, vetoes = cuts.Where(x => x.Value.Veto).Select(x =>
                    new { key = x.Key, x.Value.Lost, x.Value.AsOfUtc, x.Value.Collision }) });
            }
        }
        return new { run.Objective, originalSlot = run.Slot, inventory, origins, resolved, waits, variants };
    }

    // Regression witnesses only. Neither the later prices nor these dates feed selection.
    private static void CheckDelayedEvidence(NasdaqV4Market market, NasdaqV4Route route,
        ContextualStopWait wait, NasdaqV4Window window)
    {
        var entry = route.Decision.Entry!;
        var at = entry.AsOfUtc;
        var tp = entry.ProposedTarget!.TargetPrice!.Value;
        var buy = entry.Structure!.Direction == M5FvgDirection.Bullish;
        var touch = market.M1.Candles.FirstOrDefault(c => c.OpenTimeUtc >= at && c.CloseTimeUtc <= wait.Through &&
            (buy ? c.High >= tp : c.Low <= tp))?.CloseTimeUtc;
        DateTimeOffset Cut(int hour, int minute) =>
            new(market.Day.ToDateTime(new TimeOnly(hour + 5, minute)), TimeSpan.Zero);
        var expected = route.Key[..11] switch
        {
            "20260724/AL" => Cut(10, 0),
            "20260728/AL" or "20260728/LL" => Cut(9, 45),
            "20260817/AL" or "20260817/LL" => Cut(10, 5),
            "20260819/AL" or "20260819/LL" => Cut(9, 38),
            "20260904/AH" => Cut(9, 21),
            "20261001/LL" => Cut(9, 40),
            _ => (DateTimeOffset?)null
        };
        Assert.Equal(expected, touch);
        if (route.Key.StartsWith("20260904/LL", StringComparison.Ordinal))
        {
            Assert.Equal(Cut(10, 29), at);
            Assert.Equal(Cut(10, 20), wait.B2Loss);
            Assert.Equal(Cut(10, 35), wait.B1Loss);
            Assert.Equal(Cut(10, 55), wait.First!.At);
            Assert.False(wait.First.SameSeed);
        }
        if (route.Key.StartsWith("20260817/", StringComparison.Ordinal))
        {
            Assert.Equal(Cut(9, 5), wait.TriggerLoss);
            Assert.Equal(window == NasdaqV4Window.Research ? Cut(11, 0) : (DateTimeOffset?)null, wait.First?.At);
        }
        if (route.Key.StartsWith("20260825/", StringComparison.Ordinal))
        {
            Assert.Equal(2, wait.Minutes);
            Assert.True(wait.First!.SameSeed);
            Assert.Equal(29136.9m, wait.First.Wick);
        }
    }

    private static object StopSummary(IGrouping<(NasdaqV4Window Window, NasdaqV4Objective Objective,
        StopArm Arm, ScOriginPolicy Policy), ProtectionDay> g)
    {
        Assert.Equal(75, g.Count());
        Assert.Equal(152, g.Sum(d => d.Candidates));
        var cases = g.SelectMany(d => d.Cases).ToArray();
        var a = g.Key.Objective == NasdaqV4Objective.A;
        object CountCases(Func<ProtectionCase, bool> match)
        {
            var set = cases.Where(match).ToArray();
            var events = set.DistinctBy(c => c.Event).ToArray();
            return new { associations = set.Length, events = events.Length,
                sessions = set.DistinctBy(c => c.Key[..8]).Count(),
                sc = events.Count(c => c.Kind == "StructuralChange"), ifvg = events.Count(c => c.Kind == "IFVG") };
        }
        var missing = cases.Where(c => c.Blocked).ToArray();
        Assert.Equal(a ? 21 : 31, cases.Length);
        Assert.Equal(a ? 11 : 20, missing.Length);
        Assert.Equal(a ? 8 : 14, missing.DistinctBy(c => c.Key[..8]).Count());
        Assert.Equal(a ? 4 : 8, missing.Where(c => c.Kind == "StructuralChange").DistinctBy(c => c.Event).Count());
        Assert.Equal(a ? 4 : 7, missing.Where(c => c.Kind == "IFVG").DistinctBy(c => c.Event).Count());
        return new
        {
            g.Key.Window, g.Key.Objective, g.Key.Arm, g.Key.Policy, candidates = g.Sum(d => d.Candidates),
            aligned = CountCases(_ => true), unavailable = CountCases(c => c.Blocked),
            identified = CountCases(c => c.Choice.Pivot != null), recovered = CountCases(c => c.Recovered),
            survivingRecovery = CountCases(c => c.Recovered && c.Survives),
            ambiguous = CountCases(c => c.Choice.Ambiguous), invalidated = CountCases(c => c.Choice.Invalidated),
            pending = CountCases(c => c.Choice.Pending), conflicts = CountCases(c => c.Conflict),
            geometries = CountCases(c => c.Geometry), surviving = CountCases(c => c.Geometry && c.Survives),
            reservations = g.Count(d => d.Slot.Reserved != null), preserved = g.Count(d => d.Transition == "Preserved"),
            removed = g.Count(d => d.Transition is "Removed" or "Replaced"), added = g.Count(d => d.Transition is "New" or "Replaced"),
            meanRisk = g.Average(d => d.Risk), meanReward = g.Average(d => d.Reward), meanRatio = g.Average(d => d.Ratio),
            economics = IntegratedEconomics.Measure(g.Select(d => (d.Day, d.Slot.Outcome)))
        };
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void ContextualStopDevelopmentComparison()
    {
        Read(Document(StopName + "-protocol.md"), StopSeal);
        Read(Document(OriginName + "-protocol.md"), OriginSeal);
        Read(Document(OriginName + ".ndjson"), ScTrace);
        var frozen = Days(V4Name, V4Result);
        var lines = new List<string>();
        var results = new List<ProtectionDay>();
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
                    var prefixes = new List<NasdaqIntegratedPrefix>();
                    var report = NasdaqIntegratedV4.Replay(market, window, horizon, context =>
                    {
                        var prefix = NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, context, hash);
                        prefixes.Add(prefix);
                        return prefix;
                    });
                    VerifyV4(report);
                    var expected = frozen[day].GetProperty(window == NasdaqV4Window.Research ? "research" : "audited");
                    Assert.Equal(expected.GetRawText(), JsonSerializer.Serialize(V4Evidence(report), Json));
                    var runs = report.Runs.Select(run =>
                        CompareStops(market, report, run, prefixes.ToArray(), expected, results)).ToArray();
                    windows.Add(new { window, report.ExclusiveEndUtc, runs });
                }
                lines.Add(JsonSerializer.Serialize(new { day, hash, horizon, windows, canonicalAdmissionPermitted = false,
                    operationalSignal = false, brokerExecution = false, humanValidationRequired = true }, Json));
            }
        }
        Assert.Equal(75, lines.Count);
        var summaries = results.GroupBy(r => (r.Window, r.Objective, r.Arm, r.Policy)).Select(StopSummary).ToArray();
        Assert.Equal(72, summaries.Length);
        var digest = Publish(".ndjson", string.Join('\n', lines) + "\n");
        Publish("-metrics.json", JsonSerializer.Serialize(new { StopSeal, V4Result, ScTrace, digest, summaries },
            new JsonSerializerOptions(Json) { WriteIndented = true, NewLine = "\n" }) + "\n");

        string Publish(string suffix, string content)
        {
            var path = Document(StopName + suffix);
            var bytes = Encoding.UTF8.GetBytes(content);
            var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            output.WriteLine(suffix + " " + hash);
            if (Environment.GetEnvironmentVariable("MONEYWAY_CONTEXTUAL_STOP_EXPORT") == "1")
            {
                using var file = new FileStream(path, FileMode.CreateNew);
                file.Write(bytes);
            }
            else Assert.Equal(Read(path, hash), content);
            return hash;
        }
    }
}
