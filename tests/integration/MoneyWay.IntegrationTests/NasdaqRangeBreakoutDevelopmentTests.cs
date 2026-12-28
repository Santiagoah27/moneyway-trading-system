using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void RangeBreakoutDevelopment()
    {
        const string folder = "nasdaq-range-breakout-continuation-v1/";
        Read(Document(folder + "protocol.md"), "6ad18983c0a77122fbb7446faf2df1947c7a02327fcc23449cfc62bd39481221");
        var dates = new HashSet<DateOnly>();
        var lines = new List<string>();
        foreach (var (market, horizon) in V5Sessions())
        {
            var day = market.Day;
            Assert.True(dates.Add(day));
            Assert.NotEqual(new DateOnly(2026, 9, 8), day);
            BreakoutReport Run(DateTimeOffset at) => NasdaqRangeBreakout.Replay(market, at,
                ctx => NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, ctx, market.PacketSha256));
            var r = Run(horizon);
            var decision = r.Decision;
            Assert.False(r.EntryAuthorized || r.BrokerExecution || r.CanonicalAdmissionPermitted || r.OperationalSignal);
            Assert.Null(r.NetR);
            var end = NasdaqRetrospectiveScope.Preparation(day).AddHours(3);
            Assert.True(decision.AsOfUtc < end);
            Assert.Equal(decision.Reserved, r.Outcome != null);
            Assert.True(decision.Range.Width > 0);
            Assert.Equal(end, decision.Range.ExclusiveEnd);
            if (decision.Signal is { } signal)
            {
                Assert.InRange(signal.CrossAvailable, signal.At.AddMinutes(-4), signal.At);
                Assert.Equal(0, signal.At.Minute % 5);
                Assert.True(signal.Buy ? signal.Close > decision.Range.High : signal.Close < decision.Range.Low);
                Assert.Equal(signal.At, decision.Context!.Cross.AsOfUtc);
                Assert.Equal(signal.Key, decision.Context.Key);
                Assert.All(decision.Target!.Available, t => Assert.True(t <= signal.At));
                if (decision.Protection!.Status == "Active")
                {
                    var pivot = decision.Protection.Pivot!;
                    var previous = decision.Protection.Previous!;
                    Assert.True(previous.ConfirmedAtUtc < pivot.ConfirmedAtUtc && pivot.ConfirmedAtUtc <= signal.At);
                    Assert.True(signal.Buy ? previous.Price < pivot.Price && pivot.Price < signal.Close :
                        previous.Price > pivot.Price && pivot.Price > signal.Close);
                }
                var prefix = Run(signal.At);
                Assert.Equal(JsonSerializer.Serialize(decision, Json), JsonSerializer.Serialize(prefix.Decision, Json));
                Assert.Null(prefix.Outcome?.EntryUtc);
                Assert.Null(Run(signal.At.AddMinutes(-1)).Decision.Signal);
            }
            if (r.Outcome?.EntryUtc is { } entry)
            {
                Assert.Equal(decision.AsOfUtc.AddMinutes(1), entry);
                Assert.Equal(entry.AddMinutes(1), r.Outcome.EntryEvidenceCloseUtc);
                Assert.True(entry < end && r.Outcome.EntryEvidenceCloseUtc <= horizon);
                Assert.NotNull(r.Excursion);
                Assert.NotEmpty(r.Outcome.TargetReferenceIds);
                Assert.NotNull(r.Outcome.StopPivotId);
                Assert.True(r.Outcome.GrossR.HasValue ==
                    (r.Outcome.Status is NasdaqResearchTradeStatus.TakeProfit or NasdaqResearchTradeStatus.StopLoss));
            }
            lines.Add(JsonSerializer.Serialize(r, Json));
        }
        Assert.Equal(75, dates.Count);
        var text = string.Join('\n', lines) + "\n";
        var bytes = Encoding.UTF8.GetBytes(text);
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        output.WriteLine(hash);
        var path = Document(folder + "development.ndjson");
        if (Environment.GetEnvironmentVariable("MONEYWAY_BREAKOUT_EXPORT") == "1" && !File.Exists(path))
        {
            using var file = new FileStream(path, FileMode.CreateNew);
            file.Write(bytes);
        }
        else Assert.Equal(Read(path, hash), text);
    }
}
