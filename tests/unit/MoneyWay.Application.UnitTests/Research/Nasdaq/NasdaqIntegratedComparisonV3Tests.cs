using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using Engine = MoneyWay.Application.Research.Nasdaq.NasdaqIntegratedComparisonV3;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqIntegratedComparisonV3Tests
{
    private static readonly DateTimeOffset End = new(2026, 10, 7, 13, 0, 0, TimeSpan.Zero);
    private static NasdaqH4Source Bar(int i, int open, int high, int low, int close, bool sell = false)
    {
        if (sell) (open, high, low, close) = (30 - open, 30 - low, 30 - high, 30 - close);
        var time = End.AddHours((i - 10) * 4);
        var candle = new Candle(new("oanda-global-markets-mt5-demo"), new("US100"),
            new(4, TimeframeUnit.Hour), time, time.AddHours(4), open, high, low, close, null);
        return new(time.AddHours(3).ToUnixTimeSeconds(), new(candle, candle.CloseTimeUtc, $"row/{i}"));
    }

    private static NasdaqH4Source[] Pattern(bool sell = false, int test = 10) =>
    [
        Bar(0, 9, 11, 8, 9, sell), Bar(1, 9, 11, 8, 9, sell),
        Bar(2, 12, 15, 9, 13, sell), Bar(3, 12, 13, 7, 10, sell),
        Bar(4, 10, 11, 6, 10, sell), Bar(5, 10, 12, 5, 11, sell),
        Bar(6, 11, 12, 8, 12, sell), Bar(7, 12, 17, 8, 16, sell),
        Bar(8, 12, 13, 4, test, sell), Bar(9, 12, 13, 6, 12, sell)
    ];

    private static NasdaqH4DirectionReport Episode(IEnumerable<NasdaqH4Source> rows) =>
        NasdaqH4DirectionalCompatibility.EvaluateCore(End, H4ClockBasis.DevelopmentNominalPlusThree,
            rows, "fixture", null, false, End.AddHours(-40));

    private static IntegratedH4Cut Cut(IEnumerable<NasdaqH4Source> rows, DateTimeOffset? visible = null) =>
        Engine.Observe("synthetic", new(2026, 10, 7), End, Episode(rows),
            new(H4ResearchDirection.Buy, visible ?? End, "test"));

    [Theory]
    [InlineData(H4Compatibility.DirectionSupported, IntegratedH4Decision.Passed)]
    [InlineData(H4Compatibility.DirectionContradicted, IntegratedH4Decision.Contrary)]
    [InlineData(H4Compatibility.DirectionIndeterminate, IntegratedH4Decision.Indeterminate)]
    [InlineData(H4Compatibility.ConflictingEvidence, IntegratedH4Decision.Conflict)]
    [InlineData(H4Compatibility.InsufficientCoverage, IntegratedH4Decision.MissingCoverage)]
    [InlineData(H4Compatibility.InsufficientSpecification, IntegratedH4Decision.NoVisibleProbe)]
    public void OnlyExplicitSupportCanPass(H4Compatibility state, IntegratedH4Decision expected)
    {
        var cut = new IntegratedH4Cut(End, End, End, H4Compatibility.DirectionSupported, state, [], [], null);
        Assert.Equal(expected, Engine.Decide(cut));
        if (state is H4Compatibility.DirectionSupported or H4Compatibility.DirectionContradicted)
            Assert.Equal(IntegratedH4Decision.OppositeAlternative, Engine.Decide(cut with { OppositeAlternatives = [1] }));
    }

    [Fact]
    public void ClosedEvidenceIsRequiredAndAChangedSuffixCannotChangeTheCross()
    {
        var rows = Pattern();
        var exact = Cut(rows);
        Assert.Equal(IntegratedH4Decision.Passed, Engine.Decide(exact));
        Assert.Equal(IntegratedH4Decision.Contrary, Engine.Decide(Cut(Pattern(true))));
        Assert.Equal(IntegratedH4Decision.NoVisibleProbe, Engine.Decide(Cut(rows, End.AddTicks(1))));
        Assert.Equal(IntegratedH4Decision.Indeterminate, Engine.Decide(Cut(Pattern(test: 9))));
        Assert.Equal(JsonSerializer.Serialize(exact),
            JsonSerializer.Serialize(Cut(rows.Reverse().Append(Bar(10, 10, 12, 1, 1)))));
        rows[9] = rows[9] with { Observation = rows[9].Observation with { AvailableAtUtc = End.AddTicks(1) } };
        Assert.Equal(IntegratedH4Decision.MissingCoverage, Engine.Decide(Cut(rows)));
        Assert.Throws<ArgumentException>(() => Engine.Observe("synthetic", new(2026, 10, 7),
            End.AddTicks(1), Episode(rows), null));
    }

    [Fact]
    public void OnlyUnresolvedAndUnbrokenOppositeRoutesVeto()
    {
        var h = NasdaqH4CausalStructuralTurnMembership.Evaluate("synthetic", new(2026, 10, 7), Episode(Pattern()), End);
        var t = h.Turns.First(x => x.Live);
        var alternative = t with { Direction = H4ResearchDirection.Sell, Membership = H4Membership.Multiple };
        H4ResearchDirection[] buy = [H4ResearchDirection.Buy];
        Assert.Equal(new[] { t.Link }, Engine.Alternatives(buy, [t, alternative]));
        Assert.Empty(Engine.Alternatives(buy, [alternative with { Routes = [t.Routes[0] with { BodyLoss = 8 }] }]));
        Assert.Empty(Engine.Alternatives(buy, [alternative with { Routes = [] }]));
    }

    [Fact]
    public void DownstreamTerminalsRemainFrozenAndBlockedLanesCannotReenter()
    {
        var cut = Cut(Pattern());
        var pass = new IntegratedH4Gate("one", H4ResearchDirection.Buy, cut, Engine.Decide(cut));
        var blocked = pass with { Key = "two", Decision = IntegratedH4Decision.Conflict };
        var terminal = new IntegratedExperimentLane("one", new("NoTarget"), null, null,
            null, null, null, "ActiveTargetReached");
        var b = new IntegratedExperimentResult(NasdaqIntegratedArm.B, [terminal, terminal with { Key = "two" }], null);
        var before = JsonSerializer.Serialize(b);
        var c = Engine.Select(b, [pass, blocked], [], End);
        Assert.Same(terminal, Assert.Single(c.Lanes));
        Assert.Null(c.Simulation);
        Assert.Equal(before, JsonSerializer.Serialize(b));
        Assert.Throws<ArgumentException>(() => Engine.Select(b, [pass], [], End));
        Assert.Throws<ArgumentException>(() => Engine.Select(b, [pass, pass], [], End));
    }

    private static NasdaqResearchSimulationOutcome Trade(int day, decimal? gross)
    {
        var at = End.AddDays(day);
        return new($"setup/{day}", at, M5FvgDirection.Bullish, 1, 5, 20,
            gross == null ? NasdaqResearchTradeStatus.Incomplete : gross < 0 ? NasdaqResearchTradeStatus.StopLoss :
            NasdaqResearchTradeStatus.TakeProfit, "fixture", at.AddMinutes(1), 10,
            gross == null ? null : at.AddMinutes(3), null, gross);
    }

    [Fact]
    public void NoReentryAfterARejectedReservationAndNoFictitiousProfit()
    {
        var first = Trade(0, null) with { EntryUtc = null, Status = NasdaqResearchTradeStatus.Rejected };
        var late = Trade(1, 2);
        var reservation = NasdaqResearchTradeSimulation.SessionReservation([first, late],
            End, End.AddDays(2), End.AddDays(2));
        Assert.Equal(first.RealignmentId, Assert.Single(reservation.FirstCandidateIds));
        var date = new DateOnly(2026, 10, 7);
        var zero = IntegratedEconomics.Measure([(date, first)]);
        Assert.Equal(0, zero.Trades);
        Assert.Null(zero.GrossR);
        Assert.Null(zero.MeanR);
        Assert.Null(zero.MedianR);
        Assert.Null(zero.MaxDrawdownR);
        Assert.Null(zero.WinRate);
        Assert.Null(zero.ProfitFactor);
        Assert.Equal("Discarded", Engine.Pair(late, first));
        Assert.Equal("Retained", Engine.Pair(late, late));
        Assert.Equal("New", Engine.Pair(null, late));
        var report = IntegratedEconomics.Measure([(date.AddDays(2), Trade(2, -1)), (date.AddDays(1), late),
            (date, Trade(0, null))]);
        Assert.Equal(1, report.Incomplete);
        Assert.Equal(2, report.Resolved);
        Assert.Equal(1m, report.GrossR);
        Assert.Equal(0.5m, report.MeanR);
        Assert.Equal(0.5m, report.MedianR);
        Assert.Equal(1m, report.MaxDrawdownR);
        Assert.Equal(2m, report.ProfitFactor);
        Assert.Null(report.NetR);
    }
}
