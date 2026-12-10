using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqConditionalH1LifecycleProjectorV2Tests
{
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");
    private static readonly Timeframe Hour = new(1, TimeframeUnit.Hour);
    private static readonly Timeframe Five = new(5, TimeframeUnit.Minute);
    private static readonly Timeframe One = new(1, TimeframeUnit.Minute);
    private static readonly DateOnly Date = new(2026, 10, 21);
    private static readonly DateTimeOffset London = At(2, 0);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SingleReferencePreservesV1DirectionAndEveryTransition(bool sell)
    {
        var request = Fixture(sell, londonLow: 85);
        var v1 = Control(request);
        var v2 = Project(request);

        Assert.Equal(NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation, v1.State);
        Assert.Equal(sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish, v1.Direction);
        Assert.Equal(v1.Direction, v2.Direction);
        Assert.Equal(v1.SequenceId, v2.SequenceId);
        Assert.Equal(v1.InitiatingTake!.Id, Assert.Single(v2.InitiatingTakeGroup!.Members).Observation.Id);
        Assert.Equal(JsonSerializer.Serialize(v1.Transitions), JsonSerializer.Serialize(v2.Transitions));
        Assert.Equal(JsonSerializer.Serialize(v1.ActiveTarget), JsonSerializer.Serialize(v2.ActiveTarget));
        Assert.Equal(v1.Trigger!.MarketEventId, v2.Trigger!.MarketEventId);
        Assert.Equal(v1.Realignment!.Id, v2.Realignment!.Id);
        Assert.Equal("EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V1", v1.CandidateId);
        Assert.Equal("EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V2", v2.CandidateId);
    }

    [Theory]
    [InlineData(false, 120)]
    [InlineData(true, 80)]
    public void SameSideGroupHasOneLineageAndReusesEvaluatorProducedConfirmation(bool sell, int target)
    {
        var request = Fixture(sell);
        var v1 = Control(request);
        var v2 = Project(request);
        Assert.Equal("MultipleReferencesAtFirstTake", v1.Reason);
        Assert.Null(v1.InitiatingTake);
        Assert.Null(v2.InitiatingTake);
        Assert.Equal(sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish, v2.Direction);
        var group = v2.InitiatingTakeGroup!;
        Assert.Equal(group.Id, v2.SequenceId);
        Assert.Equal(sell ? ["AH", "LH"] : new[] { "AL", "LL" }, group.Members.Select(member => member.Reference.Category).Order());
        Assert.Equal(2, group.Members.Select(member => member.Observation.Id).Distinct().Count());
        Assert.All(group.Members, member =>
        {
            Assert.Equal(member.Reference.Id, member.Observation.ReferenceId);
            Assert.NotEmpty(member.Reference.SourceCandles);
            Assert.Equal(At(8, 35), member.Observation.AvailableAtUtc);
            Assert.Same(group.Candle, member.Observation.Candle);
        });
        Assert.Equal((decimal)target, v2.ActiveTarget!.Price);
        Assert.Equal(At(8, 35), v2.ActiveTarget.SelectedAtUtc);
        Assert.Equal(NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation, v2.State);
        Assert.Equal(M5ConfirmationKind.IFVG, v2.Trigger!.Kind);
        Assert.Equal(At(8, 40), v2.Trigger.Candle.CloseTimeUtc);
        Assert.Equal(At(8, 42), v2.Realignment!.ConfirmedAtUtc);
        Assert.Equal(2, v2.ConfirmationBranches.Count);
        Assert.Equal(2, v2.ConfirmationBranches.Select(branch => branch.ObservationId).Distinct().Count());
        Assert.All(v2.ConfirmationBranches, branch =>
            Assert.Equal(v2.Trigger.MarketEventId, Assert.Single(branch.Confirmations).MarketEventId));
        Assert.False(v2.CanonicalAdmissionPermitted);
        Assert.False(v2.OperationalSignal);
        Assert.False(v2.AuthenticatedTemporalAvailability);
    }

    [Fact]
    public void EqualPriceReferencesSurviveWhileRepeatedObservationDoesNotChangeLineage()
    {
        var result = Project(Fixture(londonLow: 90));
        var group = result.InitiatingTakeGroup!;
        Assert.Equal(2, group.Members.Count);
        Assert.All(group.Members, member => Assert.Equal(90m, member.Reference.Price));

        var duplicate = NasdaqConditionalLifecycleTakeGroup.Create(group.Candle,
            group.Members.Reverse().Concat(group.Members));
        Assert.Equal(group.Id, duplicate.Id);
        Assert.Equal(group.Members.ToArray(), duplicate.Members.ToArray());
    }

    [Fact]
    public void OppositeReferencesCannotInitiateOneGroup()
    {
        var result = Project(Fixture(edit: edit => edit[At(8, 30)] = new(98, 125, 89, 97)));
        Assert.Equal("OppositeReferencesAtFirstTake", result.Reason);
        Assert.Null(result.Direction);
        Assert.Null(result.InitiatingTakeGroup);
        Assert.Null(result.ActiveTarget);
    }

    [Fact]
    public void MaterialConfirmationConflictIsNotResolvedByIdenticalMarketIds()
    {
        var result = Project(Fixture());
        var first = result.ConfirmationBranches[0];
        var second = result.ConfirmationBranches[1];
        Assert.True(NasdaqConditionalH1LifecycleProjectorV2.EquivalentConfirmations([first, second]));
        Assert.False(NasdaqConditionalH1LifecycleProjectorV2.EquivalentConfirmations([first, second with { Confirmations = [] }]));
        var claim = Assert.Single(second.Confirmations);
        var changedOrigin = claim.Origin! with { LowerBoundary = claim.Origin.LowerBoundary - 1m };
        var conflict = second with { Confirmations = [claim with { Origin = changedOrigin }] };
        Assert.False(NasdaqConditionalH1LifecycleProjectorV2.EquivalentConfirmations([first, conflict]));
    }

    [Fact]
    public void GroupDoesNotResolveDistinctTiedScAndIfvg()
    {
        var result = Project(Fixture(literalFvg: true));
        Assert.Equal("AmbiguousFirstTrigger", result.Reason);
        Assert.Equal(2, result.ConfirmationBranches.Count);
        Assert.All(result.ConfirmationBranches, branch =>
            Assert.Equal(2, branch.Confirmations.Select(item => item.MarketEventId).Distinct().Count()));
        Assert.Null(result.Trigger);
        Assert.Null(result.Realignment);
    }

    [Fact]
    public void SameWickRepeatsStayInGroupButExtensionStillAbstains()
    {
        var repeated = Project(Fixture(edit: edit => edit[At(8, 35)] = new(97, 106, 89, 104)));
        Assert.Equal(NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation, repeated.State);
        Assert.Contains(repeated.Transitions, item => item.Reason == "CompatibleSameSideRepeat");
        var extended = Project(Fixture(edit: edit =>
        {
            edit[At(8, 35)] = new(97, 100, 88, 98);
            for (var at = At(8, 36); at < At(8, 40); at = at.AddMinutes(1))
                edit[at] = new(98, 98, 98, 98);
        }));
        Assert.Equal(repeated.SequenceId, extended.SequenceId);
        Assert.Equal("UnresolvedSameSideAnchorReplacement", extended.Reason);
        Assert.Null(extended.Trigger);
    }

    [Fact]
    public void PriorTargetContactAndTerminalCancellationStillApplyToGroup()
    {
        var prior = Project(Fixture(edit: edit => edit[At(8, 6)] = new(105, 120, 104, 105)));
        Assert.Equal("TargetReachedBeforeSelection", prior.Reason);
        Assert.Equal(2, prior.InitiatingTakeGroup!.Members.Count);
        Assert.Null(prior.ActiveTarget);
        var request = Fixture(edit: edit =>
        {
            edit[At(8, 40)] = new(104, 120, 101, 102);
            edit[At(8, 41)] = new(102, 122, 102, 121);
        });
        var cancelled = Project(request with { AsOfUtc = At(8, 41) });
        var later = Project(request);
        Assert.Equal("ActiveTargetReached", cancelled.Reason);
        Assert.Equal(NasdaqConditionalLifecycleState.Invalidated, later.State);
        Assert.Equal(cancelled.SequenceId, later.SequenceId);
        Assert.Equal(JsonSerializer.Serialize(cancelled.Transitions), JsonSerializer.Serialize(later.Transitions));
        Assert.Null(later.Realignment);
    }

    [Fact]
    public void GroupTraceIsDeterministicAndTheUnclosedOrFutureIntervalsCannotEnrichIt()
    {
        var request = Fixture();
        for (var cut = At(8, 34); cut <= At(8, 43); cut = cut.AddMinutes(1))
        {
            var full = request with { AsOfUtc = cut };
            var prefix = full with
            {
                M1 = Series(One, full.M1.Candles.Where(candle => candle.CloseTimeUtc <= cut)),
                M5 = Series(Five, full.M5.Candles.Where(candle => candle.CloseTimeUtc <= cut))
            };
            var actual = Project(full);
            Assert.Equal(JsonSerializer.Serialize(actual), JsonSerializer.Serialize(Project(prefix)));
            if (cut < At(8, 35)) Assert.Null(actual.InitiatingTakeGroup);
            if (cut < At(8, 40)) Assert.Empty(actual.ConfirmationBranches);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void OctoberUnavailableInterpretationsHaveTheSameAbstentionsAsV1(int offset)
    {
        const string packet = "6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b";
        var request = Fixture() with { OctoberDevelopment = new(packet, offset) };
        Assert.Equal(Control(request).Reason, Project(request).Reason);
        Assert.Null(Project(request).InitiatingTakeGroup);
    }

    private static NasdaqConditionalLifecycleProjection Control(NasdaqConditionalLifecycleRequest request) =>
        new NasdaqConditionalH1LifecycleProjector().Project(request);

    private static NasdaqConditionalLifecycleProjectionV2 Project(NasdaqConditionalLifecycleRequest request) =>
        new NasdaqConditionalH1LifecycleProjectorV2().Project(request);

    internal static NasdaqConditionalLifecycleRequest Fixture(bool sell = false, decimal londonLow = 92,
        bool literalFvg = false, Action<Dictionary<DateTimeOffset, Ohlc>>? edit = null)
    {
        var rows = Enumerable.Range(0, 580).ToDictionary(i => London.AddMinutes(i), _ => new Ohlc(105, 106, 104, 105));
        rows[At(7, 0)] = new(101, 120, londonLow, 101);
        var origin = At(8, literalFvg ? 15 : 10);
        Block(origin, new(105, 107, 102, 104));
        Block(origin.AddMinutes(5), new(104, 105, 95, 98));
        Block(origin.AddMinutes(10), new(98, 100, 96, 98));
        if (!literalFvg) Block(At(8, 25), new(98, 106, 96, 98));
        Block(At(8, 30), new(98, 100, 89, 97));
        Block(At(8, 35), new(97, 106, 96, 104));
        rows[At(8, 40)] = new(104, 105, 101, 102);
        rows[At(8, 41)] = new(102, 107, 102, 106);
        edit?.Invoke(rows);
        var minutes = rows.OrderBy(row => row.Key).Select(row => CandleAt(One, row.Key, Mirror(row.Value))).ToArray();
        var asia = Enumerable.Range(0, 9).Select(i => CandleAt(Hour, At(17, 0).AddDays(-1).AddHours(i),
            Mirror(i == 0 ? new(105, 130, 90, 105) : new(105, 106, 104, 105))));
        return new(Date, At(8, 42), Series(Hour, asia.Concat(minutes.Take(360).Chunk(60).Select(chunk => Aggregate(Hour, chunk)))),
            Series(Five, minutes.Chunk(5).Select(chunk => Aggregate(Five, chunk))), Series(One, minutes), "Synthetic compatible takes");

        Ohlc Mirror(Ohlc p) => sell ? new(200 - p.Open, 200 - p.Low, 200 - p.High, 200 - p.Close) : p;
        void Block(DateTimeOffset open, Ohlc prices)
        {
            rows[open] = prices;
            for (var i = 1; i < 5; i++)
                rows[open.AddMinutes(i)] = new(prices.Close, prices.Close, prices.Close, prices.Close);
        }
    }

    internal sealed record Ohlc(decimal Open, decimal High, decimal Low, decimal Close);
    private static Candle Aggregate(Timeframe frame, Candle[] candles) =>
        CandleAt(frame, candles[0].OpenTimeUtc, new(candles[0].Open, candles.Max(item => item.High),
            candles.Min(item => item.Low), candles[^1].Close));
    private static Candle CandleAt(Timeframe frame, DateTimeOffset open, Ohlc prices) =>
        new(Provider, Symbol, frame, open, open.AddMinutes(frame == Hour ? 60 : frame.Amount),
            prices.Open, prices.High, prices.Low, prices.Close, null);
    private static CandleSeries Series(Timeframe frame, IEnumerable<Candle> candles) => new(Provider, Symbol, frame, candles);
    private static DateTimeOffset At(int hour, int minute) =>
        new DateTimeOffset(Date.ToDateTime(new(hour, minute)), TimeSpan.FromHours(-5)).ToUniversalTime();
}
