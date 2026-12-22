using MoneyWay.Application.Research.Nasdaq;
using Policy = MoneyWay.Application.Research.Nasdaq.NasdaqH4Policy;
using Engine = MoneyWay.Application.Research.Nasdaq.NasdaqH4PolicyComparison;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqH4PolicyComparisonTests
{
    private static readonly DateTimeOffset At = new(2026, 10, 7, 13, 38, 0, TimeSpan.Zero);

    private static IntegratedH4Gate Gate(H4Compatibility state, bool alternative = false)
    {
        var cut = new IntegratedH4Cut(At, At.AddMinutes(-38), At, state, state,
            alternative ? [3] : [], state is H4Compatibility.DirectionSupported or H4Compatibility.DirectionContradicted
                ? [0] : [], null);
        return new("test", H4ResearchDirection.Buy, cut, NasdaqIntegratedComparisonV3.Decide(cut));
    }

    [Theory]
    [InlineData(H4Compatibility.DirectionSupported, false, true, true)]
    [InlineData(H4Compatibility.DirectionContradicted, false, false, false)]
    [InlineData(H4Compatibility.DirectionSupported, true, false, true)]
    [InlineData(H4Compatibility.DirectionContradicted, true, false, true)]
    [InlineData(H4Compatibility.DirectionIndeterminate, false, false, true)]
    [InlineData(H4Compatibility.ConflictingEvidence, false, false, true)]
    [InlineData(H4Compatibility.InsufficientCoverage, false, false, true)]
    public void OnlyUnambiguousContradictionVetoesC(H4Compatibility state, bool alternative, bool a, bool c)
    {
        var gate = Gate(state, alternative);
        Assert.Equal(a, Engine.Include(Policy.Mandatory, gate));
        Assert.True(Engine.Include(Policy.Contextual, gate));
        Assert.Equal(c, Engine.Include(Policy.ContradictionOnly, gate));
        var cut = new NasdaqH4PolicyCut(gate, []);
        Assert.Equal(a ? null : (DateTimeOffset?)At, cut.MandatoryDivergenceUtc);
        Assert.Equal(c ? null : (DateTimeOffset?)At, cut.VetoDivergenceUtc);
        if (alternative) Assert.Equal(IntegratedH4Decision.OppositeAlternative, gate.Decision);
    }

    [Fact]
    public void NoPolicyCanUseALateUnboundOrStaleDirection()
    {
        var g = Gate(H4Compatibility.DirectionContradicted);
        foreach (var invalid in new[]
        {
            Gate(H4Compatibility.InsufficientSpecification),
            g with { Cross = g.Cross with { AvailableByUtc = At.AddTicks(1) } },
            g with { Cross = g.Cross with { CloseUtc = At.AddTicks(1) } },
            g with { Cross = g.Cross with { LiveLinks = [] } },
            g with { Cross = g.Cross with { OppositeAlternatives = [1] } },
            g with { Decision = IntegratedH4Decision.Passed }
        })
        foreach (var policy in Enum.GetValues<Policy>())
            Assert.Throws<ArgumentException>(() => Engine.Include(policy, invalid));
    }

    [Fact]
    public void UnknownEconomicsStayUndefined()
    {
        var metrics = IntegratedEconomics.Measure([(new DateOnly(2026, 8, 24), null)]);
        Assert.Equal(0m, metrics.Frequency);
        Assert.Null(metrics.ProfitFactor);
        Assert.Null(metrics.GrossR);
        Assert.Null(metrics.MeanR);
        Assert.Null(metrics.NetR);
        Assert.Null(metrics.MaxDrawdownR);
    }
}
