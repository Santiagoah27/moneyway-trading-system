using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using static MoneyWay.Application.Research.Nasdaq.NasdaqProtectionTiming;
using static MoneyWay.Application.Research.Nasdaq.ProtectionPolicy;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqProtectionTimingTests
{
    private static DateTimeOffset At(int i) => new DateTimeOffset(2026, 8, 3, 14, 0, 0, TimeSpan.Zero).AddMinutes(i);

    private static ProtectionClock Clock(int start, int protection, int aligned = 7) =>
        new(At(start), At(start + 1), At(aligned), At(aligned), At(protection - 5),
            At(protection), At(protection), At(protection), At(aligned));

    [Theory]
    [InlineData(2, 5, 7, "0011")]
    [InlineData(5, 5, 7, "1111")]
    [InlineData(6, 5, 8, "1111")]
    [InlineData(2, 5, 5, "0001")]
    [InlineData(1, 5, 4, "0000")]
    [InlineData(0, 5, 7, "0000")]
    public void IndependentClocks(int start, int stop, int aligned, string mask)
    {
        var clock = Clock(start, stop, aligned);
        var actual = Enum.GetValues<ProtectionPolicy>().Select(rule =>
            Evaluate(rule, clock, At(1), At(12)) == "Eligible" ? '1' : '0');
        Assert.Equal(mask, new string(actual.ToArray()));
    }

    [Fact]
    public void LateEvidenceCannotMoveTheSignalOrInventOrdering()
    {
        var c = Clock(2, 5) with { ProtectionAvailableAtUtc = At(7) };
        string Check(ProtectionClock x) => Evaluate(P1T1, x, At(1), At(12));
        Assert.Equal("Eligible", Check(c));
        Assert.Equal("StrictPrecedence", Evaluate(P1T0, c, At(1), At(12)));
        Assert.Equal("StrictPrecedence", Evaluate(P1T1, c, At(1), At(12), requiresPrecedence: true));
        Assert.Equal("MaterialEventsAtSameCut", Evaluate(P1T1, c, At(1), At(12), collision: true));
        Assert.Equal("InvalidOrUnavailable", Check(c with { ProtectionAvailableAtUtc = At(8) }));
        Assert.Equal("InvalidOrUnavailable", Check(c with { AsOfUtc = At(8) }));
        var delayed = c with { RealignmentAvailableAtUtc = At(8), AsOfUtc = At(8) };
        Assert.Equal("Eligible", Check(delayed));
        Assert.Equal("LateProtection", Check(delayed with { ProtectionAvailableAtUtc = At(8) }));
        Assert.Equal("Expired", Evaluate(P1T1, delayed, At(1), At(8)));
        Assert.Equal("EarlyStart", Evaluate(P0T1, Clock(5, 5) with { FirstProtectionAtUtc = At(6) }, At(1), At(10)));
    }

    private static PersistenceTrail Trail(bool sell)
    {
        var pivot = new M5StructuralPivot("p", sell ? M5StructuralPivotKind.High : M5StructuralPivotKind.Low,
            sell ? 110 : 90, At(-5), At(0), At(5), "1/1", false);
        var cuts = Enumerable.Range(1, 7).Select(i => new PersistenceCut(At(i), "ignored", "tracked",
            $"m{i}", 100, null, i == 1 ? "first" : i <= 5 ? "next" : "last",
            At(i == 1 ? -1 : i <= 5 ? 1 : 5), At(i == 1 ? 0 : i <= 5 ? 2 : 6),
            i is 1 or 5 or 7, 99, null, i >= 5 ? pivot : null, i >= 5 ? At(5) : null,
            "ignored", false, [], null, null)).ToArray();
        return new("k", "trigger", "StructuralChange", sell ? M5FvgDirection.Bearish :
            M5FvgDirection.Bullish, At(1), "ignored", cuts);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheFirstDecisionIsImmutableAndLaterEvidenceCannotReenter(bool sell)
    {
        var t = Trail(sell);
        ProtectionPath Run(PersistenceTrail x) => Select(x, P1T1, At(10), null);
        var selected = Run(t);
        Assert.Equal("Eligible", selected.Terminal);
        Assert.Equal("next", selected.Events[^1].Attempt);
        Assert.Equal(JsonSerializer.Serialize(selected), JsonSerializer.Serialize(Run(t with { Cuts = t.Cuts[..5] })));
        Assert.Single(selected.Events, e => e.Status == "Eligible");
        Assert.Equal("last", Select(t, P1T0, At(10), null).Events[^1].Attempt);
        Assert.Equal("Expired", Select(t, P1T1, At(5), null).Terminal);
        Assert.Equal("SessionReserved", Select(t, P1T0, At(10), At(5)).Terminal);
        Assert.Equal("MissingCoverage", Run(t with { Cuts = [t.Cuts[0], .. t.Cuts[2..]] }).Terminal);
        Assert.Null(selected.GeometryAvailableAtUtc);
        Assert.Null(selected.Choice);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void JointTimingNeverSuppliesMissingRiskOrReward(bool sell)
    {
        var path = Select(Trail(sell), P1T1, At(10), null);
        var entry = path.Events[^1].Close;
        var stop = path.Events[^1].Stop!.Price;
        Assert.Null(NasdaqIntegratedEntry.Measure(path.Direction, entry, stop, entry));
        Assert.Null(NasdaqIntegratedEntry.Measure(path.Direction, entry, entry, 2 * entry - stop));
        Assert.NotNull(NasdaqIntegratedEntry.Measure(path.Direction, entry, stop, 2 * entry - stop));
    }

    [Theory]
    [InlineData("ActiveTargetReached")]
    [InlineData("LocalTargetConsumed")]
    [InlineData("ScOriginInvalidated")]
    [InlineData("TriggerContextInvalidated")]
    [InlineData("RequiredM1CoverageUnavailable")]
    [InlineData("ContinuationInverted")]
    [InlineData("OppositeTakeObserved")]
    [InlineData("StructuralProtectionLost")]
    public void SimultaneousVetoIsTerminal(string reason)
    {
        var t = Trail(false);
        t.Cuts[4] = t.Cuts[4] with { Vetoes = [reason] };
        foreach (var rule in Enum.GetValues<ProtectionPolicy>())
        {
            var path = Select(t, rule, At(10), null);
            Assert.Equal(reason.Contains("Unavailable", StringComparison.Ordinal)
                ? "ValidityUnresolved" : "MaterialEventsAtSameCut", path.Terminal);
            Assert.Equal(At(5), path.Events[^1].AsOfUtc);
            Assert.DoesNotContain(path.Events, e => e.Status == "Eligible");
        }
    }
}
