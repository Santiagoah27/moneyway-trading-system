using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqH4StructuralReferenceLineageTests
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

    private static NasdaqH4Source[] Pattern(bool mirror = false)
    {
        int[] highs = [11, 11, 15, 12, 12, 12, 12, 17, 13, 13];
        int[] lows = [5, 5, 5, 5, 5, 3, 5, 5, 5, 1];
        return Enumerable.Range(0, 10).Select(i =>
            Bar(i, highs[i], lows[i], i == 7 ? 16 : 9, mirror)).ToArray();
    }

    private static H4LineageReport Run(IEnumerable<NasdaqH4Source> rows) =>
        NasdaqH4StructuralReferenceLineage.Evaluate("fixture", Day,
            NasdaqH4DirectionalCompatibility.Evaluate(End, Clock, rows, "fixture-source"), End);

    private static H4ProtectionLink Link(H4LineageReport r) =>
        Assert.Single(r.Links, l => l.Profile == 1 && l.BreakId == "synthetic/7");

    [Theory]
    [InlineData(false, H4ResearchDirection.Buy)]
    [InlineData(true, H4ResearchDirection.Sell)]
    public void UniqueMemberIsKnownAtBreakWithoutFullTrend(bool mirror, H4ResearchDirection side)
    {
        var r = Run(Pattern(mirror));
        var link = Link(r);
        Assert.Equal(H4LinkState.Live, link.State);
        Assert.Equal(side, link.Direction);
        Assert.True(link.BoundaryEquality);
        Assert.True(r.Control.Profiles[0].BreakoutWithoutCompletePairs ||
            r.Control.Profiles[0].HistoricalStructure.Status == H4ResearchStatus.InsufficientConfirmedPivots);
        var member = Assert.Single(r.Pivots, p => p.Profile == 1 && p.Key == link.ProtectionKey);
        Assert.Equal("synthetic/5", member.EvidenceId);
        Assert.Null(member.StructuralPrice);
        Assert.Equal(link.OpenUtc, member.ConfirmedUtc);
        Assert.Equal(link.CloseUtc, link.ProtectedFromUtc);
        Assert.Contains(r.Pivots, p => p.EvidenceId == "synthetic/9" && p.KnownUtc == null);
        Assert.DoesNotContain(link.Candidates, key => key.StartsWith("synthetic/9/", StringComparison.Ordinal));
        Assert.False(r.GrantsStrategicProgression || r.CanonicalAdmissionPermitted || r.OperationalSignal);
    }

    [Fact]
    public void TwoAlternativesRemainUnselected()
    {
        var rows = Pattern();
        rows[3] = Bar(3, 12, 2);
        var link = Link(Run(rows));
        Assert.Equal(2, link.Candidates.Length);
        Assert.Equal(H4LinkState.MultipleMembers, link.State);
        Assert.Null(link.ProtectedFromUtc);
    }

    [Fact]
    public void DelayedConfirmationNeverRewritesThePriorBreak()
    {
        var rows = Pattern();
        var r = rows[6].Observation;
        rows[6] = rows[6] with { Observation = r with { AvailableAtUtc = r.AvailableAtUtc.AddTicks(1) } };
        var link = Link(Run(rows));
        Assert.Equal(H4LinkState.Excluded, link.State);
        Assert.Empty(link.Candidates);
        Assert.Null(link.ProtectedFromUtc);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(14)]
    public void TouchOrWickCannotValidate(int close)
    {
        var rows = Pattern();
        rows[7] = Bar(7, 17, 5, close);
        Assert.DoesNotContain(Run(rows).Links, l => l.BreakId == "synthetic/7");
    }

    [Theory]
    [InlineData(false, 2, H4LinkState.Broken)]
    [InlineData(true, 2, H4LinkState.Broken)]
    [InlineData(false, 3, H4LinkState.Live)]
    [InlineData(true, 4, H4LinkState.Live)]
    public void StrictLossOnlyAndNoResurrection(bool mirror, int close, H4LinkState state)
    {
        var rows = Pattern(mirror);
        rows[8] = Bar(8, 13, 1, close, mirror);
        var report = Run(rows);
        var link = Link(report);
        Assert.Equal(state, link.State);
        Assert.Equal(state == H4LinkState.Broken ? "synthetic/8" : null, link.LossId);
        if (state == H4LinkState.Broken)
        {
            Assert.Equal(rows[8].Observation.AvailableAtUtc, link.LossKnownUtc);
            Assert.Empty(report.B);
        }
    }

    [Fact]
    public void CompleteWindowOnlyAndStableUnderSuffix()
    {
        var rows = Pattern();
        var before = JsonSerializer.Serialize(Run(rows));
        Assert.Equal(before, JsonSerializer.Serialize(Run(rows.Reverse())));
        Assert.Equal(before, JsonSerializer.Serialize(Run(rows.Append(Bar(10, 18, 1)))));
        foreach (var invalid in new[] { rows.Skip(1), rows.Append(rows[0]) })
        {
            var result = Run(invalid);
            Assert.Equal(H4Compatibility.InsufficientCoverage, result.ProbeC);
            Assert.Empty(result.Links);
        }
    }

    [Fact]
    public void RelationsSeparateDuplicatesNestingAndDisjointOpposition()
    {
        var pivots = new List<H4LineagePivot>();
        var links = new List<H4ProtectionLink>();
        void Add(int n, int start, int finish, int high, int low, bool sell = false)
        {
            var at = End.AddHours(start * 4);
            var close = End.AddHours(finish * 4);
            var a = $"{start}/high";
            var b = $"{start + 1}/low";
            pivots.Add(new(a, n, H4PivotKind.High, high, at, at.AddHours(4), at.AddHours(4), a));
            pivots.Add(new(b, n, H4PivotKind.Low, low, at.AddHours(4), at.AddHours(8), at.AddHours(8), b));
            links.Add(new(n, sell ? b : a, $"close/{finish}", sell ? H4ResearchDirection.Sell : H4ResearchDirection.Buy,
                close.AddHours(-4), close, close, [sell ? a : b], false, H4LinkState.Live, null,
                sell ? a : b, null, null, null));
        }
        Add(1, -30, -12, 20, 1);
        Add(2, -30, -12, 20, 1);
        Add(1, -24, -17, 15, 4);
        Add(1, -8, 0, 13, 2, true);
        var edges = NasdaqH4StructuralReferenceLineage.Relate(pivots, links);
        Assert.Contains(edges, e => e.Duplicate && e.Shared.Length == 2 && !e.Independent);
        Assert.Contains(edges, e => e.Outer == 0 && e.Right == 2);
        Assert.Contains(edges, e => e.Independent && e.Left == 0 && e.Right == 3);
        var report = Run(Pattern()) with { Links = links.ToArray(), Relations = edges };
        Assert.True(report.IndependentOpposition);
        Assert.Equal(H4ConflictOrigin.Concurrent, report.Conflict);
    }
}
