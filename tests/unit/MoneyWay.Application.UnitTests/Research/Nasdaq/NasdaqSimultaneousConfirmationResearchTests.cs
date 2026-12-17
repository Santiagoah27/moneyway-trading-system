using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using static MoneyWay.Application.Research.Nasdaq.NasdaqSimultaneousConfirmationResearch;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqSimultaneousConfirmationResearchTests
{
    private static readonly DateTimeOffset Close = new(2026, 7, 8, 13, 35, 0, TimeSpan.Zero);

    private static CrossingM5Report Report(bool gap = true, int close = 108, int crossing = 0)
    {
        var rows = NasdaqCausalCrossingM5BindingTests.Fixture(gap: gap, close: close, crossing: crossing).ToArray();
        return NasdaqCausalCrossingM5Binding.Evaluate(new(2026, 7, 8), Close, rows[0].Candle.ProviderId,
            rows[0].Candle.Symbol, rows, "synthetic-binding");
    }

    private static NasdaqConfirmationComparison Run(params NasdaqConfirmationAssertion[] assertions) =>
        Evaluate(Close, assertions, NasdaqConfirmationScope.SharedClose, CrossingM5Order.CrossingBeforeConfirmation);

    private static (NasdaqConfirmationAssertion Sc, NasdaqConfirmationAssertion Inversion) Pair()
    {
        var result = Compare(Report(), "AL");
        return (result.StructuralChanges.First().Assertions.First(), result.Inversions.First().Assertions.First());
    }

    [Fact]
    public void SharedCloseHasNoFormationPriorityOrLifecycleAuthority()
    {
        var report = Report(close: 106);
        var result = Compare(report, "AL");
        Assert.True(result.BaselineArbitrationUnresolved);
        Assert.True(report.Bindings.Single(b => b.Category == "AL").ArbitrationUnresolved);
        Assert.Equal("SharedConfirmationClose", result.Reason);
        Assert.Equal(Close, result.JointConfirmation!.ConfirmedAtUtc);
        Assert.Null(result.TriggerFormationUtc);
        Assert.False(result.FormationPrecedenceEstablished);
        Assert.True(result.HumanValidationRequired);
        Assert.False(result.GrantsStrategicProgression);
        var downstream = Compare(report, "AL", NasdaqConfirmationScope.TriggerDependentLifecycle);
        Assert.Null(downstream.JointConfirmation);
        Assert.Equal("BranchSpecificRequirements", downstream.Reason);
        Assert.Null(Compare(Report(crossing: 4), "AL").JointConfirmation);
    }

    [Fact]
    public void SingleBranchesAndMissingCrossingsCannotProduceJointEvents()
    {
        Assert.Equal("SingleBranch", Compare(Report(gap: false), "AL").Reason);
        Assert.Equal("SingleBranch", Compare(Report(close: 102), "AL").Reason);
        Assert.Equal("NoDemonstratedCrossing", Compare(Report(), "AH").Reason);
        var rows = NasdaqCausalCrossingM5BindingTests.Fixture().Skip(1).ToArray();
        var incomplete = NasdaqCausalCrossingM5Binding.Evaluate(new(2026, 7, 8), Close,
            rows[0].Candle.ProviderId, rows[0].Candle.Symbol, rows, "synthetic-binding");
        Assert.Equal("InsufficientCoverage", Compare(incomplete, "AL").Reason);
    }

    [Fact]
    public void DuplicateAssertionsAreRetainedAndDifferentStructuralLevelsStayDistinct()
    {
        var (sc, inversion) = Pair();
        var other = sc with { Evidence = sc.Evidence with { ConfirmationId = "another-detector" } };
        var result = Run(sc, inversion, other, sc);
        Assert.Equal(1, result.DuplicateCount);
        Assert.Equal(3, Assert.Single(result.StructuralChanges).Assertions.Count);
        Assert.NotNull(result.JointConfirmation);
        var different = other with { Evidence = other.Evidence with
        {
            FrozenStructuralReference = sc.Evidence.FrozenStructuralReference! with { Price = 104 }
        } };
        var split = Run(sc, inversion, different);
        Assert.Equal(2, split.StructuralChanges.Count);
        Assert.Null(split.JointConfirmation);
        Assert.Equal("ConflictingEvidence", Run(sc, inversion, different with
        {
            Evidence = different.Evidence with { ConfirmationId = sc.Evidence.ConfirmationId }
        }).Reason);
    }

    [Fact]
    public void IncompatibleEvidenceCannotBeMerged()
    {
        var (sc, inversion) = Pair();
        var context = sc.Context!;
        Assert.Equal("BindingConflict", Run(sc, inversion with { Context = context with { ReferenceId = "other" } }).Reason);
        Assert.Equal("BindingConflict", Run(sc, inversion with
        {
            Context = context with { Anchor = context.Anchor with { EvidenceId = "other-anchor" } }
        }).Reason);
        Assert.Equal("MissingContext", Run(sc, inversion with { Context = null }).Reason);
        Assert.Equal("DirectionConflict", Run(sc, inversion with
        {
            Evidence = inversion.Evidence with { Direction = M5FvgDirection.Bearish }
        }).Reason);
        Assert.Equal("ConfirmationConflict", Run(sc, inversion with
        {
            Evidence = inversion.Evidence with { ConfirmedAtUtc = Close.AddMinutes(-5) }
        }).Reason);
        Assert.Null(Run(sc with { Evidence = sc.Evidence with { FrozenStructuralReference = null } }, inversion).JointConfirmation);
        Assert.Null(Run(sc, inversion with { Evidence = inversion.Evidence with { Origin = null } }).JointConfirmation);
    }

    [Fact]
    public void LaterEvidenceCannotRewritePrefixOrImplySharedAvailability()
    {
        var (sc, inversion) = Pair();
        var late = inversion with { AvailableAtUtc = Close.AddSeconds(1) };
        Assert.Equal(JsonSerializer.Serialize(Run(sc)), JsonSerializer.Serialize(Run(late, sc)));
        var later = Evaluate(late.AvailableAtUtc, [late, sc], NasdaqConfirmationScope.SharedClose,
            CrossingM5Order.CrossingBeforeConfirmation);
        Assert.Equal("AvailabilityConflict", later.Reason);
        Assert.Null(later.JointConfirmation);
        Assert.Equal(JsonSerializer.Serialize(Run(sc, inversion)), JsonSerializer.Serialize(Run(inversion, sc)));
    }
}
