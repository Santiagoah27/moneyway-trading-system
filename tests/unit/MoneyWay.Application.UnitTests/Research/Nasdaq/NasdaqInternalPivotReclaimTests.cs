using System.Text.Json;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqStructuralResumption;
using Candidate = MoneyWay.Application.Research.Nasdaq.NasdaqInternalPivotReclaim;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public class NasdaqInternalPivotReclaimTests
{
    private static readonly DateOnly Day = new(2019, 1, 8);
    private static DateTimeOffset At(int i) => new DateTimeOffset(2019, 1, 8, 7, 0, 0, TimeSpan.Zero).AddMinutes(i);

    private static Pair Row(int i, decimal o = 100, decimal h = 101, decimal l = 99, decimal c = 100, bool gap = false)
    {
        Candle Side(decimal volume) => new(Source, Instrument, Minute, At(i), At(i+1), o, h, l, c, volume);
        return new(Side(1), Side(gap ? 0 : 1));
    }

    private static Pair[] Sample(int n = 390)
    {
        var rows = Enumerable.Range(0, 1320).Select(i => Row(i)).ToArray();
        rows[n-25] = Row(n-25, h: 105);
        rows[n-20] = Row(n-20, l: 95);
        rows[n-15] = Row(n-15, h: 110);
        rows[n-10] = Row(n-10, l: 97);
        rows[n] = Row(n, 108, 109, 104, 105);
        rows[n+1] = Row(n+1, 104, 104, 101, 102);
        rows[n+2] = Row(n+2, 103, 106, 100, 101);
        rows[n+3] = Row(n+3, 101, 103, 98, 99);
        rows[n+4] = Row(n+4, 99, 108, 98, 107);
        rows[n+5] = Row(n+5, 107, 108, 106, 108);
        rows[n+6] = Row(n+6, 108, 109.5m, 107, 109.5m);
        rows[n+7] = Row(n+7, 109, 109, 108, 109);
        rows[n+8] = Row(n+8, 109, 111, 108, 110);
        return rows;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EarlierInternalBreakKeepsBracketAndOriginalDelay(bool sell)
    {
        var rows = Sample();
        if (sell) rows = rows.Select((r,i) => Row(i, 200-r.Bid.Open, 200-r.Bid.Low, 200-r.Bid.High, 200-r.Bid.Close)).ToArray();
        var original = Replay(Day, rows, At(1320));
        var trial = Candidate.Replay(Day, rows, At(1320));
        var pivot = Assert.IsType<Candidate.InternalEvidence>(trial.Internal);
        Assert.Equal(At(392), pivot.ExtremeOpenUtc);
        Assert.Equal(At(394), pivot.ConfirmedUtc);
        Assert.Equal(At(395), pivot.BrokenUtc);
        Assert.Equal(sell ? 94m : 106m, pivot.Price);
        var result = trial.Result;
        Assert.Equal(At(398), original.Trade!.EntryUtc);
        Assert.Equal(At(396), result.Trade!.EntryUtc);
        Assert.Equal(At(397), result.Trade.EntryEvidenceCloseUtc);
        Assert.Equal(original.References.ToArray(), result.References.ToArray());
        Assert.Equal(original.Trade.Target, result.Trade.Target);
        Assert.Equal(original.Trade.Stop, result.Trade.Stop);
        Assert.Single(result.Events, e => e.Rule == "Reserve");
        Assert.Null(Candidate.Replay(Day, rows, At(394)).Internal);
        Assert.Null(Candidate.Replay(Day, rows, At(396)).Result.Trade);
        foreach (var n in new[] { 393, 394, 395, 396, 397, 399 })
            Assert.Equal(JsonSerializer.Serialize(Candidate.Replay(Day, rows[..n], At(n))),
                JsonSerializer.Serialize(Candidate.Replay(Day, rows, At(n))));
        Assert.Equal(pivot, Candidate.Replay(Day, rows, At(395)).Internal);
    }

    [Theory]
    [InlineData("both")]
    [InlineData("dual")]
    [InlineData("tie")]
    [InlineData("gap")]
    [InlineData("contact")]
    [InlineData("noPivot")]
    public void OriginalRemainsIdenticalIfNoAdmissibleEarlierBreak(string kind)
    {
        var rows = Sample();
        switch (kind)
        {
            case "both": rows[394] = Row(394, 99, 109.5m, 98, 109.5m); break;
            case "dual": rows[392] = Row(392, 103, 106, 97.5m, 101); break;
            case "tie": rows[391] = Row(391, 104, 106, 101, 102); break;
            case "gap": rows[393] = Row(393, gap: true); break;
            case "contact": rows[394] = Row(394, 99, 110, 98, 107); break;
            case "noPivot": rows[392] = Row(392, 103, 103, 100, 101); break;
        }
        var trial = Candidate.Replay(Day, rows, At(1320));
        Assert.Null(trial.Internal);
        Assert.Equal(JsonSerializer.Serialize(Replay(Day, rows, At(1320))), JsonSerializer.Serialize(trial.Result));
    }

    [Fact]
    public void EqualCloseWaitsAndOppositeInvalidatesFirstAttempt()
    {
        var rows = Sample();
        rows[394] = Row(394, 99, 108, 98, 106);
        Assert.Null(Candidate.Replay(Day, rows, At(395)).Internal);
        Assert.Equal(At(396), Candidate.Replay(Day, rows, At(396)).Internal!.BrokenUtc);
        rows[395] = Row(395, 106, 107, 103, 104);
        Assert.Equal("TerminalReclaimInterrupted", Candidate.Replay(Day, rows, At(1320)).Result.Reason);
    }

    [Fact]
    public void WaitingContactAndGapsNeverReopenOrBackfill()
    {
        var rows = Sample();
        rows[395] = Row(395, h: 110);
        var cancel = Candidate.Replay(Day, rows, At(1320)).Result;
        Assert.Equal("TargetTouchedBeforeModeledEntry", cancel.Reason);
        Assert.Null(cancel.Trade!.EntryUtc);
        Assert.Single(cancel.Events, e => e.Rule == "Reserve");
        rows = Sample();
        rows[397] = Row(397, gap: true);
        Assert.Equal("Censored", Candidate.Replay(Day, rows, At(1320)).Result.State);
        rows[396] = Row(396, gap: true);
        Assert.Equal("NotEvaluable", Candidate.Replay(Day, rows, At(1320)).Result.State);
    }

    [Fact]
    public void NoSignalAtExclusiveCutoff()
    {
        var trial = Candidate.Replay(Day, Sample(535), At(1320));
        Assert.Null(trial.Internal);
        Assert.Equal("ReclaimExpired", trial.Result.Reason);
        Assert.DoesNotContain(trial.Result.Events, e => e.Rule == "Reserve");
    }
}
