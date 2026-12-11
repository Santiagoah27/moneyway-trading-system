using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Infrastructure.MarketData.Mt5;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqConditionalDemoEndpointTests
{
    [Fact]
    public async Task PublishedDiscoveriesAdvanceApiAcrossAWorkerRestart()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var source = Directory.CreateDirectory(Path.Combine(fixture.DirectoryPath, "source")).FullName;
        var observer = Directory.CreateDirectory(Path.Combine(fixture.DirectoryPath, "observer")).FullName;
        var output = Path.Combine(fixture.DirectoryPath, "publication");
        var journal = Path.Combine(observer, "receipt-discoveries.ndjson");
        var manifestPath = Path.Combine(fixture.DirectoryPath, "session.json");
        var provenance = Path.Combine(fixture.DirectoryPath, "synthetic-provenance.txt");
        File.WriteAllText(provenance, "Synthetic conditional closure fixture.");
        var ready = new DateTimeOffset(2026, 12, 11, 13, 0, 2, TimeSpan.Zero);
        var session = DateOnly.FromDateTime(ready.UtcDateTime);
        var native = ready.AddHours(2).ToUnixTimeSeconds() - 2;
        var midnight = new DateTimeOffset(session.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeSeconds();
        fixture.Add(1, head: native - 60);
        fixture.Add(2, 1, head: native, run: 2);
        fixture.Add(3, 2, head: native + 60, run: 3);
        var launch = JsonSerializer.Serialize(new
        {
            baseline = new { sequence = 1, sha256 = Mt5ReceiptSyntheticFixture.Hash(fixture.RecordPath(1)) },
            startedAtHostUtcCandidate = ready.AddHours(-6), deadlineUtc = ready.AddHours(3.5)
        });
        var manifest = new NasdaqConditionalDemoObserverManifest(NasdaqConditionalDemoObserver.Schema, session, source, journal,
            new(NasdaqConditionalProviderClosure.CandidateId, session, 7200, midnight, midnight + 3600,
                new(provenance, Mt5ReceiptSyntheticFixture.Hash(provenance))));
        var manifestHash = Mt5CausalAvailabilityCommand.WriteReport(manifestPath, manifest);
        var settings = new Dictionary<string, string?>
        {
            ["NasdaqConditionalDemo:PublicationDirectory"] = output,
            ["NasdaqConditionalDemo:ManifestPath"] = manifestPath,
            ["NasdaqConditionalDemo:ManifestSha256"] = manifestHash
        };
        using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Development")
            .ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(settings)));
        using var client = app.CreateClient();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));

        CopyReceipt(1);
        CopyReceipt(2);
        using (var first = await Start())
        {
            using var missing = await client.GetAsync("/api/nasdaq/conditional-demo", deadline.Token);
            Assert.Equal(System.Net.HttpStatusCode.NotFound, missing.StatusCode);
            File.AppendAllText(journal, Label(2, ready) + "\n");
            File.WriteAllText(Path.Combine(observer, "observer-launch.json"), launch);
            var preparation = await ReportAt(2);
            Assert.Equal(ready, preparation.GetProperty("latest").GetProperty("observed_through_host_utc_candidate").GetDateTimeOffset());
            Assert.False(preparation.GetProperty("execution_ready").GetBoolean());
            await first.StopAsync(deadline.Token);
        }

        var original = NasdaqConditionalDemoPublication.Read(output);
        using (var restarted = await Start())
        {
            CopyReceipt(3);
            File.AppendAllText(journal, Label(3, ready.AddMinutes(1)));
            await Task.Delay(TimeSpan.FromMilliseconds(1150), deadline.Token);
            Assert.Equal(2, (await ReportAt(2)).GetProperty("boundary").GetProperty("sequence").GetInt64());
            Assert.Equal(original, NasdaqConditionalDemoPublication.Read(output));
            File.AppendAllText(journal, "\n");
            var updated = await ReportAt(3);
            Assert.Equal(ready.AddMinutes(1), updated.GetProperty("latest").GetProperty("observed_through_host_utc_candidate").GetDateTimeOffset());
            Assert.Single(updated.GetProperty("progress").EnumerateArray());
            Assert.False(updated.GetProperty("canonical_admission_permitted").GetBoolean());
            Assert.Equal(2, Directory.GetFiles(output, "*.json").Count(path =>
                NasdaqConditionalDemoPublication.IsSha256(Path.GetFileNameWithoutExtension(path))));
            _ = original.ReadReport(output);
            var latest = NasdaqConditionalDemoPublication.Read(output);
            File.AppendAllText(journal, Label(3, ready.AddMinutes(1)) + "\n");
            await Task.Delay(TimeSpan.FromMilliseconds(1150), deadline.Token);
            Assert.Equal(latest, NasdaqConditionalDemoPublication.Read(output));
            await restarted.StopAsync(deadline.Token);
        }

        async Task<IHost> Start()
        {
            var builder = Host.CreateApplicationBuilder();
            builder.Configuration.AddInMemoryCollection(settings);
            builder.Services.AddHostedService<NasdaqConditionalDemoObserver>();
            var host = builder.Build();
            await host.StartAsync(deadline.Token);
            return host;
        }

        void CopyReceipt(long sequence)
        {
            foreach (var path in new[] { fixture.RecordPath(sequence), fixture.ProbePath(sequence) })
                File.Copy(path, Path.Combine(source, Path.GetFileName(path)));
        }

        string Label(long sequence, DateTimeOffset observedAtHostUtcCandidate) => JsonSerializer.Serialize(new
        {
            sequence, sha256 = Mt5ReceiptSyntheticFixture.Hash(fixture.RecordPath(sequence)), observedAtHostUtcCandidate
        });

        async Task<JsonElement> ReportAt(long sequence)
        {
            while (true)
            {
                using var response = await client.GetAsync("/api/nasdaq/conditional-demo", deadline.Token);
                if (response.StatusCode != System.Net.HttpStatusCode.NotFound)
                {
                    response.EnsureSuccessStatusCode();
                    using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(deadline.Token));
                    if (json.RootElement.GetProperty("boundary").GetProperty("sequence").GetInt64() == sequence)
                        return json.RootElement.Clone();
                }
                await Task.Delay(50, deadline.Token);
            }
        }
    }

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
