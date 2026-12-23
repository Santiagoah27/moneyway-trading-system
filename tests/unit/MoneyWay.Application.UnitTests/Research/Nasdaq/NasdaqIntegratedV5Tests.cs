using MoneyWay.Application.Research.Nasdaq;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqIntegratedV5Tests
{
    [Fact]
    public void FrozenPairsHaveDistinctNamesAndNoDynamicManagement()
    {
        var all = Enum.GetValues<NasdaqV4Window>().SelectMany(w => NasdaqIntegratedV5.Matrix(w)).ToArray();
        Assert.Equal(24, all.Select(c => c.Id).Distinct().Count());
        Assert.Equal(2, all.Count(c => c.Primary));
        Assert.Equal(4, all.Count(c => c.PrincipalPair));
        foreach (var pair in all.GroupBy(c => (c.Window, c.Objective, c.Sc, c.Timing)))
        {
            Assert.Equal(new[] { QualityPolicy.A, QualityPolicy.B }, pair.Select(c => c.Target));
            Assert.All(pair, c => Assert.DoesNotContain("BreakEven", c.Id));
        }
        Assert.All(all.Where(c => c.Primary), c =>
        {
            Assert.Equal(NasdaqV4Window.AuditedWindow, c.Window);
            Assert.Equal(NasdaqV4Objective.B, c.Objective);
            Assert.Equal(ScOriginPolicy.B1, c.Sc);
            Assert.Equal(ProtectionPolicy.P1T1, c.Timing);
        });
        Assert.Throws<ArgumentOutOfRangeException>(() => NasdaqIntegratedV5.Matrix((NasdaqV4Window)777));
    }

    [Fact]
    public void RejectUnknownDuplicatedOrMixedConfigurationsBeforeProjection()
    {
        const NasdaqV4Window w = NasdaqV4Window.AuditedWindow;
        var matrix = NasdaqIntegratedV5.Matrix(w);
        var c = matrix[0];
        Assert.Throws<NotSupportedException>(() => ((IList<NasdaqV5Configuration>)matrix).Clear());
        void Reject(params NasdaqV5Configuration[] cases) =>
            Assert.Throws<ArgumentException>(() => NasdaqIntegratedV5.Replay(null!, w, default,
                _ => throw new InvalidOperationException(), cases));
        Reject();
        Reject(c, c);
        Reject(c with { Window = NasdaqV4Window.Research });
        Reject(c with { Sc = ScOriginPolicy.Body });
        Reject(c with { Timing = ProtectionPolicy.P0T1 });
        Reject(c with { Target = QualityPolicy.F });
        Assert.Equal(c, NasdaqIntegratedV5.Matrix(w)[0]);
    }

    [Theory]
    [InlineData(M5FvgDirection.Bullish)]
    [InlineData(M5FvgDirection.Bearish)]
    public void OnlyTargetAndPostEntryPathCanDiffer(M5FvgDirection direction)
    {
        var t = new DateTimeOffset(2026, 7, 22, 14, 0, 0, TimeSpan.Zero);
        var sign = direction == M5FvgDirection.Bullish ? 1 : -1;
        var a = new NasdaqResearchSimulationOutcome("alignment", t, direction, 1, 100 - sign, 100 + sign,
            NasdaqResearchTradeStatus.Incomplete, "Pending", t.AddMinutes(1), 100)
        { EntryEvidenceCloseUtc = t.AddMinutes(2), StopPivotId = "pivot" };
        var control = new ContinuationSlot(t, ["key"], "Pending", a);
        var b = a with { Target = 100 + 2 * sign, TargetReferenceIds = ["extension"] };
        NasdaqIntegratedV5.RequireSameEntry(control, control with { Outcome = b });
        void Reject(ContinuationSlot slot) =>
            Assert.Throws<InvalidOperationException>(() => NasdaqIntegratedV5.RequireSameEntry(control, slot));
        Reject(control with { Reserved = t.AddMinutes(1) });
        Reject(control with { Keys = ["next"] });
        Reject(control with { Outcome = null });
        foreach (var changed in new[] { b with { EntryPrice = 99 }, b with { EntryUtc = t },
            b with { StopPivotId = "other" }, b with { Stop = 105 }, b with { RealignmentId = "next" },
            b with { EntryEvidenceCloseUtc = t } })
            Reject(control with { Outcome = changed });
    }
}
