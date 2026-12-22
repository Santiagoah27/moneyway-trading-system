using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Research.Statistics;
using static MoneyWay.Application.Research.Nasdaq.NasdaqResearchTradeStatus;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqV4EconomicsTests
{
    private static readonly ResearchSeriesIdentity Identity = new("dataset", "motor", "clock", "AuditedWindow", "A", "seal");

    private static V4EconomicDay Row(int day, decimal? r = null, NasdaqResearchTradeStatus? state = null)
    {
        var at = new DateTimeOffset(2025, 1, day, 14, 0, 0, TimeSpan.Zero);
        var status = state ?? (r < 0 ? StopLoss : TakeProfit);
        NasdaqResearchSimulationOutcome? o = r == null && state == null ? null :
            new("key", at, M5FvgDirection.Bullish, 1, 99, 103, status, "fixture", at.AddMinutes(1), 100,
                r == null ? null : at.AddMinutes(4), r + 100, r) { EntryEvidenceCloseUtc = at.AddMinutes(2) };
        return new(DateOnly.FromDateTime(at.Date), "packet", at.AddHours(4), NasdaqV4Window.AuditedWindow,
            NasdaqV4Objective.A, 1, 1, null, new(o == null ? null : at, o == null ? [] : ["key"], "fixture", o), true, []);
    }

    private static V4EconomicArm Arm(params V4EconomicDay[] rows) => NasdaqV4Economics.Arm(Identity, rows, []);

    [Fact]
    public void SettledDistributionUsesSessionAndPositionDenominatorsAndNeverCallsStressNet()
    {
        var a = Arm(Row(1, 1m), Row(2), Row(3, 3m), Row(4, -1m), Row(5, -1m), Row(6, 0), Row(7, 1m));
        Assert.Equal((3, 2, 1, 6), (a.Winners, a.Losers, a.Flat, a.Positions));
        Assert.Equal(6m / 7, a.Frequency);
        Assert.Equal(3m / 7, a.Metrics.Gross.SessionExpectancyR);
        Assert.Equal(0.5m, a.Metrics.Gross.OutcomeExpectancyR);
        Assert.Equal(0.5m, a.MedianR);
        Assert.Equal(5m / 3, a.AverageGainR);
        Assert.Equal(-1m, a.AverageLossR);
        Assert.Equal(2.5m, a.Metrics.Gross.ProfitFactor);
        Assert.Equal(2m, a.Metrics.Gross.MaximumDrawdownR);
        Assert.Equal((2, 2), (a.LongestWins, a.LongestLosses));
        Assert.Equal(0m, a.WithoutBestWinnerR);
        Assert.Equal(2.4m, a.Sensitivity[1].AdjustedSumR);
        Assert.Null(a.Metrics.Net);
        Assert.Equal(6, a.UndefinedScPositions);
        Assert.Equal("Inconclusive", a.GrossDiagnostic);
        Assert.Equal(3m, a.Directions.Single().GrossR);
        Assert.Equal("2025-01", a.Months.Single().Key);
    }

    [Fact]
    public void MissingIncompleteAmbiguousAndAbstainedRemainDifferent()
    {
        var missing = Row(1) with { Unavailable = "MissingM1" };
        var a = Arm(missing, Row(2, state: Incomplete), Row(3, state: Unresolved), Row(4));
        Assert.Equal((1, 1, 1, 1), (a.Metrics.DataUnavailable, a.Metrics.Incomplete,
            a.Metrics.Ambiguous, a.Metrics.ObservableNoTrade));
        Assert.Equal(1, a.Metrics.Gross.ObservableSessions);
        Assert.Equal(0m, a.Metrics.Gross.SessionExpectancyR);
        Assert.Null(a.Metrics.Gross.OutcomeExpectancyR);
        Assert.Null(a.Metrics.Gross.ProfitFactor);
        Assert.Null(a.MedianR);
        Assert.Null(a.Sensitivity[0].AdjustedMeanR);
        Assert.Null(Arm(missing).Frequency);
        Assert.Null(Arm(missing).Metrics.Gross.SessionExpectancyR);
        Assert.Null(Arm(Row(1, state: Incomplete)).Metrics.Gross.TotalR);
        Assert.Null(Arm(Row(1, 1m)).Metrics.Gross.ProfitFactor);
        Assert.Contains("InsufficientDesignPower", a.Planning[0].Insufficiencies);
    }

    [Fact]
    public void SamePositionIsPairedOnceAndUnknownPairsAreExcluded()
    {
        var a = Arm(Row(1, 1), Row(2), Row(3, state: Incomplete));
        var b = NasdaqV4Economics.Arm(Identity with { LaneId = "B" },
            new[] { Row(1, 1), Row(2, -1), Row(3) }.Select(d => d with { Objective = NasdaqV4Objective.B }).ToArray(), []);
        var pair = NasdaqV4Economics.Pair(a, b);
        Assert.Equal((2, 1, 1), (pair.ObservablePairs, pair.SamePosition, pair.RightOnly));
        Assert.Equal(0.5m, pair.MeanSessionDifferenceR);
        Assert.Throws<ArgumentException>(() => NasdaqV4Economics.Pair(a, Arm(Row(1, -1), Row(2), Row(3))));
        Assert.Throws<ArgumentException>(() => NasdaqV4Economics.Pair(a, Arm(Row(1, 1) with { Packet = "other" }, Row(2), Row(3))));
    }

    [Fact]
    public void DuplicateDateMixedArmOrFutureSettlementCannotEnterLedger()
    {
        var d = Row(1, 1);
        Assert.Throws<ArgumentException>(() => Arm(d, d));
        Assert.Throws<ArgumentException>(() => Arm(d with { Window = NasdaqV4Window.Research }));
        Assert.Throws<ArgumentException>(() => Arm(d with { Horizon = d.Slot.Reserved!.Value.AddMinutes(3) }));
        Assert.Throws<ArgumentException>(() => Arm(d with { Unavailable = "missing" }));
        Assert.Throws<ArgumentException>(() => NasdaqV4Economics.Measure("engine", "config", [d.Day], [d]));
    }

    [Fact]
    public void IdenticalPairedCalendarsUseCommonBlocksAndNoInferenceOnTinySamples()
    {
        var calendar = Enumerable.Range(1, 5).Select(i => Row(i, i == 1 ? 1 : -1)).ToArray();
        var result = NasdaqV4Economics.Measure("engine", "config", calendar.Select(r => r.Day).ToArray(),
            from r in calendar from w in Enum.GetValues<NasdaqV4Window>() from o in Enum.GetValues<NasdaqV4Objective>()
            select r with { Window = w, Objective = o });
        Assert.Single(result.Arms.Select(a => a.Uncertainty.Single().StartsSha256).Distinct());
        Assert.All(result.Arms, a => Assert.True(a.Uncertainty.Single().Gross.SessionExpectancy.Degenerate));
        Assert.All(result.Pairs, p => Assert.Equal(0m, p.MeanSessionDifferenceR));
        Assert.False(result.EconomicEvidenceSufficient);
        Assert.Null(result.CounterfactualEdgeObserved);
    }
}
