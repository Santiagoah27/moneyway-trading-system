using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void SweepRejectionDevelopment()
    {
        const string folder = "nasdaq-liquidity-sweep-rejection-baseline-v1/";
        Read(Document(folder + "protocol.md"), "2d68fa832bb25600caac7a931f951485227cb2f136eb8bebd0d928ef4a52a2b2");
        var dates = new HashSet<DateOnly>();
        var lines = new List<string>();
        foreach (var (market, horizon) in V5Sessions())
        {
            var day = market.Day;
            Assert.True(dates.Add(day));
            Assert.NotEqual(new DateOnly(2026, 9, 8), day);
            SweepReport Run(DateTimeOffset at) => NasdaqSweepRejection.Replay(market, at,
                ctx => NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, ctx, market.PacketSha256));
            var r = Run(horizon);
            var decision = r.Decision;
            Assert.False(r.EntryAuthorized || r.BrokerExecution || r.CanonicalAdmissionPermitted || r.OperationalSignal);
            Assert.Null(r.NetR);
            var end = NasdaqRetrospectiveScope.Preparation(day).AddHours(3);
            Assert.True(decision.AsOfUtc < end);
            Assert.Equal(decision.Geometry, r.Outcome != null);
            if (decision.Return is { } signal)
            {
                var take = decision.Take!;
                Assert.True(signal.At > take.Available);
                Assert.Equal(0, signal.At.Minute % 5);
                Assert.NotEmpty(signal.ExtremeIds);
                Assert.True(take.Category == "LH"
                    ? signal.Stop > take.Level && take.Level > signal.Close
                    : signal.Stop < take.Level && take.Level < signal.Close);
                var prefix = Run(signal.At);
                Assert.Equal(JsonSerializer.Serialize(decision, Json), JsonSerializer.Serialize(prefix.Decision, Json));
                Assert.Null(prefix.Outcome?.EntryUtc);
                Assert.Null(Run(signal.At.AddMinutes(-1)).Decision.Return);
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
        if (Environment.GetEnvironmentVariable("MONEYWAY_SWEEP_EXPORT") == "1" && !File.Exists(path))
        {
            using var file = new FileStream(path, FileMode.CreateNew);
            file.Write(bytes);
        }
        else Assert.Equal(Read(path, hash), text);
    }
}
