using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.UnitTests.Research.Nasdaq.NasdaqConditionalH1LifecycleProjectorV2Tests;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqConditionalH1LifecycleProjectorV3Tests
{
    private readonly NasdaqConditionalH1LifecycleProjectorV3 projector = new();

    [Theory]
    [InlineData(false, 89, 88, 87, 120)]
    [InlineData(true, 111, 112, 113, 80)]
    public void RevisesClosedSweepTwiceAndConfirmsFromTheLastRevision(bool sell, int first, int second, int third, int target)
    {
        var request = Extended(sell);
        var control = new NasdaqConditionalH1LifecycleProjectorV2().Project(request);
        var result = projector.Project(request);

        Assert.Equal("UnresolvedSameSideAnchorReplacement", control.Reason);
        Assert.Equal(control.SequenceId, result.SequenceId);
        Assert.Equal(control.Direction, result.Direction);
        Assert.Equal((decimal)target, result.ActiveTarget!.Price);
        Assert.Equal(JsonSerializer.Serialize(control.ActiveTarget), JsonSerializer.Serialize(result.ActiveTarget));
        Assert.Equal(new decimal[] { first, second, third }, result.AnchorHistory.Select(item => sell ? item.Candle.High : item.Candle.Low));
        Assert.Equal(new[] { At(35), At(40), At(45) }, result.AnchorHistory.Select(item => item.Candle.CloseTimeUtc));
        Assert.Equal(result.InitiatingTakeGroup!.Id, result.AnchorHistory[0].Id);
        Assert.Equal(6, result.AnchorHistory.SelectMany(item => item.Members).Select(item => item.Observation.Id).Distinct().Count());
        Assert.All(result.AnchorHistory.SelectMany(item => item.Members),
            member => Assert.Contains(result.CompatibleTakes, take => take.Observation.Id == member.Observation.Id));
        Assert.Equal(NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation, result.State);
        Assert.Equal(At(50), result.Trigger!.Candle.CloseTimeUtc);
        Assert.Equal(At(52), result.Realignment!.ConfirmedAtUtc);
        Assert.All(result.ConfirmationBranches, branch =>
            Assert.Contains(branch.ObservationId, result.AnchorHistory[^1].Members.Select(member => member.Observation.Id)));
        Assert.False(result.AuthenticatedTemporalAvailability);
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.False(result.OperationalSignal);
    }

    [Fact]
    public void SameExtremeCanRecordDistinctCompatibleReferencesWithoutReplacingTheAnchor()
    {
        var result = projector.Project(Fixture(edit: rows => rows[At(35)] = new(97, 106, 89, 104)));
        var anchor = Assert.Single(result.AnchorHistory);
        var repeat = result.CompatibleTakes.Where(member => member.Observation.Candle.CloseTimeUtc == At(40)).ToArray();
        Assert.Equal(2, repeat.Length);
        // Exercise adding an association with one member already recorded. In the fixed H1
        // inventory both thresholds are already known at the first candle with this extreme.
        var known = new HashSet<string>(StringComparer.Ordinal) { repeat[0].Reference.Id };
        Assert.Equal(repeat[1].Reference.Id, Assert.Single(NasdaqConditionalH1LifecycleProjectorV3.AddReferences(repeat, known)).Reference.Id);
        Assert.False(NasdaqConditionalH1LifecycleProjectorV3.Extends(repeat[0].Observation.Candle, anchor.Candle, sell: false));
        Assert.Equal(NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation, result.State);
    }

    [Fact]
    public void RevisionCanAddAnObservedReferenceWithoutChangingTheInitiatingTake()
    {
        var request = Fixture(londonLow: 85, edit: rows =>
        {
            rows[At(20)] = new(98, 102, 96, 98);
            Block(rows, 35, new(97, 100, 84, 98));
        }) with { AsOfUtc = At(40) };
        var result = projector.Project(request);
        var original = Assert.Single(result.InitiatingTakeGroup!.Members);
        Assert.Equal("AL", original.Reference.Category);
        Assert.Equal(original.Observation.Id, result.SequenceId);
        Assert.Equal(2, result.AnchorHistory.Count);
        Assert.Equal(new[] { "AL", "LL" }, result.AnchorHistory[^1].Members.Select(member => member.Reference.Category).Order());
        var added = Assert.Single(result.CompatibleTakes, member => member.Reference.Category == "LL");
        Assert.Equal(At(40), added.Observation.AvailableAtUtc);
        Assert.Equal(120m, result.ActiveTarget!.Price);
    }

    [Theory]
    [InlineData(104, "MaterialEventsAtSameCut")]
    [InlineData(103, "UnresolvedReplacementTriggerOrder")]
    public void ExtensionCannotBeOrderedBeforeConfirmationAtItsOwnClose(int close, string reason)
    {
        var request = Fixture(edit: rows =>
        {
            rows[At(20)] = new(98, 102, 96, 98);
            Block(rows, 35, new(97, 104, 88, close));
        });
        // The old 08:25 structural high is 106. Lower it only in the old-anchor collision case.
        if (close == 104)
        {
            request = Fixture(edit: rows =>
            {
                rows[At(20)] = new(98, 102, 96, 98);
                rows[At(25)] = new(98, 103, 96, 98);
                Block(rows, 35, new(97, 104, 88, close));
            });
        }
        var result = projector.Project(request);
        Assert.Equal(reason, result.Reason);
        Assert.Equal(At(40), result.Transitions[^1].AtUtc);
        Assert.Single(result.AnchorHistory);
        Assert.Null(result.Trigger);
    }

    [Fact]
    public void OppositeFirstTakesAndLaterTargetCancellationRemainTerminal()
    {
        var opposite = projector.Project(Fixture(edit: rows => rows[At(30)] = new(98, 131, 89, 97)));
        Assert.Equal("OppositeReferencesAtFirstTake", opposite.Reason);
        Assert.Empty(opposite.AnchorHistory);

        var cancelled = projector.Project(Extended(edit: rows => rows[At(41)] = new(98, 131, 98, 99)));
        Assert.Equal("ActiveTargetReached", cancelled.Reason);
        Assert.Equal(At(42), cancelled.Transitions[^1].AtUtc);
        Assert.Equal(2, cancelled.AnchorHistory.Count);
        Assert.Null(cancelled.Trigger);
        Assert.Contains(cancelled.Inventory.Single(r => r.Category == "AH").Id, cancelled.Transitions[^1].EvidenceIds!);
    }

    [Fact]
    public void ExtensionAfterStepFourCannotReplaceConfirmedAnchor()
    {
        var request = Fixture(edit: rows => rows[At(45)] = new(105, 105, 88, 105)) with { AsOfUtc = At(50) };
        var control = new NasdaqConditionalH1LifecycleProjectorV2().Project(request);
        var result = projector.Project(request);

        Assert.NotNull(control.Trigger);
        Assert.Equal(control.Trigger.MarketEventId, result.Trigger!.MarketEventId);
        Assert.Equal(control.Realignment!.Id, result.Realignment!.Id);
        Assert.Equal(JsonSerializer.Serialize(control.Transitions), JsonSerializer.Serialize(result.Transitions));
        Assert.Single(result.AnchorHistory);
        Assert.Contains(result.CompatibleTakes, member => member.Observation.Candle.CloseTimeUtc == At(50) &&
            member.Observation.Candle.Low == 88m);
    }

    [Fact]
    public void FutureDataCannotMoveAnAnchorOrConfirmAtAnEarlierCut()
    {
        var request = Extended();
        for (var minute = 34; minute <= 52; minute++)
        {
            var cut = At(minute);
            var full = request with { AsOfUtc = cut };
            var prefix = full with { H1 = Prefix(full.H1, cut), M5 = Prefix(full.M5, cut), M1 = Prefix(full.M1, cut) };
            var result = projector.Project(full);
            Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(projector.Project(prefix)));
            Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(projector.Project(full)));
            Assert.Equal(new[] { 35, 40, 45 }.Count(anchor => anchor <= minute), result.AnchorHistory.Count);
        }
    }

    [Fact]
    public void IntegratedComparisonUsesV3WithoutChangingTheControlContract()
    {
        var request = NasdaqConditionalH1BracketEligibilityTests.Bracket() with { AsOfUtc = At(54) };
        var simulation = new NasdaqConditionalH1TradeSimulationV2();
        var control = simulation.Evaluate(request);
        var revised = simulation.EvaluateWithLifecycleV3(request);

        Assert.NotNull(control.Outcome!.EntryUtc);
        Assert.Equal(NasdaqConditionalH1TradeSimulationV2.Id, control.CandidateId);
        Assert.Equal(NasdaqConditionalH1TradeSimulationV2.LifecycleV3ComparisonId, revised.CandidateId);
        Assert.IsType<NasdaqConditionalLifecycleProjectionV3>(revised.SignalBracket!.Lifecycle);
        Assert.Equal(JsonSerializer.Serialize(control.Outcome), JsonSerializer.Serialize(revised.Outcome));
        Assert.Equal(control.ReservedAtUtc, revised.ReservedAtUtc);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AdmittedCompositionPreservesNativeOpenAndIgnoresFutureEvidence(bool revise)
    {
        var request = Extended() with { SourceProvenance = "Registered Development research fixture" };
        for (var minute = 34; minute <= 52; minute++)
        {
            var cut = At(minute);
            var full = request with { AsOfUtc = cut };
            var prefix = full with { H1 = Prefix(full.H1, cut), M5 = Prefix(full.M5, cut), M1 = Prefix(full.M1, cut) };
            var original = NasdaqConditionalH1TradeSimulationV2.EvaluateAdmitted(full, 3, revise);
            var bounded = NasdaqConditionalH1TradeSimulationV2.EvaluateAdmitted(prefix, 3, revise);
            Assert.Equal(JsonSerializer.Serialize(original), JsonSerializer.Serialize(bounded));
            Assert.Equal(cut, original.Lifecycle.AsOfUtc);
            Assert.Equal(request.SourceProvenance, original.Lifecycle.SourceProvenance);
            Assert.All(original.Lifecycle.Transitions.Where(transition => transition.Candle is not null), transition =>
                Assert.Equal(transition.Candle!.OpenTimeUtc.AddHours(3).ToUnixTimeSeconds(), transition.NativeOpen));
        }
    }

    private static NasdaqConditionalLifecycleRequest Extended(bool sell = false, Action<Dictionary<DateTimeOffset, Ohlc>>? edit = null) =>
        Fixture(sell, edit: rows =>
        {
            rows[At(20)] = new(98, 102, 96, 98);
            Block(rows, 35, new(97, 100, 88, 98));
            Block(rows, 40, new(98, 100, 87, 98));
            Block(rows, 45, new(98, 107, 97, 104));
            rows[At(50)] = new(104, 105, 101, 102);
            rows[At(51)] = new(102, 107, 102, 106);
            edit?.Invoke(rows);
        }) with { AsOfUtc = At(52) };

    private static void Block(Dictionary<DateTimeOffset, Ohlc> rows, int minute, Ohlc prices)
    {
        rows[At(minute)] = prices;
        for (var offset = 1; offset < 5; offset++)
            rows[At(minute + offset)] = new(prices.Close, prices.Close, prices.Close, prices.Close);
    }

    private static CandleSeries Prefix(CandleSeries series, DateTimeOffset cut) =>
        new(series.ProviderId, series.Symbol, series.Timeframe, series.Candles.TakeWhile(candle => candle.CloseTimeUtc <= cut));

    private static DateTimeOffset At(int minute) => new(2026, 10, 21, 13, minute, 0, TimeSpan.Zero);
}
