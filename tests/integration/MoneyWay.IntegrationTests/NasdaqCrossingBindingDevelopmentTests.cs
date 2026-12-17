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

public sealed class NasdaqCrossingBindingDevelopmentTests(Xunit.Abstractions.ITestOutputHelper output)
{
    internal static string DescribeH4(NasdaqH4DirectionReport report) =>
        $"{report.ExpectedCloseUtc:HH:mm} {report.Blocker} {report.Compatibility} " +
        string.Join(" | ", report.Profiles.Select(p =>
        {
            var s = p.Evidence.StructureEvidence;
            return $"{s.Profile.LeftBars} {s.Status} {s.Classification} {s.ConfirmedPivots.Count(c => c.Kind == H4PivotKind.High)}/" +
                $"{s.ConfirmedPivots.Count(c => c.Kind == H4PivotKind.Low)} {p.Persistent.Direction} {p.Retained.Decision.Status} " +
                string.Join(',', p.Evidence.ContextEvents.Select(e => $"{e.Kind}/{e.Direction}/{e.ObservedAtUtc:ddHH}/{e.Reference.Price:F1}")) +
                string.Join(',', p.Wickfill.ObservedSequences.Select(w => w.Status));
        }));

    public sealed class DevelopmentFactAttribute : FactAttribute
    {
        public DevelopmentFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("MONEYWAY_BINDING_DEVELOPMENT_ROOT")))
                Skip = "Requires three pinned Development packets and the December publications.";
        }
    }

    [DevelopmentFact]
    public void FivePinnedSessionsReevaluateBAndDecemberPublicationsRetainTheirAbstentions()
    {
        const string summer = "nasdaq-retrospective-development-202607-202608-v1/";
        Check(summer + "2026-07/authorized-retrospective-packet-v1.json",
            "1dbe9031fbb500957ed6b6e213be5f66f0f2159096ebdad81d855490a5ce9811",
            (new(2026, 7, 8), "AL", 0), (new(2026, 7, 21), "AH", 1), (new(2026, 7, 3), "AH", 120));
        Check(summer + "2026-08/authorized-retrospective-packet-v1.json",
            "f74feac2cc7e02c0d5cfd627c77dde7dab99cfc3ad54894d40e3f104d09f59c1", (new(2026, 8, 14), "AH", 0));
        Check("nasdaq-retrospective-development-202610-v1/retrospective-packet-v1.json",
            "6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b", (new(2026, 10, 6), "LH", 0));
        CheckPublication(15, 15687, "b2ba4f21c5b48a1eea323e063c8fa8ed253f1b07e1873259089ff664d2d3b0e5");
        CheckPublication(16, 17075, "e5f96f596959e6228734471f5bf030cf887673b1003c714ca6bbf7c9196a3e31");
        CheckPublication(17, 18455, "32a34abc30d9be8af1a2cf53b9dcfc549ae47021afcc2a07f2abf8e4564cdae9");
        CheckPublication(17, 18512, "844cfcb29bff5c32c6d58bac476f10cc9770c6f57e3bcbfcd476d72e02820ce0");
    }

    private static void CheckPublication(int day, int sequence, string hash)
    {
        var root = Environment.GetEnvironmentVariable("MONEYWAY_BINDING_DEVELOPMENT_ROOT")!;
        var path = Path.Combine(root, $"demo-v1-conditional-tail-handoff-202612{day}-v1", "publication", hash + ".json");
        using var original = JsonDocument.Parse(NasdaqEvidenceSources.ReadPinned(path, hash));
        var demo = original.RootElement.GetProperty("demo");
        Assert.Equal(sequence, demo.GetProperty("boundary").GetProperty("sequence").GetInt32());
        var latest = demo.GetProperty("latest");
        Assert.All(latest.GetProperty("evidence").EnumerateArray(), e =>
            Assert.True(e.GetProperty("sequence").GetInt32() <= sequence));
        var lanes = latest.GetProperty("lanes").EnumerateArray().Select(l => l.GetProperty("lifecycle")).ToArray();
        Assert.Equal(new[] { "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V2", "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V3" },
            lanes.Select(l => l.GetProperty("candidate_id").GetString()));
        Assert.All(lanes, l => Assert.Equal("UnresolvedTakeTriggerOrder", l.GetProperty("blocker").GetString()));
        if (day != 17) return;
        Assert.Equal(14, latest.GetProperty("evidence").EnumerateArray().Count(e => e.GetProperty("timeframe").GetString() == "H1"));
        if (sequence == 18512)
        {
            var minute = Assert.Single(latest.GetProperty("evidence").EnumerateArray(),
                e => e.GetProperty("sequence").GetInt32() == sequence && e.GetProperty("timeframe").GetString() == "M1");
            Assert.Equal("dcbb1edd64a3dd799801fdc4b24364d679c16494c524f3a2a16f7a099e3ea55b",
                minute.GetProperty("probe_sha256").GetString());
            // Separate documented M1 extract. London High belongs to a later lifecycle investigation.
            const decimal open = 26768.7m, high = 26808.4m;
            var levels = lanes[0].GetProperty("nominal_projection").GetProperty("inventory");
            var london = levels.EnumerateArray().Single(e => e.GetProperty("category").GetString() == "LH");
            var price = london.GetProperty("price").GetDecimal();
            Assert.True(open < price && high > price);
            Assert.All(lanes, lane => Assert.Single(lane.GetProperty("steps").EnumerateArray()));
            return;
        }
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            Converters = { new JsonStringEnumConverter() }
        };
        foreach (var lane in lanes)
        {
            var projection = lane.GetProperty("nominal_projection");
            var branch = Assert.Single(projection.GetProperty("confirmation_branches").EnumerateArray());
            var evidence = branch.GetProperty("confirmations")
                .Deserialize<NasdaqConditionalLifecycleConfirmationEvidence[]>(options)!;
            var comparison = NasdaqSimultaneousConfirmationResearch.InspectPublication(
                latest.GetProperty("observed_through_host_utc_candidate").GetDateTimeOffset(), hash, evidence);
            Assert.Equal(2, Assert.Single(comparison.StructuralChanges).Assertions.Count);
            Assert.Equal(2, comparison.Inversions.Count);
            Assert.Equal(4, evidence.Length);
            Assert.Equal(0, comparison.DuplicateCount);
            Assert.Equal("MissingCrossingBinding", comparison.Reason);
            Assert.Null(comparison.BaselineArbitrationUnresolved);
            Assert.True(comparison.ArbitrationUnresolved);
            var asia = projection.GetProperty("inventory").EnumerateArray()
                .Single(e => e.GetProperty("category").GetString() == "AH");
            Assert.Equal(asia.GetProperty("id").GetString(), branch.GetProperty("reference_id").GetString());
            var asiaHigh = asia.GetProperty("price").GetDecimal();
            Assert.Equal(26606.6m, decimal.Round(asiaHigh, 1));
            Assert.Null(comparison.JointConfirmation);
            Assert.All(evidence, e =>
            {
                Assert.Equal(26643.0999999999985448m, e.Candle.Close);
                Assert.True(e.Candle.Low > asiaHigh);
                Assert.Equal(M5FvgDirection.Bearish, e.Direction);
                if (e.FrozenStructuralReference is { } sc) Assert.Equal(26694.5m, sc.Price);
            });
            Assert.Equal(new[] { (26675.5m, 26687.5m), (26686.7999999999992725m, 26700.0999999999985448m) },
                evidence.Where(e => e.Origin is not null).Select(e => (e.Origin!.LowerBoundary, e.Origin.UpperBoundary))
                    .OrderBy(zone => zone.LowerBoundary));
        }
    }

    private void Check(string path, string hash, params (DateOnly Date, string Category, int Minute)[] cases)
    {
        var root = Environment.GetEnvironmentVariable("MONEYWAY_BINDING_DEVELOPMENT_ROOT")!;
        var packet = JsonSerializer.Deserialize<Packet>(NasdaqEvidenceSources.ReadPinned(Path.Combine(root, path), hash),
            new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } })!;
        ValidateIdentity(packet);
        var scope = NasdaqRetrospectiveAuthorization.Load().Resolve(hash, packet.Sessions);
        var native = packet.Frames.Single(f => f.Timeframe == "H4");
        var h4 = Project(native, 3, scope).Candles.Zip(native.Bars, (c, raw) =>
            new NasdaqH4Source(raw.OriginalTime, new(c, c.CloseTimeUtc, $"{native.OriginalSha256}/{raw.OriginalTime}"))).ToArray();
        var frames = packet.Frames.Where(f => f.Timeframe is "H1" or "M1" or "M5")
            .ToDictionary(f => f.Timeframe, f => Project(f, 3, scope));
        // Coverage regression only, at the first M5 close. No lifecycle or financial simulation.
        Assert.Equal(cases[0].Date.Month == 10 ? 22 : 21, packet.Sessions.Length);
        foreach (var session in packet.Sessions)
        {
            var preparation = NasdaqRetrospectiveScope.Preparation(session);
            var cutoff = preparation.AddMinutes(35);
            var prefix = frames.SelectMany(pair => pair.Value.Candles.Where(c =>
                c.OpenTimeUtc >= preparation.AddHours(pair.Key == "H1" ? -15 : -6) &&
                c.CloseTimeUtc <= (pair.Key == "H1" ? preparation : cutoff)))
                .Select(c => new NasdaqObservedCandle(c, c.CloseTimeUtc, $"{c.Timeframe}/{c.OpenTimeUtc:O}")).ToArray();
            CrossingM5Report Strict(IEnumerable<NasdaqObservedCandle> source) =>
                NasdaqCausalCrossingM5Binding.Evaluate(session, cutoff, frames["H1"].ProviderId,
                    frames["H1"].Symbol, source, hash + "/conditional-UTC+3");
            var strict = Strict(prefix);
            Assert.All(strict.Bindings, b => Assert.NotNull(b.Contrast));
            var availability = NasdaqM5StructuralAvailabilityResearch.Compare(session, cutoff, frames["H1"].ProviderId,
                frames["H1"].Symbol, prefix, hash + "/conditional-UTC+3");
            Assert.Equal(JsonSerializer.Serialize(strict.Bindings),
                JsonSerializer.Serialize(availability.References.Select(r => r.A.Binding)));
            var missing = prefix.Where(row => row.Candle.OpenTimeUtc != preparation.AddHours(-15));
            Assert.All(Strict(missing).Bindings, b => Assert.Equal(CrossingM5Order.InsufficientCoverage, b.Order));
        }
        foreach (var (day, category, minute) in cases)
        {
            Assert.Contains(day, packet.Sessions);
            var prep = NasdaqRetrospectiveScope.Preparation(day);
            var confirm = prep.AddMinutes(minute == 120 ? 155 : 35);
            var probe = new NasdaqH4DirectionProbe(category == "AL" ? H4ResearchDirection.Buy : H4ResearchDirection.Sell,
                confirm, $"{hash}/{category}");
            var (context, episode) = NasdaqH4ReceiptCompatibility.Compare(day, confirm, H4ClockBasis.DevelopmentNominalPlusThree,
                h4, hash, probe);
            output.WriteLine($"H4 {day:yyyy-MM-dd} {context.Sources.Count}/{context.RequiredBars} " + DescribeH4(context));
            output.WriteLine($"H4 episode {day:yyyy-MM-dd} {episode.Sources.Count} " + DescribeH4(episode));
            Assert.Equal(day.Month == 8 ? H4Compatibility.DirectionContradicted : H4Compatibility.DirectionIndeterminate,
                context.Compatibility);
            Assert.Equal(prep, context.ExpectedCloseUtc);
            Assert.Equal(context.Compatibility, episode.Compatibility);
            Assert.True(NasdaqH4DirectionalCompatibility.Evaluate(prep, H4ClockBasis.DevelopmentNominalPlusThree,
                h4, hash, preparationWindow: true).ExactCloseAvailable);
            Assert.False(context.CanonicalAdmissionPermitted);
            var end = prep.AddMinutes(210);
            CandleSeries Slice(string key) => new(frames[key].ProviderId, frames[key].Symbol, frames[key].Timeframe,
                frames[key].Candles.Where(c => c.OpenTimeUtc >= prep.AddHours(key == "H1" ? -15 : -6) &&
                    c.CloseTimeUtc <= (key == "H1" ? prep : end)));
            var request = new NasdaqConditionalLifecycleRequest(day, end, Slice("H1"), Slice("M5"), Slice("M1"), hash);
            var cursor = new CanonicalMultiTimeframeReplayCursor([request.H1, request.M5, request.M1,
                new CandleSeries(request.M1.ProviderId, request.M1.Symbol, new(4, TimeframeUnit.Hour),
                    h4.Where(r => r.Observation.AvailableAtUtc <= confirm).Select(r => r.Observation.Candle))]);
            var integrated = new List<NasdaqIntegratedPrefix>();
            while (cursor.TryAdvance(out var frame) && frame!.AsOfUtc <= confirm)
            {
                if (frame.AsOfUtc != confirm) continue;
                var replay = new CreateStrategyReplayContextUseCase().ExecuteCanonical(MoneyWayNasdaqStrategyDefinition.Instance, frame);
                integrated.Add(NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, replay, hash));
            }
            var trace = NasdaqIntegratedCausalLifecycle.Run(day, new(NasdaqIntegratedCoverage.StrictDevelopment), confirm, integrated);
            var lane = Assert.Single(trace.Steps).References.Single(l => l.Category == category);
            output.WriteLine($"Integrated {day} {category} {lane.Progress} {lane.Window} {lane.Target?.Status} {lane.Replacement?.Arbitration.Reason}");
            Assert.Equal(context.Compatibility, lane.Window);
            Assert.False(lane.GrantsStrategicProgression);
            if (minute != 1) Assert.Equal("StructuralAvailabilityUnavailable", lane.Progress);
            var expected = minute == 120 ? "ExclusiveWindowEnd" : "UnresolvedTakeTriggerOrder";
            Assert.Equal(expected, new NasdaqConditionalH1LifecycleProjectorV2().Project(request).Reason);
            Assert.Equal(expected, new NasdaqConditionalH1LifecycleProjectorV3().Project(request).Reason);
            var rows = request.H1.Candles.Concat(request.M5.Candles).Concat(request.M1.Candles)
                .Select(c => new NasdaqObservedCandle(c, c.CloseTimeUtc, $"{c.Timeframe}/{c.OpenTimeUtc.AddHours(3).ToUnixTimeSeconds()}"));
            var report = NasdaqCausalCrossingM5Binding.Evaluate(day, end, request.M1.ProviderId,
                request.M1.Symbol, rows, hash + "/conditional-UTC+3");
            var b = report.Bindings.Single(r => r.Category == category);
            Assert.Equal(probe.Direction, NasdaqH4DirectionProbe.FromConfirmation(b)!.Direction);
            Assert.Equal(confirm, b.ConfirmationSupportingCutUtc);
            var arms = NasdaqM5StructuralAvailabilityResearch.Compare(day, end, request.M1.ProviderId,
                request.M1.Symbol, rows, hash + "/conditional-UTC+3").References.Single(r => r.Category == category);
            Assert.Equal(JsonSerializer.Serialize(b), JsonSerializer.Serialize(arms.A.Binding));
            Assert.Equal(b.Order, arms.C.Binding.Order);
            Assert.Equal(b.Anchor!.Candle.OpenTimeUtc, arms.B.Binding.Anchor!.Candle.OpenTimeUtc);
            Assert.Equal(minute == 1, arms.B.ContextEvaluated);
            if (minute != 1)
                Assert.Equal(arms.LastStructuralDependency!.AvailableAtUtc, arms.EarliestPossibleCrossingUtc);
            var comparison = NasdaqSimultaneousConfirmationResearch.Compare(report, category);
            output.WriteLine($"{day:yyyy-MM-dd} {comparison.Reason} SC {comparison.StructuralChanges.Count} IFVG {comparison.Inversions.Count}");
            Assert.Equal(b.ArbitrationUnresolved, comparison.BaselineArbitrationUnresolved);
            Assert.Equal(b.Claims!.Count, comparison.StructuralChanges.Concat(comparison.Inversions).Sum(e => e.Assertions.Count));
            Assert.False(comparison.GrantsStrategicProgression);
            Assert.Null(NasdaqSimultaneousConfirmationResearch.Compare(report, category,
                NasdaqConfirmationScope.TriggerDependentLifecycle).JointConfirmation);
            output.WriteLine($"{day:yyyy-MM-dd} {category} {b.Order} {b.ConfirmationSupportingCutUtc:O} " +
                string.Join(",", b.Claims!.Select(c => c.Kind)));
            Assert.Equal(prep.AddMinutes(31 + minute), b.FirstSupportingCutUtc);
            Assert.False(b.GrantsTradeEligibility);
            Assert.Null(b.FirstVerifiedAvailabilityUtc);
            if (minute == 120)
            {
                Assert.Null(comparison.JointConfirmation);
                Assert.Equal(prep.AddMinutes(75), b.PreviousConfirmationUtc);
                Assert.Equal(CrossingM5Order.ConfirmationBeforeCrossing, b.PreviousAnchorOrder);
                Assert.Equal(prep.AddMinutes(150), b.Anchor!.Candle.OpenTimeUtc);
                var sc = Assert.Single(b.Claims!);
                Assert.Equal(M5ConfirmationKind.StructuralChange, sc.Kind);
                Assert.Equal(prep.AddMinutes(155), sc.ConfirmedAtUtc);
                Assert.Equal(prep.AddMinutes(150), sc.FrozenStructuralReference!.SelectedAtUtc);
                continue;
            }
            Assert.Equal(prep.AddMinutes(30), b.Anchor!.Candle.OpenTimeUtc);
            var distinctStructure = day == new DateOnly(2026, 7, 21);
            Assert.Equal(distinctStructure ? 2 : 1, comparison.StructuralChanges.Count);
            Assert.Equal(distinctStructure || day.Month == 10 ? 2 : 1, comparison.Inversions.Count);
            Assert.Equal(!distinctStructure, comparison.JointConfirmation is not null);
            Assert.Equal(distinctStructure ? "DistinctStructuralReferences" : "SharedConfirmationClose", comparison.Reason);
            Assert.Equal(prep.AddMinutes(35), b.ConfirmationSupportingCutUtc);
            Assert.Equal(CrossingM5Order.CrossingBeforeConfirmation, b.Order);
            Assert.True(b.ArbitrationUnresolved);
            Assert.True(b.HumanValidationRequired);
        }
    }
}
