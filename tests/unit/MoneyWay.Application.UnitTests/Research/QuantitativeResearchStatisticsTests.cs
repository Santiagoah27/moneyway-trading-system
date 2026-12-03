using MoneyWay.Application.Research.Statistics;

namespace MoneyWay.Application.UnitTests.Research;

public sealed class QuantitativeResearchStatisticsTests
{
    private static readonly ResearchSeriesIdentity Identity = new("fixture-dataset", "fixture-config", "UTC+3",
        "H4-direction", "SL-1/TP-1", "fixture-outcomes");
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly ResearchSampleFloors Floors = new(60, 30, 5, 0.95m, 0.90m);

    [Fact]
    public void MetricsUseObservedSessionDenominatorsAndSeparateNetOutcomes()
    {
        ResearchSession[] data =
        [
            Session(4, ResearchSessionState.MarketClosed),
            Session(3, ResearchSessionState.DataUnavailable),
            Session(2, ResearchSessionState.Abstained),
            Session(1, ResearchSessionState.Evaluated, Outcome(1, "loss", -1, -1.25m)),
            Session(0, ResearchSessionState.Evaluated, Outcome(0, "win", 2, 1.75m))
        ];
        var r = QuantitativeSessionMetrics.Evaluate(Identity, data);
        Assert.Equal(5, r.ScheduledSessions);
        Assert.Equal(4, r.MarketSessions);
        Assert.Equal(0.75m, r.CoverageRate);
        Assert.Equal(1m / 3, r.AbstentionRate);
        Assert.Equal(1, r.ObservableNoTrade);
        Assert.Equal(1m / 3, r.Gross.SessionExpectancyR);
        Assert.Equal(0.5m, r.Gross.OutcomeExpectancyR);
        Assert.Equal(2m, r.Gross.ProfitFactor);
        Assert.Equal(0.5m, r.Gross.WinRate);
        Assert.Equal(1m, r.Gross.MaximumDrawdownR);
        Assert.Equal(0.5m / 3, r.Net!.SessionExpectancyR);
        Assert.Equal(1.4m, r.Net.ProfitFactor);
        Assert.Equal(1.25m, r.Net.MaximumDrawdownR);
        Assert.False(r.CanonicalAdmissionPermitted);
    }

