using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.UnitTests.Research.Nasdaq.NasdaqConditionalH1LifecycleProjectorV2Tests;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqConditionalH1TradeSimulationV2Tests
{
    private readonly NasdaqConditionalH1TradeSimulationV2 evaluator = new();

    [Theory]
    [InlineData(121, 100, NasdaqResearchTradeStatus.TakeProfit, 120, 15.0 / 11.0, "TargetOnlyInMinute")]
    [InlineData(108, 93, NasdaqResearchTradeStatus.StopLoss, 94, -1, "StopOnlyInMinute")]
    [InlineData(121, 93, NasdaqResearchTradeStatus.Unresolved, 0, 0, "BothLevelsSameMinuteOrderUnknown")]
    public void ActualPipelineReservesEntersAndResolvesUnderFrozenOhlcPolicy(int high, int low,
        NasdaqResearchTradeStatus status, int exit, double grossR, string reason)
    {
        var request = Scenario(entry: new(105, high, low, 106));
        var result = evaluator.Evaluate(request);
        var outcome = Assert.IsType<NasdaqResearchSimulationOutcome>(result.Outcome);

        Assert.True(result.SignalBracket!.BracketEligible);
        Assert.Equal(At(51), result.ReservedAtUtc);
        Assert.Equal(At(52), result.PreEntryLifecycle!.AsOfUtc);
        Assert.Equal(result.SignalBracket.Lifecycle.Realignment!.Id, outcome.RealignmentId);
        Assert.Equal(outcome.StopPivotId, result.SignalBracket.StopLoss!.Selected!.Id);
        Assert.Equal(At(52), outcome.EntryUtc);
        Assert.Equal(At(53), outcome.EntryEvidenceCloseUtc);
        Assert.Equal(105m, outcome.EntryPrice);
        Assert.Equal(11m, result.InitialRiskPoints);
        Assert.Equal(15m, result.RewardPoints);
        Assert.Equal(status, outcome.Status);
        Assert.Equal(reason, outcome.Reason);
        Assert.Equal(At(53), outcome.ExitEvidenceCloseUtc);
        Assert.Equal(exit == 0 ? null : (decimal?)exit, outcome.ExitPrice);
        if (status == NasdaqResearchTradeStatus.Unresolved)
            Assert.Null(outcome.GrossR);
        else
            Assert.Equal(grossR, (double)outcome.GrossR!.Value, 10);
        Assert.False(result.AuthenticatedTemporalAvailability);
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.False(result.OperationalSignal);
        Assert.False(result.ProspectiveExecutionEligible);
        Assert.Null(result.NetR);
    }

    [Fact]
    public void UnresolvedLifecycleCannotAttemptReservation()
    {
        var request = NasdaqConditionalH1BracketEligibilityTests.Bracket(edit: rows => rows[At(50)] = new(102, 121, 102, 121));
        var result = evaluator.Evaluate(request with { AsOfUtc = At(53) });

        Assert.Null(result.ReservedAtUtc);
        Assert.Null(result.Outcome);
        Assert.Equal("MaterialEventsAtSameCut", result.Lifecycle.Reason);
    }

    [Fact]
    public void InvalidatedLifecycleConsumesReservationAndNeverEntersOrReenters()
    {
        var request = Scenario(waiting: new(108, 120, 104, 109), afterEntry: rows =>
        {
            rows[At(53)] = new(106, 108, 102, 103);
            rows[At(54)] = new(103, 110, 103, 109);
        });

        var first = evaluator.Evaluate(request with { AsOfUtc = At(52) });
        var later = evaluator.Evaluate(request with { AsOfUtc = At(57) });
        Assert.True(first.SignalBracket!.BracketEligible);
        Assert.Equal(At(51), first.ReservedAtUtc);
        Assert.Equal(first.ReservedAtUtc, later.ReservedAtUtc);
        Assert.Equal(NasdaqConditionalLifecycleState.Invalidated, later.PreEntryLifecycle!.State);
        Assert.Equal("PreEntryLifecycle/ActiveTargetReached", first.Outcome!.Reason);
        Assert.Equal(first.Outcome.RealignmentId, later.Outcome!.RealignmentId);
        Assert.Equal(first.Outcome.Reason, later.Outcome.Reason);
        Assert.Null(later.Outcome.EntryUtc);
    }

    [Fact]
    public void OpeningOutsideFrozenBracketIsRejectedAndCannotUseALaterOpen()
    {
        var request = Scenario(entry: new(121, 122, 105, 106));
        var result = evaluator.Evaluate(request with { AsOfUtc = At(57) });

        Assert.Equal(At(51), result.ReservedAtUtc);
        Assert.Equal(NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation, result.PreEntryLifecycle!.State);
        Assert.Equal("ModeledOpenOutsideBracket", result.Outcome!.Reason);
        Assert.Null(result.Outcome.EntryUtc);
    }

    [Fact]
    public void MissingWaitingMinuteAndPostEntryGapRemainDistinct()
    {
        var request = Scenario() with { AsOfUtc = At(56) };
        var noWait = evaluator.Evaluate(request with { M1 = Without(request.M1, At(51)) });
        var noExit = evaluator.Evaluate(request with { M1 = Without(request.M1, At(53)) });

        Assert.Equal(At(51), noWait.ReservedAtUtc);
        Assert.Null(noWait.Outcome!.EntryUtc);
        Assert.Equal(NasdaqResearchTradeStatus.Incomplete, noWait.Outcome.Status);
        Assert.Equal("WaitingMinuteUnavailable", noWait.Outcome.Reason);
        Assert.Equal(At(52), noExit.Outcome!.EntryUtc);
        Assert.Equal(NasdaqResearchTradeStatus.Incomplete, noExit.Outcome.Status);
        Assert.Equal("MissingPostEntryMinute", noExit.Outcome.Reason);
        Assert.Null(noExit.Outcome.GrossR);
    }

    [Fact]
    public void CausalReplayIsDeterministicAndExcludesUnclosedEntryEvidence()
    {
        var request = Scenario(entry: new(105, 121, 93, 106));
        for (var minute = 50; minute <= 53; minute++)
        {
            var cut = At(minute);
            var full = request with { AsOfUtc = cut };
            var prefix = full with { H1 = Prefix(full.H1, cut), M5 = Prefix(full.M5, cut), M1 = Prefix(full.M1, cut) };
            var result = evaluator.Evaluate(full);
            Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(evaluator.Evaluate(prefix)));
            Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(evaluator.Evaluate(full)));
            if (minute < 51) Assert.Null(result.ReservedAtUtc);
            if (minute < 53) Assert.Null(result.Outcome?.EntryUtc);
        }
        Assert.Equal("EntryMinuteUnavailable", evaluator.Evaluate(request with { AsOfUtc = At(52) }).Outcome!.Reason);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void PreservesOctoberClockAbstentions(int offset)
    {
        const string packet = "6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b";
        var result = evaluator.Evaluate(Scenario() with { OctoberDevelopment = new(packet, offset) });
        Assert.Null(result.ReservedAtUtc);
        Assert.Null(result.Outcome);
        Assert.Equal("RequiredH1InventoryUnavailable_NoQuoteClosureWaiver", result.Lifecycle.Reason);
    }

    private static NasdaqConditionalLifecycleRequest Scenario(Ohlc? waiting = null, Ohlc? entry = null,
        Action<Dictionary<DateTimeOffset, Ohlc>>? afterEntry = null) =>
        NasdaqConditionalH1BracketEligibilityTests.Bracket(edit: rows =>
        {
            rows[At(51)] = waiting ?? new(108, 109, 104, 105);
            rows[At(52)] = entry ?? new(105, 110, 104, 106);
            afterEntry?.Invoke(rows);
        }) with { AsOfUtc = At(53) };

    private static CandleSeries Without(CandleSeries source, DateTimeOffset open) =>
        new(source.ProviderId, source.Symbol, source.Timeframe, source.Candles.Where(item => item.OpenTimeUtc != open));

    private static CandleSeries Prefix(CandleSeries source, DateTimeOffset cut) =>
        new(source.ProviderId, source.Symbol, source.Timeframe, source.Candles.TakeWhile(item => item.CloseTimeUtc <= cut));

    private static DateTimeOffset At(int minute) => new(2026, 10, 21, 13, minute, 0, TimeSpan.Zero);
}
