using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqStructuralEqualityAuditTests
{
    private static readonly DateTimeOffset Open = new(2026, 7, 8, 13, 30, 0, TimeSpan.Zero);

    private static NasdaqIntegratedPrefix Frame(bool high, int minute, int close = 100)
    {
        var at = Open.AddMinutes(minute);
        NasdaqH4DirectionReport Context(DateTimeOffset t) => NasdaqH4DirectionalCompatibility.Evaluate(t,
            H4ClockBasis.DevelopmentNominalPlusThree, [], "fixture");
        var rows = NasdaqCausalCrossingM5BindingTests.Fixture(high, close: close, duration: 15).ToArray();
        return new(new(2026, 7, 8), at, minute, NasdaqIntegratedCoverage.StrictDevelopment, "fixture",
            rows, Context(Open.AddMinutes(-30)), Context(at), Context(at));
    }

    [Fact]
    public void PivotConfirmationTimeControlsOrderingEvenForOlderSource()
    {
        var hit = Frame(false, 5).Rows.Single(r => r.EvidenceId == "1/0").Candle;
        StructuralTiming At(DateTimeOffset? confirmed) => NasdaqStructuralEqualityAudit.Classify(confirmed, hit);
        Assert.Equal(StructuralTiming.Missing, At(null));
        Assert.Equal(StructuralTiming.StrictlyEarlier, At(Open.AddTicks(-1)));
        Assert.Equal(StructuralTiming.BoundaryEquality, At(Open));
        Assert.Equal(StructuralTiming.Overlap, At(Open.AddSeconds(1)));
        Assert.Equal(StructuralTiming.Overlap, At(hit.CloseTimeUtc));
        Assert.Equal(StructuralTiming.Later, At(hit.CloseTimeUtc.AddTicks(1)));
    }

    [Theory]
    [InlineData(false, "AL")]
    [InlineData(true, "AH")]
    public void OnlySubsequentClosedConfirmationIsDocumentary(bool high, string lane)
    {
        StructuralEqualitySnapshot Read(NasdaqIntegratedPrefix p) => NasdaqStructuralEqualityAudit.Evaluate(p, lane);
        Assert.Equal("SameAnchorConfirmation", Read(Frame(high, 10, 108)).State);
        var p = Frame(high, 5);
        var rows = p.Rows.Select(r =>
        {
            if (r.EvidenceId is not ("5/5" or "1/9")) return r;
            var c = r.Candle;
            return r with { Candle = new Candle(c.ProviderId, c.Symbol, c.Timeframe, c.OpenTimeUtc, c.CloseTimeUtc,
                100, high ? 105 : 108, high ? 92 : 95, high ? 92 : 108, null) };
        }).ToArray();
        var first = Read(p);
        Assert.Equal("WaitingForConfirmation", first.State);
        Assert.Equal(JsonSerializer.Serialize(first), JsonSerializer.Serialize(Read(p with { Rows = rows })));
        var later = Read(Frame(high, 10) with { Rows = rows });
        Assert.Equal("ProspectiveDocumentaryConfirmation", later.State);
        Assert.Equal(Open.AddMinutes(10), later.Diagnostic.ConfirmationSupportingCutUtc);
        Assert.Equal(JsonSerializer.Serialize(first.Families), JsonSerializer.Serialize(later.Families));
        Assert.Null(later.Baseline.StructuralEvidence);
        Assert.False(later.GrantsStrategicProgression || later.CanonicalAdmissionPermitted || later.RetroactiveEligibility);
    }

    [Fact]
    public void MissingOrDelayedHistoryCannotRepairEquality()
    {
        var p = Frame(false, 10);
        string State(NasdaqObservedCandle[] rows) => NasdaqStructuralEqualityAudit.Evaluate(p with { Rows = rows }, "AL").State;
        Assert.Equal("MissingAnchorOrCrossing", State(p.Rows.Where(r => r.EvidenceId != "5/-5").ToArray()));
        Assert.Equal("OutsideNominalEquality", State(p.Rows.Select(r => r.EvidenceId == "5/-5"
            ? r with { AvailableAtUtc = Open.AddSeconds(1) } : r).ToArray()));
        Assert.Equal("LateEvidence", State(p.Rows.Select(r => r.EvidenceId == "5/0"
            ? r with { AvailableAtUtc = Open.AddMinutes(6) } : r).ToArray()));
        Assert.Throws<ArgumentException>(() => NasdaqStructuralEqualityAudit.Evaluate(Frame(false, 6), "AL"));
    }
}
