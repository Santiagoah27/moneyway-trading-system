using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqContextualStopComparison;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqContextualStopTests
{
    private static readonly DateTimeOffset Start = new(2026, 7, 21, 13, 0, 0, TimeSpan.Zero);

    private static NasdaqObservedCandle Bar(int i, decimal low, bool sell = false, decimal? body = null,
        decimal high = 150, bool minute = false)
    {
        var end = Start.AddMinutes(5 * i + (minute ? 1 : 5));
        var size = minute ? 1 : 5;
        decimal P(decimal price) => sell ? 200 - price : price;
        var close = body ?? low + 1;
        return new(new(new("oanda-global-markets-mt5-demo"), new("US100"), new(size, TimeframeUnit.Minute),
            end.AddMinutes(-size), end, P(minute ? close - 1 : close), P(sell ? low : high),
            P(sell ? high : low), P(close), null), end, $"M{size}/{i}");
    }

    private static StopResolution Sample(NasdaqObservedCandle[] rows, int count, bool sell = false,
        decimal price = 120, int anchor = 1, bool complete = true)
    {
        var active = rows[anchor];
        var open = active.Candle.OpenTimeUtc;
        return NasdaqContextualStop.Resolve(rows, Bar(count, price - 2, sell, price, minute: true),
            sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish, "fixture", active,
            new(open.AddMinutes(1), open, open, open, complete ? "VerifiedPrefix" : "BoundaryEquality", []));
    }

    private static ContextualStopChoice Pick(StopResolution r, StopArm arm) => r.Choices.Single(x => x.Arm == arm);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ContextComparesBodiesAndProtectsWithWickWithoutUsingTheSweepByDefault(bool sell)
    {
        var rows = new[] { 105, 90, 104, 95, 101 }.Select((p, i) => Bar(i, p, sell)).ToArray();
        var result = Sample(rows, 5, sell);
        var selected = Pick(result, StopArm.C).Pivot!;
        Assert.Equal(sell ? 105 : 95, selected.Price);
        Assert.Equal(rows[3].Candle.OpenTimeUtc, selected.ExtremeOpenUtc);
        Assert.Equal(rows[4].AvailableAtUtc, selected.ConfirmedAtUtc);
        Assert.Equal(selected, Pick(result, StopArm.A).Pivot);
        Assert.Null(Pick(result, StopArm.B2x2).Pivot);
        Assert.False(result.EntryAuthorized || result.CanonicalAdmissionPermitted);
        Assert.Null(result.ExecutablePrice);

        rows[3] = Bar(3, 88, sell, 96);
        var extension = Sample(rows, 5, sell);
        Assert.Null(Pick(extension, StopArm.A).Pivot);
        Assert.Equal(sell ? 112 : 88, Pick(extension, StopArm.C).Pivot!.Price);
        rows[3] = Bar(3, 88, sell, 91);
        Assert.Equal("NoBodyRelation", Pick(Sample(rows, 5, sell), StopArm.C).Reason);
    }

    [Fact]
    public void EqualitySimultaneityAndSharedMembershipCannotBreakATie()
    {
        var rows = new[] { 105, 90, 104, 95, 101 }.Select((p, i) => Bar(i, p)).ToArray();
        rows[3] = Bar(3, 95, high: 160);
        Assert.True(Pick(Sample(rows, 5), StopArm.C).Ambiguous);
        rows[3] = Bar(3, 95, body: 110);
        rows[1] = Bar(1, 90, body: 110);
        rows[2] = Bar(2, 104, body: 110);
        Assert.True(Pick(Sample(rows, 5), StopArm.C).Ambiguous);
        rows[4] = Bar(4, 95);
        Assert.Single(Sample(rows, 5).Profiles[0].Swings);
        Assert.Empty(Sample(rows, 5).Profiles[0].Pending);
        Assert.Equal("IncompleteMemory", Pick(Sample(rows, 5, complete: false), StopArm.C).Reason);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PreviousProtectionNeedsIndependentScaleAndRetestEvidence(bool sell)
    {
        var rows = new[] { 104, 103, 102, 80, 104, 105, 104, 90, 104, 105, 104, 91 }
            .Select((p, i) => Bar(i, p, sell)).ToArray();
        var result = Sample(rows, 12, sell, anchor: 11);
        Assert.Equal(rows[10].AvailableAtUtc, Pick(result, StopArm.D).Pivot!.ConfirmedAtUtc);
        Assert.Equal("OutsideScenario", Pick(result, StopArm.C).Reason);
        Assert.Equal("LatestNotProtective", Pick(Sample(rows, 12, sell, 90, 11), StopArm.D).Reason);
        rows[11] = Bar(11, 97, sell);
        Assert.Equal("NoAnchorRetest", Pick(Sample(rows, 12, sell, anchor: 11), StopArm.D).Reason);
        rows[11] = Bar(11, 84, sell, 89);
        var lost = Sample([.. rows, Bar(12, 101, sell)], 13, sell, anchor: 11);
        Assert.Equal("BrokenMemory", Pick(lost, StopArm.D).Reason);
        Assert.Equal("AllBroken", lost.Profiles[0].Reason);
        Assert.Null(Pick(lost, StopArm.A).Pivot);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PendingIsNotAStopAndFutureBarsCannotChangeTheOriginalSignal(bool sell)
    {
        var rows = new[] { 105, 90, 104, 95, 101 }.Select((p, i) => Bar(i, p, sell)).ToArray();
        var result = Sample(rows, 4, sell);
        var a = Pick(result, StopArm.A);
        Assert.True(a.Pending);
        Assert.Null(a.Pivot);
        Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(Sample(rows[..4], 4, sell)));
        var candles = rows.Select(r => r.Candle).ToArray();
        var end = rows[^1].AvailableAtUtc;
        var late = Later(candles, !sell, sell ? 80 : 120, result.AsOfUtc, end.AddMinutes(1));
        Assert.True(late!.SameSeed);
        Assert.Equal(end, late.At);
        Assert.Null(Later(candles, !sell, sell ? 80 : 120, result.AsOfUtc, end));
        Assert.False(Later(candles, !sell, sell ? 80 : 120, rows[2].AvailableAtUtc, end.AddMinutes(1))!.SameSeed);
        Assert.Null(Pick(Sample(rows, 4, sell), StopArm.C).Pivot);
    }

    [Fact]
    public void DelayedAndMissingEvidenceDoNotCreateProtection()
    {
        var rows = new[] { 105, 90, 104, 95, 101 }.Select((p, i) => Bar(i, p)).ToArray();
        Assert.Throws<ArgumentException>(() => Sample([.. rows[..2], .. rows[3..]], 5));
        rows[4] = rows[4] with { AvailableAtUtc = rows[4].AvailableAtUtc.AddSeconds(30) };
        Assert.Throws<ArgumentException>(() => Sample(rows, 5));
        rows[4] = rows[4] with { AvailableAtUtc = rows[4].AvailableAtUtc.AddMinutes(1) };
        Assert.Throws<ArgumentException>(() => Sample(rows, 5));
    }
}
