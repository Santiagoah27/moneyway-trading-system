using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqStructuralResumption;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public class NasdaqStructuralResumptionTests
{
    private static readonly DateOnly Day = new(2019, 1, 8);
    private static readonly DateTimeOffset From = new(2019, 1, 8, 7, 0, 0, TimeSpan.Zero);

    private static Pair Row(int i, decimal open = 100, decimal high = 101, decimal low = 99, decimal close = 100,
        bool inactiveAsk = false)
    {
        Candle Side(decimal volume) => new(Source, Instrument, Minute, From.AddMinutes(i), From.AddMinutes(i + 1),
            open, high, low, close, volume);
        return new(Side(1), Side(inactiveAsk ? 0 : 1));
    }

    private static Pair[] Sample(int confirm = 390)
    {
        var rows = Enumerable.Range(0, 1320).Select(i => Row(i)).ToArray();
        rows[confirm - 25] = Row(confirm - 25, high: 105);
        rows[confirm - 20] = Row(confirm - 20, low: 95);
        rows[confirm - 15] = Row(confirm - 15, high: 110);
        rows[confirm - 10] = Row(confirm - 10, low: 97);
        rows[confirm] = Row(confirm, 101, 102, 99, 100);
        rows[confirm + 1] = Row(confirm + 1, 100, 104, 99, 103);
        rows[confirm + 3] = Row(confirm + 3, 102, 111, 98, 100);
        return rows;
    }

    private static Assessment Run(Pair[] rows, int n = 1320) => Replay(Day, rows, From.AddMinutes(n));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConfirmationDelayAndEvidenceAreCausal(bool sell)
    {
        var rows = Sample();
        if (sell)
            rows = rows.Select((x, i) => Row(i, 200 - x.Bid.Open, 200 - x.Bid.Low, 200 - x.Bid.High, 200 - x.Bid.Close)).ToArray();
        Assert.Equal("StructurePending", Run(rows, 389).Reason);
        Assert.Equal("ReclaimPending", Run(rows, 390).Reason);
        Assert.Null(Run(rows, 393).Trade);
        var result = Run(rows);
        Assert.Equal(From.AddMinutes(392), result.Trade!.AvailableAtUtc);
        Assert.Equal(From.AddMinutes(393), result.Trade.EntryUtc);
        Assert.Equal(From.AddMinutes(394), result.Trade.EntryEvidenceCloseUtc);
        Assert.Equal(sell ? 103 : 97, result.Trade.Stop);
        Assert.Equal(sell ? 90 : 110, result.Trade.Target);
        Assert.Equal(1.6m, result.Trade.GrossR);
        Assert.Equal(0m, result.MaeFloorR);
        Assert.Equal(.8m, result.MaeCeilingR);
        Assert.Equal(result.Trade, Run(rows[..394], 394).Trade);
        Assert.Equal(result.Events.ToArray(), Run(rows, 394).Events.ToArray());
    }

    [Theory]
    [InlineData(385, "TerminalReferenceContact")]
    [InlineData(391, "TerminalReferenceContact")]
    [InlineData(392, "TargetTouchedBeforeModeledEntry")]
    [InlineData(393, "ModeledOpenOutsideBracket")]
    public void ContactBeforeEntryIsTerminal(int i, string reason)
    {
        var rows = Sample();
        rows[i] = Row(i, 110, 110, 100, 108);
        var result = Run(rows);
        Assert.Equal("NoTrade", result.State);
        Assert.Equal(reason, result.Reason);
        Assert.Null(result.Trade?.EntryUtc);
    }

    [Theory]
    [InlineData(385)]
    [InlineData(540)]
    public void OutsideConfirmationWindow(int i) => Assert.Equal("NoStructure", Run(Sample(i)).Reason);

    [Fact]
    public void ExtremeTieAndDualBreakSequence()
    {
        var rows = Sample();
        rows[360] = Row(360, high: 105);
        Assert.Equal("NoStructure", Run(rows).Reason);
        rows = Sample();
        rows[365] = Row(365, high: 105, low: 94);
        Assert.Equal("DualReset", Run(rows).Events.First().Rule);
        Assert.Equal("NoStructure", Run(rows).Reason);
    }

    [Fact]
    public void EqualityWaitsAndFirstOppositeCancelsWithoutRestart()
    {
        var rows = Sample();
        rows[391] = Row(391, 100, 103, 99, 102);
        rows[393] = Row(393, 101, 101, 99, 100);
        rows[394] = Row(394, 100, 105, 99, 104);
        Assert.Equal("TerminalReclaimInterrupted", Run(rows).Reason);
        rows[391] = Row(391, 100, 104, 99, 100);
        rows[392] = Row(392, 100, 105, 99, 104);
        Assert.Equal("TerminalReclaimInterrupted", Run(rows).Reason);
    }

    [Fact]
    public void OpeningAtElevenIsExcludedAndLastPossibleOpenVisibleAtEleven()
    {
        var rows = Sample(535);
        rows[536] = Row(536);
        rows[537] = Row(537, 100, 104, 99, 103);
        rows[538] = Row(538);
        Assert.Equal(From.AddMinutes(539), Run(rows, 540).Trade!.EntryUtc);
        rows[537] = Row(537);
        rows[538] = Row(538, 100, 104, 99, 103);
        Assert.Equal("DelayedOpenOutsideEntryWindow", Run(rows).Reason);
    }

    [Fact]
    public void GapsCannotChangeEarlierOutcomes()
    {
        var rows = Sample();
        rows[394] = Row(394, inactiveAsk: true);
        Assert.Equal("Resolved", Run(rows).State);
        rows[393] = Row(393, high: 104);
        Assert.Equal("Censored", Run(rows).State);
        Assert.Null(Run(rows).Trade!.GrossR);
        rows[393] = Row(393, inactiveAsk: true);
        Assert.Equal("NotEvaluable", Run(rows).State);
        rows[0] = Row(0, inactiveAsk: true);
        Assert.Empty(Run(rows).Events.Skip(1));
        Assert.Equal("NotEvaluable", Run(rows).State);
        rows[0] = Row(1);
        Assert.Throws<InvalidDataException>(() => Run(rows));
    }

    [Fact]
    public void DoubleContactHorizonAndAdverseOpen()
    {
        var rows = Sample();
        rows[393] = Row(393, 102, 110, 97, 100);
        Assert.Equal("Censored", Run(rows).State);
        Assert.Null(Run(rows).Trade!.GrossR);
        rows[393] = Row(393, 102, 104, 99, 100);
        Assert.Equal("Midnight", Run(rows).Reason);
        rows[394] = Row(394, 96, 111, 95, 100);
        Assert.Equal(-1.2m, Run(rows).Trade!.GrossR);
    }
}
