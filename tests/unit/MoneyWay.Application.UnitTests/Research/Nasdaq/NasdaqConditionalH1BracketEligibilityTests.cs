using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqConditionalH1BracketEligibilityTests
{
    private readonly NasdaqConditionalH1BracketEligibility evaluator = new();

    [Theory]
    [InlineData(false, 94, 120, "London/High", M5FvgDirection.Bullish)]
    [InlineData(true, 106, 80, "London/Low", M5FvgDirection.Bearish)]
    public void EvaluatesBothStructuralLevelsAtRealignment(bool sell, int stopPrice, int targetPrice,
        string targetIdSuffix, M5FvgDirection direction)
    {
        var request = Bracket(sell);
        var result = evaluator.Evaluate(request);

        Assert.True(result.BracketEligible, $"{result.Lifecycle.Reason}: {string.Join(", ", result.RejectionReasons)}");
        Assert.Equal(direction, result.Lifecycle.Direction);
        Assert.Equal(NasdaqBracketTargetAgreement.ExactMatch, result.TargetAgreement);
        Assert.Equal(NasdaqStructuralProtectionStatus.Valid, result.StopLoss!.Status);
        Assert.Equal((decimal)stopPrice, result.StopLoss.Selected!.Price);
        Assert.Equal(At(40), result.StopLoss.Selected.ExtremeOpenUtc);
        Assert.Equal(At(50), result.StopLoss.Selected.ConfirmedAtUtc);
        Assert.Equal("EXP-NQ-M5-SL-STRICT-1-1-V1", result.StopLoss.Selected.ProfileId);
        Assert.Equal((decimal)targetPrice, result.TakeProfit!.TargetPrice);
        Assert.EndsWith(targetIdSuffix, Assert.Single(result.TakeProfit.SelectedIds));
        Assert.Equal(request.AsOfUtc, result.StopLoss.Reference!.AsOfUtc);
        Assert.Equal(request.AsOfUtc, result.TakeProfit.AsOfUtc);
        Assert.Null(result.StopLoss.ModeledRiskPoints);
        Assert.Empty(result.RejectionReasons);
        Assert.Equal("EXP-NQ-CONDITIONAL-H1-BRACKET-ELIGIBILITY-V1", result.CandidateId);
        Assert.False(result.AuthenticatedTemporalAvailability);
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.False(result.OperationalSignal);
    }

    [Fact]
    public void MissingStopKeepsIndependentTargetDiagnostics()
    {
        var request = Bracket();
        var lifecycle = new NasdaqConditionalH1LifecycleProjectorV2().Project(request);
        var result = NasdaqConditionalH1BracketEligibility.Evaluate(lifecycle, request.H1,
            Prefix(request.M5, DateTimeOffset.MinValue));

        Assert.False(result.BracketEligible);
        Assert.Equal("ActiveProtectiveStopUnavailable", Assert.Single(result.RejectionReasons));
        Assert.Equal(NasdaqStructuralProtectionStatus.EvidenceUnavailable, result.StopLoss!.Status);
        Assert.NotNull(result.StopLoss.Reference);
        Assert.Equal(NasdaqBracketTargetAgreement.ExactMatch, result.TargetAgreement);
        Assert.Equal(120m, result.TakeProfit!.TargetPrice);
    }

    [Fact]
    public void ClosedAdverseM5InvalidatesStopWithoutSuppressingTarget()
    {
        var request = Bracket();
        var lifecycle = new NasdaqConditionalH1LifecycleProjectorV2().Project(request);
        var source = request.M5;
        // Isolate the bracket gate from IFVG cancellation while testing the stop evaluator.
        decimal[] lows = [100, 90, 100, 94, 100, 93];
        var bars = lows.Select((low, index) => new Candle(source.ProviderId, source.Symbol, source.Timeframe,
            At(20 + index * 5), At(25 + index * 5), 105, 106, low, index == 5 ? 93 : 105, null));
        var m5 = new CandleSeries(source.ProviderId, source.Symbol, source.Timeframe, bars);
        var result = NasdaqConditionalH1BracketEligibility.Evaluate(lifecycle, request.H1, m5);

        Assert.False(result.BracketEligible);
        Assert.Equal("FrozenPivotBreachedWithoutEligibleReplacement", Assert.Single(result.RejectionReasons));
        Assert.Equal(NasdaqStructuralProtectionStatus.Invalidated, result.StopLoss!.Status);
        Assert.Equal(94m, result.StopLoss.Reference!.Selected!.Pivot.Price);
        Assert.Equal(At(50), result.StopLoss.InvalidatingClose!.CloseTimeUtc);
        Assert.Null(result.StopLoss.Selected);
        Assert.Equal(NasdaqBracketTargetAgreement.ExactMatch, result.TargetAgreement);
    }

    [Fact]
    public void MissingTakeProfitKeepsIndependentStopDiagnostics()
    {
        var request = Bracket();
        var lifecycle = new NasdaqConditionalH1LifecycleProjectorV2().Project(request);
        var result = NasdaqConditionalH1BracketEligibility.Evaluate(lifecycle,
            Prefix(request.H1, DateTimeOffset.MinValue), request.M5);

        Assert.False(result.BracketEligible);
        Assert.Equal("TakeProfitUnavailable", Assert.Single(result.RejectionReasons));
        Assert.Equal(NasdaqBracketTargetAgreement.TakeProfitUnavailable, result.TargetAgreement);
        Assert.Equal(NasdaqStructuralProtectionStatus.Valid, result.StopLoss!.Status);
        Assert.Null(result.TakeProfit!.TargetPrice);
        Assert.Equal(StructuralTargetOutcome.ReferencesUnavailable, result.TakeProfit.Outcome);
    }

    [Theory]
    [InlineData(true, NasdaqBracketTargetAgreement.PriceMismatch)]
    [InlineData(false, NasdaqBracketTargetAgreement.SourceIdentityMismatch)]
    public void RequiresPriceAndExactSourceIdentity(bool changePrice, NasdaqBracketTargetAgreement expected)
    {
        var request = Bracket();
        var lifecycle = new NasdaqConditionalH1LifecycleProjectorV2().Project(request);
        var target = lifecycle.ActiveTarget!;
        var reference = Assert.Single(target.References);
        var changed = changePrice ? target with { Price = target.Price + 1 } :
            target with { References = [reference with { SourceCandles = [request.H1.Candles[^2]] }] };
        var result = NasdaqConditionalH1BracketEligibility.Evaluate(lifecycle with { ActiveTarget = changed }, request.H1, request.M5);

        Assert.False(result.BracketEligible);
        Assert.Equal(expected, result.TargetAgreement);
        Assert.Equal(expected.ToString(), Assert.Single(result.RejectionReasons));
        Assert.Equal(NasdaqStructuralProtectionStatus.Valid, result.StopLoss!.Status);
        Assert.Equal(120m, result.TakeProfit!.TargetPrice);
    }

    [Fact]
    public void TiedTargetsRequireEveryExactSourceIdentity()
    {
        var request = Bracket();
        var lifecycle = new NasdaqConditionalH1LifecycleProjectorV2().Project(request);
        var h1 = request.H1;
        var first = h1.Candles[0];
        var asiaHigh = new Candle(h1.ProviderId, h1.Symbol, h1.Timeframe, first.OpenTimeUtc, first.CloseTimeUtc,
            first.Open, 120m, first.Low, first.Close, first.Volume);

        var revised = new CandleSeries(h1.ProviderId, h1.Symbol, h1.Timeframe, h1.Candles.Skip(1).Prepend(asiaHigh));
        var rejected = NasdaqConditionalH1BracketEligibility.Evaluate(lifecycle, revised, request.M5);

        Assert.Single(lifecycle.ActiveTarget!.References);
        Assert.Equal(2, rejected.TakeProfit!.SelectedIds.Count);
        Assert.Equal(lifecycle.ActiveTarget.Price, rejected.TakeProfit.TargetPrice);
        Assert.False(rejected.BracketEligible);
        Assert.Equal("SourceIdentityMismatch", Assert.Single(rejected.RejectionReasons));
        Assert.Equal("TargetReachedBeforeSelection", evaluator.Evaluate(request with { H1 = revised }).Lifecycle.Reason);
    }

    [Fact]
    public void CausalCutAndRepeatReplayAreInvariantToFutureCandles()
    {
        var request = Bracket();
        var early = evaluator.Evaluate(request with { AsOfUtc = request.AsOfUtc.AddMinutes(-1) });
        Assert.Equal(NasdaqConditionalLifecycleState.WaitingForM1Realignment, early.Lifecycle.State);
        Assert.Equal("LifecycleNotEligible", Assert.Single(early.RejectionReasons));
        Assert.Null(early.StopLoss);
        Assert.Null(early.TakeProfit);

        var actual = evaluator.Evaluate(request);
        var atCut = evaluator.Evaluate(request with
        {
            H1 = Prefix(request.H1, request.AsOfUtc), M5 = Prefix(request.M5, request.AsOfUtc),
            M1 = Prefix(request.M1, request.AsOfUtc)
        });
        Assert.True(actual.BracketEligible);
        Assert.Equal(JsonSerializer.Serialize(atCut), JsonSerializer.Serialize(actual));
        Assert.Equal(JsonSerializer.Serialize(actual), JsonSerializer.Serialize(evaluator.Evaluate(request)));

        var later = evaluator.Evaluate(request with { AsOfUtc = request.AsOfUtc.AddMinutes(1) });
        Assert.Equal("ExactLifecycleRealignmentUnavailable", Assert.Single(later.RejectionReasons));
        Assert.Null(later.StopLoss);
        Assert.Null(later.TakeProfit);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void PreservesTheOctoberClockAbstentions(int offset)
    {
        const string packet = "6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b";
        var result = evaluator.Evaluate(Bracket() with { OctoberDevelopment = new(packet, offset) });

        Assert.False(result.BracketEligible);
        Assert.Equal("LifecycleNotEligible", Assert.Single(result.RejectionReasons));
        Assert.Equal("RequiredH1InventoryUnavailable_NoQuoteClosureWaiver", result.Lifecycle.Reason);
        Assert.Equal(NasdaqBracketTargetAgreement.NotAssessed, result.TargetAgreement);
    }

    internal static NasdaqConditionalLifecycleRequest Bracket(bool sell = false,
        Action<Dictionary<DateTimeOffset, NasdaqConditionalH1LifecycleProjectorV2Tests.Ohlc>>? edit = null) =>
        NasdaqConditionalH1LifecycleProjectorV2Tests.Fixture(sell, edit: rows =>
        {
            rows[At(40)] = new(104, 105, 94, 102);
            for (var minute = 41; minute < 50; minute++)
                rows[At(minute)] = new(102, 102, 102, 102);
            rows[At(50)] = new(102, 108, 102, 108);
            edit?.Invoke(rows);
        }) with { AsOfUtc = At(51) };

    private static CandleSeries Prefix(CandleSeries series, DateTimeOffset cut) =>
        new(series.ProviderId, series.Symbol, series.Timeframe, series.Candles.TakeWhile(c => c.CloseTimeUtc <= cut));

    private static DateTimeOffset At(int minute) => new(2026, 10, 21, 13, minute, 0, TimeSpan.Zero);
}
