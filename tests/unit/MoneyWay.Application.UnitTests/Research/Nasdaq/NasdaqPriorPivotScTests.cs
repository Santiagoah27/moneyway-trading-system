using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqPriorPivotScTests
{
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");
    private static readonly Timeframe H1 = new(1, TimeframeUnit.Hour);
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly DateTimeOffset Prep = new(2026, 6, 23, 13, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(false, "LL", "High")]
    [InlineData(true, "LH", "Low")]
    public void FrozenPriorPivotIsSelectedAndBreakIsObservedWithoutHumanInput(bool mirror, string level, string side)
    {
        var report = Run(Bars(mirror), 40, mirror);
        var result = Find(report, level);
        Assert.Equal(NasdaqPivotScOutcome.Confirmed, result.Outcome);
        var reference = Assert.IsType<ContextualStructuralSelection>(result.Reference);
        Assert.Equal(side, reference.Side);
        Assert.Equal(Prep.AddMinutes(15), reference.AvailableAtUtc);
        Assert.Equal(Prep.AddMinutes(30), reference.SelectedAtUtc);
        Assert.Equal(Prep.AddMinutes(40), result.Comparison!.AsOfUtc);
        Assert.Equal(TimeSpan.FromMinutes(5), result.PivotConfirmationLatency);
        Assert.Equal(3, result.PivotWindow.Count);
        Assert.Single(result.CompetingSweepReferenceIds);
        Assert.Equal(NasdaqPivotScOutcome.NoConfirmedPivot, Find(report, level, 3).Outcome);
        Assert.False(report.CanonicalAdmissionPermitted);
        Assert.False(report.AuthenticatedTemporalAvailability);
        Assert.False(report.OperationalSignal);
    }

    [Fact]
    public void StaleAndSameCloseEvidenceAbstainWithoutCreditingLaterContinuation()
    {
        var bars = Bars();
        var stale = bars.ToArray();
        stale[5] = Bar(25, 120, 100, 117);
        Assert.Equal(NasdaqPivotScOutcome.StalePivot, Find(Run(stale, 40)).Outcome);
        var same = bars.ToArray();
        same[6] = Bar(30, 121, 89, 117);
        var result = Find(Run(same, 40));
        Assert.Equal(NasdaqPivotScOutcome.SameSweepCloseUnresolved, result.Outcome);
        Assert.Equal(Prep.AddMinutes(35), result.Comparison!.AsOfUtc);
    }

    [Fact]
    public void GapsAndWickOnlyBodiesDoNotProveAFirstBreak()
    {
        var bars = Bars();
        var preGap = Find(Run(bars.Where((_, index) => index != 3), 45));
        Assert.Equal(NasdaqPivotScOutcome.MissingPreSweepCoverage, preGap.Outcome);
        Assert.Equal(Prep.AddMinutes(15), preGap.FirstMissingOpenUtc);
        var postGap = Find(Run(bars.Where((_, index) => index != 7), 45));
        Assert.Equal(NasdaqPivotScOutcome.MissingPostSweepCoverage, postGap.Outcome);
        Assert.Equal(Prep.AddMinutes(35), postGap.FirstMissingOpenUtc);

        bars[7] = Bar(35, 125, 100, 116);
        var equal = Find(Run(bars, 40));
        Assert.Equal(NasdaqPivotScOutcome.NoBreakByCutoff, equal.Outcome);
        Assert.NotNull(equal.Reference);
    }

    [Fact]
    public void EqualNeighborIsNotAConfirmedPivotAndOutsideBarCanBeUsedOnEitherSide()
    {
        var bars = Bars();
        bars[2] = Bar(10, 116, 100, 106);
        var tied = Find(Run(bars, 40));
        Assert.Equal(NasdaqPivotScOutcome.NoConfirmedPivot, tied.Outcome);
        bars = Bars();
        bars[1] = Bar(5, 116, 97, 106);
        Assert.Equal(NasdaqPivotScOutcome.Confirmed, Find(Run(bars, 40)).Outcome);
    }

    [Fact]
    public void EntireReportAtFixedCutoffIgnoresOpenBarsAndFutureSuffix()
    {
        var bars = Bars();
        var prefix = Run(bars.Take(7), 37);
        var suffix = Run(bars, 37);
        Assert.Equal(JsonSerializer.Serialize(prefix), JsonSerializer.Serialize(suffix));
        bars[7] = Bar(35, 500, 80, 400);
        bars[8] = Bar(40, 750, 70, 740);
        Assert.Equal(JsonSerializer.Serialize(prefix), JsonSerializer.Serialize(Run(bars, 37)));
        Assert.Equal(NasdaqPivotScOutcome.NoBreakByCutoff, Find(prefix).Outcome);
    }

    private static NasdaqPivotScObservation Find(NasdaqPivotScResearchReport report, string level = "LL", int bars = 1) =>
        report.Arms.Single(arm => arm.LeftBars == bars).Observations.Single(candidate =>
            candidate.Sweep.LiquidityReference.Category == level
            && candidate.Sweep.PolicyId == CompareContextualSwingScUseCase.EventPolicyId("E2"));

    private static NasdaqPivotScResearchReport Run(IEnumerable<Candle> bars, int minutes, bool mirror = false)
    {
        var hour = Enumerable.Range(-15, 15).Select(h => Candle(H1, Prep.AddHours(h), TimeSpan.FromHours(1),
            h < -6 ? 125 : 129, h < -6 ? 95 : 90, 106, mirror));
        return new CompareNasdaqPriorPivotScUseCase().Execute("synthetic", Series(H1, hour), Series(M5, bars),
            Series(M1, []), DateOnly.FromDateTime(Prep.Date), Prep, Prep.AddMinutes(minutes), M5ResearchDataOrigin.Synthetic,
            "synthetic fixture");
    }

    private static Candle[] Bars(bool mirror = false) =>
    [
        Bar(0, 110, 100, 106, mirror),
        Bar(5, 116, 100, 106, mirror),
        Bar(10, 112, 100, 106, mirror),
        Bar(15, 111, 100, 106, mirror),
        Bar(20, 110, 100, 106, mirror),
        Bar(25, 109, 100, 106, mirror),
        Bar(30, 113, 89, 106, mirror),
        Bar(35, 121, 100, 117, mirror),
        Bar(40, 122, 100, 120, mirror),
    ];

    private static Candle Bar(int minute, decimal high, decimal low, decimal close, bool mirror = false) =>
        Candle(M5, Prep.AddMinutes(minute), TimeSpan.FromMinutes(5), high, low, close, mirror);

    private static Candle Candle(Timeframe timeframe, DateTimeOffset open, TimeSpan duration,
        decimal high, decimal low, decimal close, bool mirror) => mirror
        ? new(Provider, Symbol, timeframe, open, open + duration, 104, 210 - low, 210 - high, 210 - close, null)
        : new(Provider, Symbol, timeframe, open, open + duration, 106, high, low, close, null);

    private static CandleSeries Series(Timeframe timeframe, IEnumerable<Candle> candles) => new(Provider, Symbol, timeframe, candles);
}