    [Fact]
    public void UndefinedDenominatorsAndUncertainSessionsRemainExplicit()
    {
        var empty = QuantitativeSessionMetrics.Evaluate(Identity, []);
        Assert.Null(empty.CoverageRate);
        Assert.Null(empty.Gross.MaximumDrawdownR);
        Assert.Null(empty.Gross.SessionExpectancyR);
        var noTrade = QuantitativeSessionMetrics.Evaluate(Identity, [Session(0, ResearchSessionState.Abstained)]);
        Assert.Equal(0m, noTrade.Gross.SessionExpectancyR);
        Assert.Null(noTrade.Net);
        var unresolved = QuantitativeSessionMetrics.Evaluate(Identity,
        [
            Session(0, ResearchSessionState.Evaluated, new("a", ResearchOutcomeState.Ambiguous),
                Outcome(0, "settled", 1, null)),
            Session(1, ResearchSessionState.Evaluated, new ResearchOutcome("b", ResearchOutcomeState.Incomplete))
        ]);
        Assert.Equal(1, unresolved.Ambiguous);
        Assert.Equal(1, unresolved.Incomplete);
        Assert.Null(unresolved.Gross.SessionExpectancyR);
        Assert.Equal(1m, unresolved.Gross.OutcomeExpectancyR);
        Assert.Equal(1, unresolved.ResolvedWithoutCostEvidence);
        Assert.Null(unresolved.Net);
    }

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(-1, 0, 2)]
    public void WinLossExtremesKeepProfitFactorAndDrawdownDefinedOnlyWhereSupported(int r, int win, int drawdown)
    {
        var result = QuantitativeSessionMetrics.Evaluate(Identity,
            [Session(1, ResearchSessionState.Evaluated, Outcome(1, "b", r, r)),
             Session(0, ResearchSessionState.Evaluated, Outcome(0, "a", r, r))]);
        Assert.Equal((decimal)win, result.Gross.WinRate);
        Assert.Equal((decimal)drawdown, result.Gross.MaximumDrawdownR);
        Assert.Equal(r > 0 ? null : 0m, result.Gross.ProfitFactor);
    }

    [Fact]
    public void DrawdownUsesExitOrderingAndDoesNotInventOrderingAtTiedExit()
    {
        var first = Outcome(0, "z-first", 3, 3);
        var last = Outcome(0, "a-last", -2, -2) with { ExitUtc = first.ExitUtc!.Value.AddHours(1) };
        var tie = Outcome(0, "b-tie", 1, 1) with { ExitUtc = last.ExitUtc };
        var report = QuantitativeSessionMetrics.Evaluate(Identity, [Session(0, ResearchSessionState.Evaluated, last, tie, first)]);
        Assert.Equal(1m, report.Gross.MaximumDrawdownR);
    }

    [Fact]
    public void ExactOverlapsCollapseWithinALaneAndConflictsFailClosed()
    {
        var trade = Outcome(0, "overlap", 1, 1);
        var a = QuantitativeSessionMetrics.Evaluate(Identity, [Session(0, ResearchSessionState.Evaluated, trade, trade)]);
        var b = QuantitativeSessionMetrics.Evaluate(Identity with { ArmId = "scenario" },
            [Session(0, ResearchSessionState.Evaluated, trade)]);
        Assert.Equal(1, a.DuplicatedOutcomes);
        Assert.Equal(1, a.Resolved);
        Assert.Equal(a.Gross, b.Gross);
        Assert.NotEqual(a.Identity, b.Identity);
        Assert.Throws<ArgumentException>(() => QuantitativeSessionMetrics.Evaluate(Identity,
            [Session(0, ResearchSessionState.Evaluated, trade, trade with { GrossR = 2 })]));
        Assert.Throws<ArgumentException>(() => QuantitativeSessionMetrics.Evaluate(Identity,
            [Session(0, ResearchSessionState.Evaluated, trade with { CostEvidenceId = null })]));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(10)]
    public void BootstrapReusesSharedNonCircularIndicesAndPreservesMissingDays(int length)
    {
        var data = Enumerable.Range(0, 20).Select(i => i == 4
            ? Session(i, ResearchSessionState.DataUnavailable)
            : Session(i, ResearchSessionState.Evaluated, Outcome(i, "same-event", i % 3 - 1, i % 3 - 1))).ToArray();
        var dates = data.Select(x => x.Date).ToArray();
        var settings = new ResearchBootstrapSettings(length, 199, 20261203, 0.05m, 0m);
        var original = ResearchBlockPlan.Generate(settings, dates);
        var repeated = ResearchBlockPlan.Generate(settings, dates);
        var a = QuantitativeBlockBootstrap.Evaluate(Identity, data, original);
        var b = QuantitativeBlockBootstrap.Evaluate(Identity, data.Reverse(), repeated);
        Assert.Equal(a, b);
        Assert.NotEqual(a.StartsSha256, ResearchBlockPlan.Generate(settings with { Seed = 9 }, dates).StartsSha256);
        var other = QuantitativeBlockBootstrap.Evaluate(Identity with { ClockHypothesis = "UTC+2" }, data, original);
        Assert.Equal(a.Gross, other.Gross);
        Assert.Equal(a.StartsSha256, other.StartsSha256);
        Assert.Equal(QuantitativeSessionMetrics.Evaluate(Identity, data).Gross.SessionExpectancyR,
            a.Gross.SessionExpectancy.Point);
        Assert.NotNull(a.Gross.SessionExpectancy.TwoSided);
        Assert.Throws<ArgumentException>(() => QuantitativeBlockBootstrap.Evaluate(Identity, data.Where((_, i) => i != 4), original));
    }

    [Fact]
    public void ExternallyPinnedDrawsGiveKnownIntervalsAndUndefinedReplicateCounts()
    {
        ResearchSession[] data = [Session(0, ResearchSessionState.DataUnavailable),
            Session(1, ResearchSessionState.Evaluated, Outcome(1, "a", 1, null)),
            Session(2, ResearchSessionState.Evaluated, Outcome(2, "b", -1, -1))];
        var plan = ResearchBlockPlan.FromStarts(new(1, 3, 7, 0.05m, 0m), data.Select(d => d.Date),
            "synthetic-index-fixture", [0, 0, 0, 1, 1, 1, 2, 2, 2]);
        var result = QuantitativeBlockBootstrap.Evaluate(Identity, data, plan);
        Assert.Equal(new ResearchInterval(-1, 1), result.Gross.SessionExpectancy.TwoSided);
        Assert.Equal(1, result.Gross.SessionExpectancy.UndefinedReplicates);
        Assert.Null(result.Gross.SessionExpectancy.UpperTailP);
        Assert.Null(result.Net);
        Assert.Throws<ArgumentException>(() => ResearchBlockPlan.FromStarts(plan.Settings, plan.SessionDates, "bad",
            [0, 0, 0, 1, 1, 1, 2, 2, 3]));
    }

    [Fact]
    public void HolmRetainsIneligibleFamilyMembersAndIsMonotone()
    {
        var results = QuantitativeInference.Holm([new("c", 0.03m), new("d", null), new("b", 0.01m), new("a", 0.01m)], 0.05m);
        Assert.Equal(new[] { "a", "b", "c", "d" }, results.Select(r => r.Id));
        Assert.Equal(new[] { 0.04m, 0.04m, 0.06m, 1m }, results.Select(r => r.AdjustedPValue));
        Assert.Equal(new[] { true, true, false, false }, results.Select(r => r.Reject));
    }

    [Fact]
    public void CenteredBootstrapUsesPlusOneTailAndMarksDegenerateSamples()
    {
        ResearchSession[] data = [Session(0, ResearchSessionState.Evaluated, Outcome(0, "a", 1, 1)),
            Session(1, ResearchSessionState.Evaluated, Outcome(1, "b", 3, 3))];
        var plan = ResearchBlockPlan.FromStarts(new(1, 3, 7, 0.05m, 1m), data.Select(d => d.Date),
            "synthetic-index-fixture", [0, 0, 0, 1, 1, 1]);
        var result = QuantitativeBlockBootstrap.Evaluate(Identity, data, plan);
        Assert.Equal(0.5m, result.Gross.SessionExpectancy.UpperTailP);
        Assert.True(result.Gross.Drawdown.Degenerate);
        Assert.Null(result.Gross.Drawdown.TwoSided);
        Assert.Null(result.Gross.ProfitFactor.Point);
    }

    [Fact]
    public void PowerReproducesProtocolPlanningAndSignalsInsufficiency()
    {
        var settings = new ResearchPowerSettings(0.02, 0.2, 1.25, 0.95, 0.05, 1, 0.8);
        var sessions = Enumerable.Range(0, 520).Select(i => i % 10 == 0
            ? Session(i, ResearchSessionState.Evaluated, Outcome(i, "a", 1, null))
            : Session(i, ResearchSessionState.Abstained)).ToArray();
        var power = QuantitativeInference.Power(Identity, sessions, settings, Floors, net: true);
        Assert.Equal(814, power.RequiredNominalDates);
        Assert.Contains("InsufficientDesignPower", power.Insufficiencies);
        Assert.Contains("InsufficientResolvedOutcomes", power.Insufficiencies);
        Assert.Contains("MissingCostEvidence", power.Insufficiencies);
        Assert.Equal(468, power.ObservableReturnDates);
        Assert.Equal(2482, QuantitativeInference.Power(Identity, sessions, settings with { PlanningFamilySize = 216 },
            Floors, net: false).RequiredNominalDates);
    }

    private static ResearchSession Session(int day, ResearchSessionState state, params ResearchOutcome[] trades) =>
        new(Start.AddDays(day), state, trades);

    private static ResearchOutcome Outcome(int day, string id, decimal gross, decimal? net) => new(id, ResearchOutcomeState.Resolved,
        new DateTimeOffset(Start.AddDays(day), new TimeOnly(15, 30), TimeSpan.Zero), gross, net, net.HasValue ? "fixture-cost" : null);
}
