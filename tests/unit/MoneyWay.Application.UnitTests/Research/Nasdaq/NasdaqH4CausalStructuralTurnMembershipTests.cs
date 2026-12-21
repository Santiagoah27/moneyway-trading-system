using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using Engine = MoneyWay.Application.Research.Nasdaq.NasdaqH4CausalStructuralTurnMembership;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqH4CausalStructuralTurnMembershipTests
{
    private static readonly DateTimeOffset End = new(2026, 10, 7, 13, 0, 0, TimeSpan.Zero);
    private static NasdaqH4Source Bar(int i, int open, int high, int low, int close, bool sell = false)
    {
        if (sell) (open, high, low, close) = (30 - open, 30 - low, 30 - high, 30 - close);
        var time = End.AddHours((i - 10) * 4);
        var candle = new Candle(new("oanda-global-markets-mt5-demo"), new("US100"),
            new(4, TimeframeUnit.Hour), time, time.AddHours(4), open, high, low, close, null);
        return new(time.AddHours(3).ToUnixTimeSeconds(), new(candle, candle.CloseTimeUtc, $"row/{i}"));
    }

    private static NasdaqH4Source[] Pattern(bool sell = false, int test = 10) =>
    [
        Bar(0, 9, 11, 8, 9, sell), Bar(1, 9, 11, 8, 9, sell),
        Bar(2, 12, 15, 9, 13, sell), Bar(3, 12, 13, 7, 10, sell),
        Bar(4, 10, 11, 6, 10, sell), Bar(5, 10, 12, 5, 11, sell),
        Bar(6, 11, 12, 8, 12, sell), Bar(7, 12, 17, 8, 16, sell),
        Bar(8, 12, 13, 4, test, sell), Bar(9, 12, 13, 6, 12, sell)
    ];

    private static H4TurnReport Run(IEnumerable<NasdaqH4Source> source) =>
        Engine.Evaluate("synthetic", new(2026, 10, 7), NasdaqH4DirectionalCompatibility.Evaluate(
            End, H4ClockBasis.DevelopmentNominalPlusThree, source, "fixture"), End);

    private static H4TurnEvidence Turn(H4TurnReport report) => Assert.Single(report.Turns,
        t => t.Pivot == 2 && t.Break == 7 && report.Baseline.Links[t.Link].Profile == 1);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ClosedMembersAndTerminalWickHaveSeparateOwners(bool sell)
    {
        var rows = Pattern(sell);
        var evidence = Turn(Run(rows));
        Assert.Equal(H4Membership.Unique, evidence.Membership);
        Assert.True(evidence.Live);
        var route = Assert.Single(evidence.Routes);
        Assert.Equal(new[] { 3, 4 }, route.Turn.Members);
        Assert.Equal(new[] { 3, 4 }, route.Turn.BodyOwners);
        Assert.Equal(new[] { 5 }, route.Turn.AnchorOwners);
        Assert.Equal(sell ? 20 : 10, route.Turn.StructuralPrice);
        Assert.Equal(sell ? 25 : 5, route.Turn.ProtectionAnchor);
        Assert.Equal(rows[7].Observation.AvailableAtUtc, evidence.AvailableUtc);
        Assert.Equal(rows[5].Observation.AvailableAtUtc, route.Turn.KnownUtc);
        Assert.Null(route.BodyLoss);
        Assert.Null(route.WickLoss);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LossIsStrictAndARecoveryDoesNotReactivateOrReverse(bool sell)
    {
        var report = Run(Pattern(sell, 9));
        var evidence = Turn(report);
        Assert.Equal(8, evidence.Selected!.BodyLoss);
        Assert.Null(evidence.Selected.WickLoss);
        Assert.False(evidence.Live);
        Assert.Empty(report.E);
        Assert.False(report.CanonicalAdmissionPermitted || report.OperationalSignal || report.GrantsStrategicProgression);
    }

    [Fact]
    public void OverlapAlternativesArePreservedWithoutVoting()
    {
        var rows = Pattern();
        rows[1] = Bar(1, 9, 11, 8, 11);
        rows[2] = Bar(2, 10, 15, 9, 13);
        rows[3] = Bar(3, 13, 13, 7, 12);
        var result = Turn(Run(rows));
        Assert.Equal(H4Membership.Multiple, result.Membership);
        Assert.Contains(result.Routes, r => r.Origin.Members.SequenceEqual([2, 3]));
        Assert.Contains(result.Routes, r => r.Origin.Members.Contains(1) && !r.Origin.Members.Contains(3));
        Assert.Null(result.Selected);
    }

    [Fact]
    public void EqualityAtOpenIsVisibleButOneTickLaterCannotEnter()
    {
        var rows = Pattern();
        NasdaqH4Source Delay(DateTimeOffset at) =>
            rows[6] with { Observation = rows[6].Observation with { AvailableAtUtc = at } };
        var boundary = rows[7].Observation.Candle.OpenTimeUtc;
        rows[6] = Delay(boundary);
        Assert.True(Turn(Run(rows)).Live);
        rows[6] = Delay(boundary.AddTicks(1));
        Assert.Equal(H4Membership.NotAvailable, Turn(Run(rows)).Membership);
        rows[6] = Delay(End.AddTicks(1));
        Assert.Empty(Run(rows).Turns);
    }

    [Fact]
    public void NoCorrectionBeforeBreakCannotBeRepairedByLaterBearishBody()
    {
        var rows = Pattern();
        rows[3] = Bar(3, 10, 13, 7, 10);
        Assert.Equal("NoCorrectiveCloseBeforeBreak", Turn(Run(rows)).Uncertainty);
        rows[3] = Bar(3, 12, 13, 7, 10);
        rows[6] = Bar(6, 11, 14, 8, 14);
        Assert.Contains(Turn(Run(rows)).Rejections, r => r.Reason == "EarlierBodyBreak");
    }

    [Fact]
    public void MigrationPrecedesOrdinaryRebuildAndDirectionalCollisionOwnsItsCandle()
    {
        var rows = Pattern();
        rows[6] = Bar(6, 11, 12, 3, 11);
        var rebuilt = Turn(Run(rows));
        Assert.All(rebuilt.Routes, r =>
        {
            Assert.Equal("009RebuiltCandidate", r.Route);
            Assert.Contains(6, r.Turn.Members);
            Assert.DoesNotContain(7, r.Turn.Members);
            Assert.Null(r.FirstTurn);
        });
        Assert.NotEmpty(rebuilt.Routes);
        rows[7] = Bar(7, 12, 17, 2, 16);
        var collision = Assert.Single(Turn(Run(rows)).Routes);
        Assert.Equal("007Directional", collision.Route);
        Assert.Equal(new[] { 7 }, collision.Turn.Members);
    }

    [Fact]
    public void FutureSuffixAndEnumerationCannotChangeFrozenOutput()
    {
        var rows = Pattern();
        var expected = JsonSerializer.Serialize(Run(rows));
        Assert.Equal(expected, JsonSerializer.Serialize(Run(rows.Reverse())));
        Assert.Equal(expected, JsonSerializer.Serialize(Run(rows.Append(Bar(10, 10, 20, 1, 1)))));
        foreach (var missing in new[] { rows.Skip(1), rows.Append(rows[1]) })
        {
            var blocked = Run(missing);
            Assert.Equal(H4Compatibility.InsufficientCoverage, blocked.ProbeF);
            Assert.Empty(blocked.Turns);
        }
    }

    [Fact]
    public void EquivalenceInclusionPartialOverlapAndIndependentOppositionRemainDistinct()
    {
        var report = Run(Pattern());
        var first = Turn(report);
        var route = first.Selected!;
        H4TurnEvidence Variant(int index, int[] members) => first with
        {
            Link = index, Routes = [route with { Turn = route.Turn with { Members = members } }]
        };
        var other = first with { Link = 4, Direction = H4ResearchDirection.Sell, Pivot = 12, Break = 17,
            Routes = [route with { EvidenceStart = 10, Origin = route.Origin with { Members = [12] },
                Turn = route.Turn with { Members = [13, 14], AnchorOwners = [15] } }] };
        H4TurnEvidence[] turns = [Variant(0, [3, 4]), Variant(1, [3, 4]), Variant(2, [3, 4, 5]),
            Variant(3, [4, 5]), other];
        var edges = Engine.Relate(turns);
        Assert.Contains(edges, e => e.Relation == H4TurnRelation.Equivalent);
        Assert.Contains(edges, e => e.Relation == H4TurnRelation.Inclusion && e.Outer == 2);
        Assert.Contains(edges, e => e.Relation == H4TurnRelation.Partial);
        var result = report with { Turns = turns, Edges = edges };
        Assert.True(result.IndependentOpposition);
        Assert.Equal(H4Compatibility.ConflictingEvidence, result.ProbeF);
    }
}
