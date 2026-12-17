using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqCausalCandidateValidityTests
{
    private static readonly DateOnly Day = new(2026, 7, 8);
    private static readonly DateTimeOffset Open = new(2026, 7, 8, 13, 30, 0, TimeSpan.Zero);

    private static NasdaqFollowUpCut Cut(int minute, bool high = false, int confirm = 30, int opposite = 105,
        string? omit = null, string? late = null)
    {
        NasdaqObservedCandle Change(NasdaqObservedCandle row)
        {
            var c = row.Candle;
            var start = (int)(c.OpenTimeUtc - Open).TotalMinutes;
            if (start < 5) return row;
            var low = (start / 5) switch { 1 => 88, 2 => 86, 3 => 87, 4 => 86, _ => 95 };
            var last = c.CloseTimeUtc == Open.AddMinutes(confirm) ? 108 : 100;
            var top = Math.Max(start < 10 ? opposite : 105, last);
            var changed = new Candle(c.ProviderId, c.Symbol, c.Timeframe, c.OpenTimeUtc, c.CloseTimeUtc,
                100, high ? 200 - low : top, high ? 200 - top : low, high ? 200 - last : last, null);
            return row with { Candle = changed, AvailableAtUtc = row.EvidenceId == late ?
                Open.AddMinutes(minute + 1) : row.AvailableAtUtc };
        }
        var rows = NasdaqCausalCrossingM5BindingTests.Fixture(high, crossing: 1,
            close: confirm == 5 ? 108 : 100, duration: Math.Max(35, minute))
            .Where(r => r.EvidenceId != omit).Select(Change);
        return NasdaqCrossingConfirmationFollowUp.Evaluate(Day, Open.AddMinutes(minute), minute, high ? "AH" : "AL",
            new("oanda-global-markets-mt5-demo"), new("US100"), rows, "fixture");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyStrictNewExtremesReplaceBeforeConfirmation(bool high)
    {
        var cuts = Enumerable.Range(1, 6).Select(i => Cut(i * 5, high)).ToArray();
        var report = NasdaqCausalCandidateValidity.Compare(Day, cuts);
        Assert.Equal("BranchesComplete", report.Stop);
        Assert.Equal(new[] { false, true, true, false, false, false }, report.Transitions.Select(t => t.Replaced));
        Assert.Equal(new[] { false, true, true, true, true, false }, report.Transitions.Select(t => t.ExceedsOriginal));
        Assert.All(report.Transitions, t =>
        {
            Assert.Equal(Open, t.A.Anchor.Candle.OpenTimeUtc);
            Assert.Equal("unresolved", t.Validity);
            Assert.Equal(Open.AddMinutes(1), t.A.FreezeUtc);
        });
        var final = report.Transitions[^1];
        Assert.Equal(Open.AddMinutes(10), final.B.Anchor.Candle.OpenTimeUtc);
        Assert.Equal(Open.AddMinutes(15), final.B.FreezeUtc);
        Assert.All(final.B.References, r => Assert.Equal(Open.AddMinutes(10), r.SelectedAtUtc));
        Assert.True(final.B.Compatible);
        Assert.True(final.A.Compatible);
        Assert.False(report.GrantsStrategicProgression);
        var prefix = NasdaqCausalCandidateValidity.Compare(Day, cuts.Take(3));
        Assert.Equal(JsonSerializer.Serialize(prefix.Transitions), JsonSerializer.Serialize(report.Transitions.Take(3)));
    }

    [Fact]
    public void ConfirmationStopsReplacementAndConcurrentEvidenceDoesNotChooseOrder()
    {
        var earlier = NasdaqCausalCandidateValidity.Compare(Day, [Cut(5, confirm: 5), Cut(10, confirm: 5)]);
        Assert.True(Assert.Single(earlier.Transitions).B.Compatible);
        var concurrent = NasdaqCausalCandidateValidity.Compare(Day, [Cut(5), Cut(10, confirm: 10)]);
        Assert.Equal("MaterialEventsAtSameCut", concurrent.Transitions[^1].B.State);
        Assert.False(concurrent.Transitions[^1].Replaced);
    }

    [Fact]
    public void TargetContactRequiresAnEstablishedTargetAndOppositeEvidenceIsRetained()
    {
        var first = Cut(5);
        var level = first.Tracking!.References.Single(r => r.Reference.Category == "AH").Reference;
        var touch = Cut(10, opposite: 150);
        var target = new NasdaqConditionalLifecycleTarget(level.Price, [level], first.AsOfUtc);
        var hit = NasdaqCausalCandidateValidity.Compare(Day, [first, touch], target).Transitions[^1];
        Assert.True(hit.Invalidation.Confirmed);
        Assert.Equal("Invalidated", hit.C.State);
        Assert.Equal("1/5", hit.Invalidation.Evidence!.EvidenceId);
        var unselected = NasdaqCausalCandidateValidity.Compare(Day, [first, touch]).Transitions[^1];
        Assert.Equal("unresolved", unselected.Validity);
        var opposite = NasdaqCausalCandidateValidity.Compare(Day, [first, Cut(10, opposite: 151)]).Transitions[^1];
        Assert.Contains("AH", opposite.Invalidation.References);
        Assert.False(opposite.Invalidation.Confirmed);
    }

    [Fact]
    public void MissingOrLateEvidenceAndExclusiveBoundaryBlockTheComparison()
    {
        foreach (var unavailable in new[] { Cut(10, omit: "1/6"), Cut(10, late: "5/5") })
            Assert.Equal("InsufficientCoverage", NasdaqCausalCandidateValidity.Compare(Day, [Cut(5), unavailable]).Stop);
        Assert.Equal("ExclusiveWindowEnd", NasdaqCausalCandidateValidity.Compare(Day, [Cut(180)]).Stop);
        var comparison = NasdaqTradingWindowAlignment.Evaluate(Open.AddMinutes(150), Open.AddMinutes(150));
        Assert.False(comparison.PublishedRuntime!.WithinNewSetupAndEntryTimeWindow);
        Assert.True(comparison.Candidate!.WithinNewSetupAndEntryTimeWindow);
    }
}
