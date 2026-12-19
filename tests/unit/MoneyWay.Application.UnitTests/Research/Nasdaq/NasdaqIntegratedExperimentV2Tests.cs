using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqIntegratedExperimentV2Tests
{
    private static readonly DateTimeOffset At = new(2026, 7, 20, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ThreePinnedArmsOnlyAndMissingHistoryCannotProduceASession()
    {
        var arms = Enum.GetValues<NasdaqIntegratedArm>();
        Assert.Equal(new[] { "Session-A/TP-A/SL-A", "Session-A/TP-B/SL-A", "Session-B/TP-B/SL-A" },
            arms.Select(a => NasdaqIntegratedExperimentV2.Configuration(a)[^19..]));
        Assert.Throws<ArgumentOutOfRangeException>(() => NasdaqIntegratedExperimentV2.Configuration((NasdaqIntegratedArm)3));
        foreach (var arm in arms)
        {
            var trace = new NasdaqIntegratedTrace(new(2026, 7, 20), new(NasdaqIntegratedCoverage.StrictDevelopment),
                [], "InsufficientCoverage");
            Assert.Throws<ArgumentException>(() => NasdaqIntegratedExperimentV2.Run(arm, trace, [], [], At, "fixture"));
            var empty = new IntegratedExperimentResult(arm, [], null);
            Assert.False(empty.EntryAuthorized || empty.OperationalSignal || empty.CanonicalAdmissionPermitted);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FirstObjectiveTouchUsesAvailabilityAndNeverIncludesExclusiveBoundary(bool buy)
    {
        NasdaqObservedCandle Row(int minute, int delay = 0)
        {
            var t = At.AddMinutes(minute);
            return new(new(new("oanda-global-markets-mt5-demo"), new("US100"), new(1, TimeframeUnit.Minute),
                t.AddMinutes(-1), t, 100, 101, 99, 100, null), t.AddMinutes(delay), "fixture");
        }
        var target = new NasdaqConditionalLifecycleTarget(buy ? 101 : 99, [], At);
        DateTimeOffset? Touch(params NasdaqObservedCandle[] rows) =>
            NasdaqIntegratedExperimentV2.FirstContact(rows, target, buy, At.AddMinutes(4));
        Assert.Null(Touch(Row(0), Row(4), Row(1, 3)));
        Assert.Equal(At.AddMinutes(3), Touch(Row(1, 2)));
        Assert.Equal(At.AddMinutes(1), Touch(Row(3), Row(1), Row(2), Row(4)));
    }
}
