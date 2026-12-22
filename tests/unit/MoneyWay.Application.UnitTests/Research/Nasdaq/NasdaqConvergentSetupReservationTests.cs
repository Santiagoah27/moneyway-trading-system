using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using Engine = MoneyWay.Application.Research.Nasdaq.NasdaqConvergentSetupReservation;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqConvergentSetupReservationTests
{
    private static readonly DateTimeOffset At = new(2026, 10, 29, 14, 33, 0, TimeSpan.Zero);
    private static readonly NasdaqOpportunityIdentity Shared = new("packet", "experiment", "anchors", "active",
        At.AddMinutes(-45), "pivots", "IFVG/1", "origin", At.AddMinutes(-30), "FVG/2",
        At.AddMinutes(-10), "pullback", At.AddMinutes(-8), "signal", At, "sequence", "AH", 110m,
        "stop", "tp", new(M5FvgDirection.Bullish, 100m, 95m, 105m, 5m, 5m, 1m));

    private static NasdaqSetupOrigin Origin(int n) => new($"key/{n}", $"level/{n}", $"low/{n}", 90m - n,
        $"M1/{n}", At.AddMinutes(-61 + n), At.AddMinutes(-60 + n), 1, "initial", ["active"],
        At.AddMinutes(-55), IntegratedH4Decision.Passed, "NoEstablishedInvalidation", [], [], Shared);

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void OneOpportunityRetainsEveryOrderedOrigin(int count)
    {
        var inputs = Enumerable.Range(0, count).Select(Origin).ToArray();
        var result = Engine.Assess(At, inputs, true);
        Assert.Equal(ConvergenceStatus.Equivalent, result.Status);
        Assert.NotNull(result.ReservationId);
        Assert.NotNull(result.OpportunityId);
        Assert.Equal(inputs, result.Members);
        Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(Engine.Assess(At, inputs.Reverse(), true)));
        Assert.NotEqual(result.ReservationId, Engine.Assess(At, inputs, false).ReservationId);
    }

    [Fact]
    public void StaggeredSelectionRequiresCommonObjectiveAndUninterruptedValidity()
    {
        var later = Origin(1) with { ObjectiveSelectedUtc = At.AddMinutes(-40) };
        Assert.Equal(ConvergenceStatus.Equivalent, Engine.Assess(At, [Origin(0), later], true).Status);
        foreach (var blocked in new[]
        {
            later with { Vetoes = ["ObjectiveConsumed"] }, later with { Invalidation = "ActiveTargetReached" },
            later with { ObjectiveSelectedUtc = At.AddMinutes(-30) },
            later with { ObjectiveSelectedUtc = At.AddMinutes(-61) }
        })
            Assert.Null(Engine.Assess(At, [Origin(0), blocked], true).OpportunityId);
    }

    [Fact]
    public void IdenticalPricesAndTimesCannotMergeDifferentDependencies()
    {
        foreach (var other in new[]
        {
            Shared with { Geometry = Shared.Geometry with { Direction = M5FvgDirection.Bearish } },
            Shared with { TriggerReference = "other" }, Shared with { MarketEvent = "SC/2" },
            Shared with { ActiveAnchor = "later" }, Shared with { StructuralDependencies = "other pivot" },
            Shared with { AnchorHistory = "other path" }, Shared with { Pullback = "other" },
            Shared with { ObjectiveIds = "LH" }, Shared with { Continuation = "other" },
            Shared with { Continuity = "different invalidation" }, Shared with { TargetIds = "other" },
            Shared with { StopId = "different stop" }, Shared with { Packet = "foreign" }
        })
        {
            var result = Engine.Assess(At, [Origin(0), Origin(1) with { Identity = other }, Origin(2)], true);
            Assert.Equal(ConvergenceStatus.MaterialConflict, result.Status);
            Assert.Null(result.ReservationId);
        }
    }

    [Fact]
    public void NoTransferOfEligibilityOrIntrabarOrdering()
    {
        var second = Origin(1);
        foreach (var other in new[]
        {
            second with { AvailableUtc = At.AddTicks(1) },
            second with { SweepOpenUtc = Origin(0).SweepOpenUtc, AvailableUtc = Origin(0).AvailableUtc },
            second with { Blockers = ["PriorOrderingUnresolved"] }, second with { H4 = IntegratedH4Decision.Contrary },
            second with { H4 = IntegratedH4Decision.OppositeAlternative },
            second with { H4 = IntegratedH4Decision.MissingCoverage }, second with { Vetoes = ["EligibilityUnresolved"] },
            second with { Vetoes = ["LateOrUnverifiedDependency"] }, second with { Vetoes = ["InsufficientCoverage"] },
            second with { Level = Origin(0).Level }, Origin(0)
        })
        {
            var group = Engine.Assess(At, [other, Origin(0)], true);
            Assert.Equal(ConvergenceStatus.Unresolved, group.Status);
            Assert.Null(group.OpportunityId);
        }
        Assert.Equal(ConvergenceStatus.MaterialConflict,
            Engine.Assess(At, [Origin(0), second with { Level = 99m }], true).Status);
    }

    [Fact]
    public void ARejectedFirstSlotIsNotOfferedToALaterIndependentSetup()
    {
        NasdaqResearchSimulationOutcome Setup(string id, DateTimeOffset at) =>
            new(id, at, M5FvgDirection.Bullish, 1, 90, 100, NasdaqResearchTradeStatus.Rejected, "fixture");
        var end = At.AddHours(1);
        var candidates = new[] { Setup("later", At.AddMinutes(1)), Setup("first", At), Setup("excluded", end) };
        var slot = NasdaqResearchTradeSimulation.SessionReservation(candidates, At, end, end);
        Assert.Equal("first", Assert.Single(slot.FirstCandidateIds));
        Assert.Null(NasdaqResearchTradeSimulation.SessionReservation([candidates[2]], At, end, end).ReservedAtUtc);
        Assert.Throws<ArgumentException>(() => Engine.Assess(At, [Origin(0)], true));
    }
}
