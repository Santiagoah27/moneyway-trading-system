using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqConditionalH1LifecycleProjectorTests
{
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");
    private static readonly Timeframe H1 = new(1, TimeframeUnit.Hour);
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly DateOnly Day = new(2026, 10, 21);
    private const string OctoberPacket = "6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b";

    [Fact]
    public void ExistingEvaluatorsProduceIfvgAndPullbackRangeReclaim()
    {
        var projection = Project(Fixture(), At(8, 42));
        Assert.Equal(NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation, projection.State);
        Assert.Equal(At(8, 35), projection.InitiatingTake!.AvailableAtUtc);
        Assert.Equal(M5FvgDirection.Bullish, projection.Direction);
        Assert.Equal(120m, projection.ActiveTarget!.Price);
        Assert.Equal("LH", Assert.Single(projection.ActiveTarget.References).Category);
        Assert.Equal(At(8, 35), projection.ActiveTarget.SelectedAtUtc);
        Assert.Equal(M5ConfirmationKind.IFVG, projection.Trigger!.Kind);
        Assert.Equal(At(8, 40), projection.Trigger.Candle.CloseTimeUtc);
        Assert.Equal(100m, projection.Trigger.Origin!.LowerBoundary);
        Assert.Equal(102m, projection.Trigger.Origin.UpperBoundary);
        Assert.Equal(At(8, 41), projection.Realignment!.ObservedAtUtc);
        Assert.Equal(At(8, 42), projection.Realignment.ConfirmedAtUtc);
        Assert.Contains("/PullbackRangeReclaim/", projection.Realignment.Id);
        Assert.False(projection.CanonicalAdmissionPermitted);
        Assert.False(projection.OperationalSignal);
        Assert.False(projection.AuthenticatedTemporalAvailability);
    }

    [Fact]
    public void LiteralReportedFixtureProducesSimultaneousScAndIfvg()
    {
        var projection = Project(Fixture(literalReportedFvg: true), At(8, 42));
        Assert.Equal("AmbiguousFirstTrigger", projection.Reason);
        Assert.Equal(At(8, 40), projection.Transitions[^1].AtUtc);
        Assert.Contains(projection.Transitions[^1].EvidenceIds!, id => id.StartsWith("SC/", StringComparison.Ordinal));
        Assert.Contains(projection.Transitions[^1].EvidenceIds!, id => id.StartsWith("IFVG/", StringComparison.Ordinal));
        Assert.Null(projection.Realignment);
    }

    [Fact]
    public void FirstActiveTargetContactCancelsBeforeLaterReclaimAndNeverRevives()
    {
        var fixture = Fixture(edit =>
        {
            edit[At(8, 40)] = Prices(104, 120, 101, 102);
            edit[At(8, 41)] = Prices(102, 122, 102, 121);
        });
        var atContact = Project(fixture, At(8, 41));
        var later = Project(fixture, At(10, 0));
        Assert.Equal(NasdaqConditionalLifecycleState.Invalidated, atContact.State);
        Assert.Equal("ActiveTargetReached", atContact.Reason);
        Assert.Equal(At(8, 41), atContact.Transitions[^1].AtUtc);
        Assert.Equal(JsonSerializer.Serialize(atContact.Transitions), JsonSerializer.Serialize(later.Transitions));
        Assert.Null(later.Realignment);
        Assert.IsType<NasdaqConditionalLifecycleTrigger>(later.Trigger);
    }

    [Fact]
    public void MultipleReferencesAtFirstM5AbstainEvenWhenTheySharePrice()
    {
        var fixture = Fixture(edit => edit[At(7, 0)] = Prices(101, 120, 90, 101));
        var actual = Project(fixture, At(8, 43));
        Assert.Equal("MultipleReferencesAtFirstTake", actual.Reason);
        Assert.Equal(At(8, 35), actual.Transitions[^1].AtUtc);
        Assert.Equal(2, actual.Transitions[^1].EvidenceIds!.Count);
        Assert.Null(actual.InitiatingTake);
        Assert.Null(actual.Direction);
    }

    [Fact]
    public void EqualPriceTargetsKeepBothIdentitiesAndBothCoverageOrigins()
    {
        var fixture = Fixture(asiaHigh: 120);
        var actual = Project(fixture, At(8, 42));
        Assert.Equal("TargetReachedBeforeSelection", actual.Reason);
        Assert.Null(actual.ActiveTarget);
        var hit = actual.Transitions[^1];
        Assert.Equal(At(7, 0), hit.Candle!.OpenTimeUtc);
        Assert.Equal(["AH", "LH"], actual.Inventory.Where(item => hit.EvidenceIds!.Contains(item.Id))
            .Select(item => item.Category).Order().ToArray());
    }

    [Fact]
    public void CompatibleRepeatPreservesAnchorWhileFartherWickAbstains()
    {
        var repeat = Project(Fixture(edit => edit[At(8, 35)] = Prices(97, 106, 89, 104)), At(8, 42));
        Assert.Contains(repeat.Transitions, entry => entry.Reason == "CompatibleSameSideRepeat");
        Assert.Equal(At(8, 35), repeat.InitiatingTake!.AvailableAtUtc);
        Assert.Equal(NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation, repeat.State);

        var extended = Project(Fixture(edit =>
        {
            edit[At(8, 35)] = Prices(97, 100, 88, 98);
            for (var time = At(8, 36); time < At(8, 40); time = time.AddMinutes(1))
                edit[time] = Prices(98, 98, 98, 98);
        }), At(8, 42));
        Assert.Equal("UnresolvedSameSideAnchorReplacement", extended.Reason);
        Assert.Equal(At(8, 40), extended.Transitions[^1].AtUtc);
        Assert.Equal(At(8, 35), extended.InitiatingTake!.AvailableAtUtc);
    }

    [Fact]
    public void ExtensionAndTriggerAtTheSameM5CloseAbstain()
    {
        var actual = Project(Fixture(edit => edit[At(8, 35)] = Prices(97, 106, 88, 104)), At(8, 42));
        Assert.Equal("MaterialEventsAtSameCut", actual.Reason);
        Assert.Equal(At(8, 40), actual.Transitions[^1].AtUtc);
        Assert.Null(actual.Trigger);
    }

    [Fact]
    public void ExistingIfvgInvalidationTerminatesTheSequence()
    {
        var fixture = Fixture(edit =>
        {
            for (var time = At(8, 41); time < At(8, 45); time = time.AddMinutes(1))
                edit[time] = Prices(102, 105, 98, 99);
        });
        var actual = Project(fixture, At(8, 47));
        Assert.Equal("TriggerContextInvalidated", actual.Reason);
        Assert.Equal(At(8, 45), actual.Transitions[^1].AtUtc);
        Assert.Null(actual.Realignment);
    }

    [Fact]
    public void OppositeTakeOccursOnAClosedPostSelectionMinute()
    {
        var actual = Project(Fixture(edit =>
        {
            for (var time = At(2, 0); time < At(8, 0); time = time.AddMinutes(1))
                edit[time] = Prices(94, 100, 93, 94);
            edit[At(7, 0)] = Prices(94, 100, 85, 94);
            edit[At(8, 30)] = Prices(98, 100, 89, 100);
            for (var time = At(8, 31); time < At(8, 35); time = time.AddMinutes(1))
                edit[time] = Prices(100, 100, 100, 100);
        }), At(8, 39));
        Assert.Equal(NasdaqConditionalLifecycleState.Invalidated, actual.State);
        Assert.Equal(At(8, 36), actual.Transitions[^1].AtUtc);
        Assert.Equal("OppositeTakeObserved", actual.Reason);
        Assert.Equal(130m, actual.ActiveTarget!.Price);
        Assert.Null(actual.Trigger);
    }

    [Fact]
    public void StrictOppositeTakeIdentitiesAreRetainedAlongsideTargetContact()
    {
        var actual = Project(Fixture(edit => edit[At(8, 36)] = Prices(104, 131, 96, 104)), At(8, 39));
        Assert.Equal(NasdaqConditionalLifecycleState.Invalidated, actual.State);
        Assert.Equal("ActiveTargetReached", actual.Reason);
        Assert.Contains(actual.Inventory.Single(item => item.Category == "AH").Id, actual.Transitions[^1].EvidenceIds!);
    }

    [Fact]
    public void FormationDoesNotConsumeTargetButPriorContactBlocksItsSelection()
    {
        Assert.Equal(120m, Project(Fixture(), At(8, 35)).ActiveTarget!.Price);
        var actual = Project(Fixture(edit => edit[At(8, 7)] = Prices(105, 120, 104, 105)), At(8, 35));
        Assert.Equal("TargetReachedBeforeSelection", actual.Reason);
        Assert.Equal(At(8, 35), actual.Transitions[^1].AtUtc);
        Assert.Equal(At(8, 7), actual.Transitions[^1].Candle!.OpenTimeUtc);
        Assert.Null(actual.ActiveTarget);
    }

    [Fact]
    public void ContactAndReclaimInTheSameMinuteAbstain()
    {
        var fixture = Fixture(edit => edit[At(8, 41)] = Prices(102, 120, 102, 106));
        var actual = Project(fixture, At(8, 42));
        Assert.Equal("MaterialEventsAtSameCut", actual.Reason);
        Assert.Null(actual.Realignment);
    }

    [Fact]
    public void MissingOrConflictingClosedCoverageFailsAtItsFirstObservableCut()
    {
        var fixture = Fixture();
        var gap = fixture with { M1 = Series(M1, fixture.M1.Candles.Where(candle => candle.OpenTimeUtc != At(8, 41))) };
        Assert.Equal("RequiredM1CoverageUnavailable", Project(gap, At(8, 42)).Reason);
        Assert.Equal(JsonSerializer.Serialize(Project(fixture, At(8, 41))), JsonSerializer.Serialize(Project(gap, At(8, 41))));
        var conflict = fixture with
        {
            M5 = Series(M5, fixture.M5.Candles.Select(candle => candle.OpenTimeUtc == At(8, 35)
                ? CandleAt(M5, candle.OpenTimeUtc, Prices(97, 140, 96, 104)) : candle))
        };
        Assert.Equal("InconsistentM1M5Ohlc", Project(conflict, At(8, 40)).Reason);
        var missingM5 = fixture with { M5 = Series(M5, fixture.M5.Candles.Where(candle => candle.OpenTimeUtc != At(8, 35))) };
        Assert.Equal("RequiredM5CoverageUnavailable", Project(missingM5, At(8, 40)).Reason);
    }

    [Fact]
    public void PreparationAndExclusiveEndRequireTheirOwnCuts()
    {
        var fixture = Fixture();
        Assert.Equal(NasdaqConditionalLifecycleState.Uninitialized, Project(fixture, At(7, 59)).State);
        Assert.Equal(NasdaqConditionalLifecycleState.Prepared, Project(fixture, At(8, 0)).State);
        Assert.Equal(NasdaqConditionalLifecycleState.WaitingForLiquidityTake, Project(fixture, At(8, 30)).State);
        var late = Fixture(edit =>
        {
            for (var time = At(8, 10); time < At(8, 45); time = time.AddMinutes(1))
                edit[time.AddMinutes(170)] = edit[time];
            for (var time = At(8, 10); time < At(8, 45); time = time.AddMinutes(1))
                edit[time] = Prices(105, 106, 104, 105);
        });
        var end = Project(late, At(11, 30));
        Assert.Equal(NasdaqConditionalLifecycleState.SessionTerminated, end.State);
        Assert.Null(end.Realignment);
        Assert.All(end.Transitions, transition => Assert.NotEqual(NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation, transition.State));
    }

    [Fact]
    public void IdenticalPrefixesRetainTheSameStateAndEvidence()
    {
        var fixture = Fixture();
        for (var time = At(8, 34); time <= At(8, 43); time = time.AddMinutes(1))
        {
            var clipped = fixture with
            {
                M1 = Series(M1, fixture.M1.Candles.Where(candle => candle.CloseTimeUtc <= time)),
                M5 = Series(M5, fixture.M5.Candles.Where(candle => candle.CloseTimeUtc <= time))
            };
            Assert.Equal(JsonSerializer.Serialize(Project(clipped, time)), JsonSerializer.Serialize(Project(fixture, time)));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void IncompleteOctoberInterpretationsCannotBeReplaced(int offset)
    {
        var actual = Project(Fixture() with { OctoberDevelopment = new(OctoberPacket, offset) }, At(8, 42));
        Assert.Equal("RequiredH1InventoryUnavailable_NoQuoteClosureWaiver", actual.Reason);
        Assert.Null(actual.InitiatingTake);
    }

    private static NasdaqConditionalLifecycleProjection Project(NasdaqConditionalLifecycleRequest request, DateTimeOffset at) =>
        new NasdaqConditionalH1LifecycleProjector().Project(request with { AsOfUtc = at });

    private static NasdaqConditionalLifecycleRequest Fixture(Action<Dictionary<DateTimeOffset, Ohlc>>? vary = null,
        decimal asiaHigh = 130m, bool literalReportedFvg = false)
    {
        var rows = Enumerable.Range(0, 580).ToDictionary(i => At(2, 0).AddMinutes(i), _ => Prices(105, 106, 104, 105));
        rows[At(7, 0)] = Prices(101, 120, 85, 101);
        var formation = At(8, literalReportedFvg ? 15 : 10);
        SetFive(formation, Prices(105, 107, 102, 104));
        SetFive(formation.AddMinutes(5), Prices(104, 105, 95, 98));
        SetFive(formation.AddMinutes(10), Prices(98, 100, 96, 98));
        if (!literalReportedFvg)
            SetFive(At(8, 25), Prices(98, 106, 96, 98));
        SetFive(At(8, 30), Prices(98, 100, 89, 97));
        SetFive(At(8, 35), Prices(97, 106, 96, 104));
        rows[At(8, 40)] = Prices(104, 105, 101, 102);
        rows[At(8, 41)] = Prices(102, 107, 102, 106);
        vary?.Invoke(rows);
        var minutes = rows.OrderBy(row => row.Key).Select(row => CandleAt(M1, row.Key, row.Value)).ToArray();
        var hours = Enumerable.Range(0, 9).Select(i => CandleAt(H1, At(17, 0).AddDays(-1).AddHours(i),
            i == 0 ? Prices(105, asiaHigh, 90, 105) : Prices(105, 106, 104, 105)))
            .Concat(minutes.Take(360).Chunk(60).Select(candles => Aggregate(H1, candles)));
        return new(Day, At(8, 42), Series(H1, hours), Series(M5, minutes.Chunk(5).Select(candles => Aggregate(M5, candles))),
            Series(M1, minutes), "Synthetic coherent OHLC");

        void SetFive(DateTimeOffset open, Ohlc prices)
        {
            rows[open] = prices;
            for (var i = 1; i < 5; i++)
                rows[open.AddMinutes(i)] = Prices(prices.Close, prices.Close, prices.Close, prices.Close);
        }
    }

    private sealed record Ohlc(decimal Open, decimal High, decimal Low, decimal Close);
    private static Ohlc Prices(decimal open, decimal high, decimal low, decimal close) => new(open, high, low, close);
    private static Candle CandleAt(Timeframe timeframe, DateTimeOffset open, Ohlc p) =>
        new(Provider, Symbol, timeframe, open, open.AddMinutes(timeframe.Unit == TimeframeUnit.Hour ? 60 : timeframe.Amount),
            p.Open, p.High, p.Low, p.Close, null);
    private static Candle Aggregate(Timeframe timeframe, Candle[] from) =>
        CandleAt(timeframe, from[0].OpenTimeUtc, Prices(from[0].Open, from.Max(c => c.High), from.Min(c => c.Low), from[^1].Close));
    private static CandleSeries Series(Timeframe timeframe, IEnumerable<Candle> rows) => new(Provider, Symbol, timeframe, rows);
    private static DateTimeOffset At(int hour, int minute) =>
        new DateTimeOffset(Day.ToDateTime(new(hour, minute)), TimeSpan.FromHours(-5)).ToUniversalTime();
}
