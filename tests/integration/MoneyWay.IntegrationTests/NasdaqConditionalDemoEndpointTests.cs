using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Infrastructure.MarketData.Mt5;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqConditionalDemoEndpointTests
{
    [Fact]
    public void ReplaysPreparationPrefixBeforeTheFinalReceipt()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var ready = new DateTimeOffset(2026, 12, 11, 13, 0, 2, TimeSpan.Zero);
        var nativeHead = ready.AddHours(2).ToUnixTimeSeconds() - 2;
        fixture.Add(1, head: nativeHead - 60);
        fixture.Add(2, 1, head: nativeHead, run: 2);
        fixture.Add(3, 2, head: nativeHead + 60, run: 3);
        var anchor = new Mt5ReceiptPrefixBoundary(1, Mt5ReceiptSyntheticFixture.Hash(fixture.RecordPath(1)));
        var preparation = new Mt5ReceiptPrefixBoundary(2, Mt5ReceiptSyntheticFixture.Hash(fixture.RecordPath(2)));
        var boundary = new Mt5ReceiptPrefixBoundary(3, Mt5ReceiptSyntheticFixture.Hash(fixture.RecordPath(3)));
        var final = ready.AddMinutes(1);
        Mt5LocalReceiptLabel[] labels =
        [
            new(preparation.Sequence, preparation.RecordSha256!, ready),
            new(boundary.Sequence, boundary.RecordSha256!, final)
        ];
        var session = DateOnly.FromDateTime(ready.UtcDateTime);
        var midnight = new DateTimeOffset(session.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeSeconds();
        var closure = new NasdaqConditionalClosurePolicy(NasdaqConditionalProviderClosure.CandidateId, session, 7200,
            midnight, midnight + 3600, new("synthetic", new string('a', 64)));
        var request = new NasdaqConditionalReceiptSimulationRequest(NasdaqConditionalReceiptSimulation.Version,
            session, anchor, boundary, final, new(ready, preparation), closure);
        var batch = new LocalMt5CollectorReceiptReader().ReadDiagnosticRange(fixture.DirectoryPath, anchor, boundary);
        var cut = new Mt5ReceiptCutDiagnostic().Inspect(batch, Mt5ReceiptCutDiagnostic.SupportedSource, boundary, anchor, labels);
        var report = NasdaqConditionalDemoReplay.Run(request, batch, labels, session, cut, []);
        Assert.Equal(2, report.ReceiptsConsumed);
        var update = Assert.Single(report.Progress);
        Assert.Equal(preparation.Sequence, update.ReceiptSequence);
        Assert.Equal(ready, update.ObservedAtHostUtcCandidate);
        Assert.Equal("ConditionalClosureRequiredH1InventoryUnavailable", update.Reason);
    }

    [Fact]
    public async Task ReadsPersistedHypotheticalPositionProgressWithTheDemoContract()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var path = Path.Combine(fixture.DirectoryPath, "conditional-demo.json");
        var ready = new DateTimeOffset(2026, 10, 21, 13, 0, 2, TimeSpan.Zero);
        var cut = new Mt5ReceiptPrefixBoundary(1, new string('a', 64));
        var session = DateOnly.FromDateTime(ready.UtcDateTime);
        var history = new List<NasdaqConditionalDemoUpdate>();
        var state = new Dictionary<string, NasdaqConditionalReceiptSimulationLane>(StringComparer.Ordinal);
        var open = ready.AddMinutes(53).AddSeconds(1);
        var end = ready.AddMinutes(55).AddSeconds(1);
        Advance(open, 2);
        Advance(end, 3);
        var simulation = new NasdaqConditionalReceiptSimulationReport(end, new(ready, cut), null, null, null, [], state.Values.ToArray());
        var report = new NasdaqConditionalDemoReport(session, new(3, new string('b', 64)), 3, history, simulation);
        var hash = Mt5CausalAvailabilityCommand.WriteReport(path, new { Demo = report });
        using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Development")
            .ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["NasdaqConditionalDemo:ReportPath"] = path, ["NasdaqConditionalDemo:ExpectedSha256"] = hash
            })));
        using var client = app.CreateClient();
        using var response = await client.GetAsync("/api/nasdaq/conditional-demo");
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(json.RootElement.GetProperty("execution_ready").GetBoolean());
        Assert.False(json.RootElement.GetProperty("canonical_admission_permitted").GetBoolean());
        var persisted = json.RootElement.GetProperty("progress").EnumerateArray().ToArray();
        Assert.Equal(["Open", "Open", "TakeProfit", "TakeProfit"], persisted.Select(row => row.GetProperty("state").GetString()));
        Assert.All(persisted[2..], row => Assert.Equal(120m, row.GetProperty("outcome").GetProperty("exit_price").GetDecimal()));

        void Advance(DateTimeOffset at, long sequence) =>
            NasdaqProspectiveLifecycleResearchTests.Observe(at, omitAsiaOpening: true, useConditionalClosure: true, targetMinute: 54,
                previous: state, simulation: lanes =>
                {
                    foreach (var lane in lanes)
                    {
                        var candidate = lane.Lifecycle.CandidateId;
                        state[candidate] = lane;
                        history.Add(NasdaqConditionalDemoReplay.Update(lane, at, sequence));
                    }
                });
    }
}
