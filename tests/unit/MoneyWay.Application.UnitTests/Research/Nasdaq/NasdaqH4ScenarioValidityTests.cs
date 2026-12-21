using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqH4ScenarioValidityTests
{
    private static readonly DateTimeOffset End = new(2026, 10, 7, 13, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Day = new(2026, 10, 7);
    private const H4ClockBasis Clock = H4ClockBasis.DevelopmentNominalPlusThree;

    // Synthetic geometric controls, never reconstructed market bars.
    private static NasdaqH4Source Bar(int index, decimal high, decimal low, decimal close = 9, bool mirror = false)
    {
        var open = End.AddHours(4 * (index - 10));
        if (mirror) (high, low, close) = (18 - low, 18 - high, 18 - close);
        var candle = new Candle(new("oanda-global-markets-mt5-demo"), new("US100"),
            new(4, TimeframeUnit.Hour), open, open.AddHours(4), 9, high, low, close, null);
        return new(open.AddHours(3).ToUnixTimeSeconds(), new(candle, candle.CloseTimeUtc, $"synthetic/{index}"));
    }

    private static NasdaqH4Source[] Breakout(bool dual = false) =>
        [.. Enumerable.Range(0, 7).Select(i => Bar(i, 11, 5)),
            Bar(7, 15, dual ? 2 : 5), Bar(8, 12, 5), Bar(9, 16, dual ? 1 : 5, 16)];

    private static NasdaqH4Source[] Rising(decimal close, bool mirror = false)
    {
        int[] highs = [10, 15, 11, 12, 16, 11, 12, 17, 11, 12];
        int[] lows = [5, 4, 2, 5, 6, 3, 6, 7, 5, 1];
        return Enumerable.Range(0, 10).Select(i =>
            Bar(i, highs[i], lows[i], i == 9 ? close : 9, mirror)).ToArray();
    }

    private static H4ScenarioValidityReport Run(IEnumerable<NasdaqH4Source> input) =>
        NasdaqH4ScenarioValidity.Evaluate("fixture", Day,
            NasdaqH4DirectionalCompatibility.Evaluate(End, Clock, input, "fixture-source"), End);

    [Fact]
    public void BreakoutAtConfirmationBoundaryDoesNotRequireTwoPairsOrGrantPermission()
    {
        var result = Run(Breakout());
        var profile = result.Profiles[0];
        var item = Assert.Single(profile.Scenarios, e => e.ObservedBreakout);
        Assert.Equal(item.Event.ObservationCandle.OpenTimeUtc, item.ReferenceAvailableUtc);
        Assert.True(profile.BreakoutWithoutCompletePairs);
        Assert.Equal("InsufficientConfirmedPivots", profile.ScenarioGate);
        Assert.Empty(result.DirectionsB);
        Assert.Empty(result.DirectionsC);
        Assert.False(result.GrantsStrategicProgression);
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.False(result.OperationalSignal);
        Assert.True(result.HumanValidationRequired);
    }

    [Fact]
    public void LateRightFlankCannotRetroactivelyAuthorizeTheObservedClose()
    {
        var rows = Breakout();
        rows[8] = rows[8] with { Observation = rows[8].Observation with { AvailableAtUtc = End.AddHours(-4).AddTicks(1) } };
        var item = Assert.Single(Run(rows).Profiles[0].Scenarios);
        Assert.Equal("ReferenceUnavailableAtOpen", item.Exclusion);
        Assert.False(item.ObservedBreakout);
        Assert.True(item.AtLatestClose);
    }

    [Fact]
    public void DualExtremeRetainsBothEventsWithoutInventingTheirOrder()
    {
        var result = Run(Breakout(true));
        var events = result.Profiles[0].Scenarios;
        Assert.Equal(2, events.Count);
        Assert.All(events, e => Assert.True(e.OrderingUnresolved));
        Assert.Empty(result.DirectionsC);
    }

    [Theory]
    [InlineData(false, H4ResearchDirection.Buy)]
    [InlineData(true, H4ResearchDirection.Sell)]
    public void StrictLossPreservesHistoryAndDoesNotCreateAReversal(bool mirror, H4ResearchDirection side)
    {
        var result = Run(Rising(2, mirror));
        var profile = result.Profiles[0];
        Assert.Equal(side, profile.Control.Evidence.ConfirmedStructureDirection);
        Assert.Equal(H4StructuralValidity.Broken, profile.Validity);
        Assert.Equal("synthetic/9", profile.Protection!.InvalidatingCandleId);
        Assert.Equal(End, profile.Protection.InvalidatedByUtc);
        Assert.Equal("human_validation_required", profile.Protection.StructuralPriceAssessment);
        Assert.Equal(H4SupportFamily.HistoricalStructure,
            Assert.Single(profile.Contributions, c => c.RemovedInC).Family);
        Assert.Contains(side, result.DirectionsB);
        Assert.Equal(result.Control.Directions, result.DirectionsB);
        Assert.All(result.DirectionsC, direction => Assert.Contains(direction, result.DirectionsB));
        Assert.Contains(profile.Scenarios, e => e.ObservedBreakout && e.Event.Direction != side);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void EqualityAndWickAlonePreserveProtection(int close)
    {
        var profile = Run(Rising(close)).Profiles[0];
        Assert.Equal(H4StructuralValidity.Intact, profile.Validity);
        Assert.Null(profile.Protection!.InvalidatedByUtc);
        Assert.DoesNotContain(profile.Scenarios, e => e.ObservedBreakout && e.AtLatestClose);
    }

    [Fact]
    public void ReturningInsideDoesNotRestoreTheSameBrokenPair()
    {
        var rows = Rising(2).Append(Bar(10, 12, 1, 9)).ToArray();
        var at = End.AddHours(4);
        var episode = NasdaqH4DirectionalCompatibility.EvaluateCore(at, Clock, rows, "fixture-source",
            null, false, rows[0].Observation.Candle.OpenTimeUtc);
        var result = NasdaqH4ScenarioValidity.Evaluate("fixture", Day, episode, at);
        var profile = result.Profiles[0];
        Assert.Equal(H4StructuralValidity.Broken, profile.Validity);
        Assert.Equal(End, profile.Protection!.InvalidatedByUtc);
        Assert.Contains(profile.Scenarios, e => e.ObservedBreakout && !e.AtLatestClose);
        Assert.Contains(profile.Scenarios, e => e.Event.Kind == H4CausalContextKind.DelayedFakeout);
    }

    [Fact]
    public void GapsDuplicatesAndUnavailableRightFlanksStayExplicit()
    {
        var rows = Breakout();
        var gap = Run(rows[..9]);
        Assert.Single(gap.MissingOpensUtc);
        Assert.Empty(gap.Profiles);
        Assert.Equal(H4Compatibility.InsufficientCoverage, gap.ProbeC);
        var duplicate = Run(rows.Append(rows[5]));
        Assert.Single(duplicate.DuplicateOpensUtc);
        Assert.Empty(duplicate.Profiles);
        rows[8] = Bar(8, 17, 5);
        rows[9] = Bar(9, 18, 5);
        var profile = Run(rows).Profiles[0];
        Assert.Contains(profile.Control.Evidence.ProvisionalReferences, p => p.ExtremeOpenUtc == End.AddHours(-4));
        Assert.DoesNotContain(profile.Scenarios, e => e.Event.Reference.ExtremeOpenUtc == End.AddHours(-4));
    }

    [Fact]
    public void QueryCannotSelectEvidenceFromTheFutureOrMutateTheControl()
    {
        var rows = Breakout();
        var frozen = NasdaqH4DirectionalCompatibility.Evaluate(End, Clock, rows, "fixture-source");
        var original = JsonSerializer.Serialize(frozen);
        var at = End.AddMinutes(30);
        var probe = new NasdaqH4DirectionProbe(H4ResearchDirection.Sell, at, "visible-side");
        var before = NasdaqH4ScenarioValidity.Evaluate("fixture", Day, frozen, End, probe);
        var after = NasdaqH4ScenarioValidity.Evaluate("fixture", Day, frozen, at, probe);
        Assert.Null(before.VisibleProbe);
        Assert.Equal(probe, after.VisibleProbe);
        Assert.Equal(JsonSerializer.Serialize(before.Profiles), JsonSerializer.Serialize(after.Profiles));
        Assert.Equal(original, JsonSerializer.Serialize(frozen));
        Assert.Equal(JsonSerializer.Serialize(before), JsonSerializer.Serialize(Run(rows.Append(Bar(10, 20, 1)))));
        Assert.Equal(JsonSerializer.Serialize(before), JsonSerializer.Serialize(Run(rows)));
        Assert.Throws<ArgumentException>(() => NasdaqH4ScenarioValidity.Evaluate("fixture", Day, frozen, End.AddTicks(-1)));
    }

    [Fact]
    public void AttributionRequiresIndependentSurvivingEvidence()
    {
        var lost = new H4SupportContribution(H4SupportFamily.HistoricalStructure, H4ResearchDirection.Buy, true, true);
        var other = new H4SupportContribution(H4SupportFamily.Persistence, H4ResearchDirection.Sell, false, false);
        var live = new H4SupportContribution(H4SupportFamily.Persistence, H4ResearchDirection.Buy, false, false);
        Assert.Equal(H4ConflictOrigin.RemovedByStructuralInvalidation, NasdaqH4ScenarioValidity.Attribute([lost, other]));
        Assert.Equal(H4ConflictOrigin.Concurrent, NasdaqH4ScenarioValidity.Attribute([lost, other, live]));
        Assert.Equal(H4ConflictOrigin.Unresolved,
            NasdaqH4ScenarioValidity.Attribute([lost, other, live with { IndependenceUnresolved = true }]));
    }
}
