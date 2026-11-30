using System.Globalization;
using System.Net;
using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Infrastructure.MarketData.Mt5;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed class Mt5NetworkAcquisitionQualificationTests
{
    private const long Head = Mt5ReceiptSyntheticFixture.Head;
    private static readonly TimeSpan TestLimit = TimeSpan.FromSeconds(15);

    [Fact]
    public async Task CompleteRecoveryFreezesCausalCutAndRetainsDuplicateAndReorderedEvidence()
    {
        await using var fixture = await StartAsync("complete-recovery", [1, 2, 4, 3, 4, 4]);
        try
        {
            Assert.Equal("staged", await fixture.DeliverAsync(1));
            var initialLabel = fixture.Verified[1];
            var phase = 0;
            string frozen = "";
            Mt5LocalReceiptLabel[] frozenLabels = [];
            Mt5ReceiptPrefixBoundary? pin = null;
            var trace = await ObserveAsync(fixture, 3, async (_, _) =>
            {
                if (++phase == 1)
                {
                    Assert.Equal("staged", await fixture.DeliverAsync(2));
                    var unavailable = fixture.Reader.Read(fixture.Inbox).Records.Single(r => r.FileName == Name(2));
                    Assert.True(unavailable.ReceiptIntegrityValidated);
                    Assert.False(unavailable.CompleteNativeSampleObserved);
                    Assert.Equal(Mt5ReceiptEvidenceKind.SourceUnavailableWithoutSample, unavailable.Observation!.EvidenceKind);
                    Assert.All(unavailable.Observation.Timeframes, frame => Assert.Empty(frame.Bars));
                    await fixture.DisconnectAsync();
                    pin = Pin(fixture, 2);
                    frozenLabels = fixture.Verified.Values.ToArray();
                    fixture.Record("synthetic_cut_pinned_during_outage", new { pin.Sequence, pin.RecordSha256 });
                    frozen = WriteCut(fixture, pin, frozenLabels, "cut-during-outage");
                    return;
                }

                Assert.Equal("staged", await fixture.DeliverAsync(4));
                var firstArrival4 = fixture.FirstArrivals[4];
                Assert.False(fixture.Verified.ContainsKey(4));
                var pending = fixture.Reader.Read(fixture.Inbox).Records.Single(r => r.FileName == Name(4));
                Assert.Contains("missing_predecessor_not_deletion", pending.Diagnostics);
                Assert.Equal("staged", await fixture.DeliverAsync(3));
                var firstVerified4 = fixture.Verified[4];
                Assert.Equal("duplicate", await fixture.DeliverAsync(4));
                Assert.Equal("conflict", await fixture.DeliverAsync(4, inconsistentBytes: true));
                Assert.Equal(firstArrival4, fixture.FirstArrivals[4]);
                Assert.True(firstArrival4.Ordinal < fixture.FirstArrivals[3].Ordinal);
                Assert.Equal(firstVerified4, fixture.Verified[4]);
                Assert.Equal(firstVerified4.Sha256, Pin(fixture, 4).RecordSha256);
            });

            Assert.True(trace.Rows[1].GetProperty("sourceUnavailableDiagnosticEvents").GetInt32() > 0);
            Assert.True(trace.Rows[2].GetProperty("changes").GetProperty("newSampleAfterUnavailableEvidence").GetBoolean());
            Assert.Equal(initialLabel, fixture.Verified[1]);
            Assert.Equal(new long[] { 1, 2, 3, 4 }, fixture.Verified.Keys.Order());
            Assert.True(fixture.Verified[3].ObservedAtHostUtcCandidate > fixture.Verified[2].ObservedAtHostUtcCandidate);
            Assert.NotNull(pin);
            Assert.Equal(frozen, WriteCut(fixture, pin, frozenLabels, "cut-during-outage-reproduced"));
            var full = Inspect(fixture, Pin(fixture, 4));
            var recovered = Assert.Single(full.Samples, s => s.Timeframe == "M1" && s.OpenTimeNative.Raw == Head + 60);
            Assert.Equal(3, recovered.FirstUsableHistorical.Receipt.Sequence);
            Assert.Equal(fixture.Verified[3].ObservedAtHostUtcCandidate, recovered.LocalReceiptClockLabel);
            var prior = Inspect(fixture, pin);
            Assert.DoesNotContain(prior.Samples, s => s.Timeframe == "M1" && s.OpenTimeNative.Raw == Head + 60);
            Assert.Contains(full.Notices, n => n.Sequence == 2 && n.Reason == "acquisition_interrupted_or_connection_unconfirmed");
            AssertSafety(full);
            fixture.Save("verified-first-availability.json", fixture.Verified);
            fixture.Save("first-wire-arrivals.json", fixture.FirstArrivals);
            fixture.Save("recovered-cut.json", full);
            fixture.Save("comparison.json", new { FrozenCutSha256 = frozen, RecoveredSequence = 3,
                RecoveredFirstVerifiedAt = recovered.LocalReceiptClockLabel, PriorCut = pin.Sequence, MissingSequences = Array.Empty<long>() });
        }
        finally { fixture.Retain("complete-recovery"); }
    }

    [Fact]
    public async Task PartialRecoveryDoesNotManufactureMissingRecordsOrAcceptBrokenAncestry()
    {
        await using var fixture = await StartAsync("partial-recovery", [1, 2, 3, 5]);
        try
        {
            await fixture.DeliverAsync(1);
            await fixture.DeliverAsync(2);
            await fixture.DisconnectAsync();
            await fixture.DeliverAsync(3);
            await fixture.DeliverAsync(5);
            Assert.Equal(new long[] { 1, 2, 3 }, fixture.Verified.Keys.Order());
            var received = fixture.Reader.Read(fixture.Inbox);
            Assert.Equal(4, received.Records.Count);
            Assert.False(File.Exists(Path.Combine(fixture.Inbox, Name(4))));
            Assert.Contains(received.Records, r => r.FileName == Name(5)
                && !r.ReceiptIntegrityValidated && r.Diagnostics.Contains("missing_predecessor_not_deletion"));
            var blocked = Inspect(fixture, Pin(fixture, 5));
            Assert.Empty(blocked.Samples);
            Assert.NotEqual(Mt5ReceiptStatus.Validated, blocked.Integrity);
            AssertSafety(blocked);
            var recovered = Inspect(fixture, Pin(fixture, 3));
            Assert.Contains(recovered.Samples, s => s.OpenTimeNative.Raw == Head + 60 && s.Timeframe == "M1");
            fixture.Save("verified-first-availability.json", fixture.Verified);
            fixture.Save("valid-prefix.json", recovered);
            fixture.Save("blocked-cut.json", blocked);
            fixture.Save("missing-intervals.json", new { MissingSequenceFrom = 4, MissingSequenceThrough = 4,
                MissingGeneratedM1HeadNative = Head + 180, UnverifiedDependent = 5 });
        }
        finally { fixture.Retain("partial-recovery"); }
    }

    [Fact]
    public async Task InvalidSyntheticGenerationTimeAndInvalidProductionNativeTimeStayVisible()
    {
        await using var fixture = await StartAsync("invalid-timestamps", [1, 2, 3], invalidNativeClock: true);
        try
        {
            Assert.Equal("invalid_envelope", await fixture.DeliverAsync(1, invalidClock: true));
            Assert.Empty(fixture.Verified);
            Assert.False(File.Exists(Path.Combine(fixture.Inbox, Name(1))));
            Assert.Equal("staged", await fixture.DeliverAsync(1));
            await fixture.DeliverAsync(2);
            await fixture.DeliverAsync(3);
            Assert.False(fixture.Verified.ContainsKey(3));
            var record = fixture.Reader.Read(fixture.Inbox).Records.Single(r => r.FileName == Name(3));
            Assert.False(record.ReceiptIntegrityValidated);
            var report = Inspect(fixture, Pin(fixture, 3));
            Assert.Empty(report.Samples);
            AssertSafety(report);
            fixture.Save("invalid-clock-receipt.json", new { record.FileName, record.Status, record.Diagnostics });
            fixture.Save("blocked-cut.json", report);
        }
        finally { fixture.Retain("invalid-timestamps"); }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ActualStalledNetworkOperationStopsWhenWorkerDeadlineOrCancellationEndsSession(bool cancel)
    {
        var scenario = cancel ? "cancel-during-transport" : "interruption-spans-cutoff";
        await using var fixture = await StartAsync(scenario, [1, 2]);
        try
        {
            await fixture.DeliverAsync(1);
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var clientCancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var cutoff = new DateTimeOffset(2026, 11, 30, 20, 0, 0, TimeSpan.Zero);
            var clock = new TestClock(cutoff.AddMinutes(-1));
            using var cancellation = new CancellationTokenSource(TestLimit);
            var observer = ObserveAsync(fixture, 5, async (_, token) =>
            {
                try { await fixture.HoldUntilCancelledAsync(entered, closed, token); }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { clientCancelled.TrySetResult(); throw; }
            }, cutoff, clock, cancellation.Token);

            await entered.Task.WaitAsync(TestLimit);
            var requestsAtTermination = fixture.Requests;
            fixture.Record(cancel ? "operator_cancellation_requested" : "controlled_clock_reaches_cutoff", new { cutoff });
            if (cancel) await cancellation.CancelAsync();
            else clock.AdvanceTo(cutoff);
            var result = await observer.WaitAsync(TestLimit);
            await clientCancelled.Task.WaitAsync(TestLimit);
            await closed.Task.WaitAsync(TestLimit);
            Assert.Equal(cancel ? 130 : 0, result.Exit);
            Assert.Equal(cancel ? "cancelled" : "deadline_reached", result.Rows[^1].GetProperty("reason").GetString());
            Assert.Equal(1, result.Rows[^1].GetProperty("completedPasses").GetInt32());
            Assert.Equal(requestsAtTermination, fixture.Requests);
            Assert.False(File.Exists(Path.Combine(fixture.Inbox, Name(2))));
            Assert.False(File.Exists(fixture.Checkpoint));
            foreach (var property in new[] { "canonicalReady", "canonicalAdmissionPermitted", "operationalSignal" })
                Assert.False(result.Rows[^1].GetProperty(property).GetBoolean());

            // The test driver sends a separate exchange after the session ended.
            fixture.Record("post_session_test_driver_reconnects", new { cutoff });
            var frozen = WriteCut(fixture, Pin(fixture, 1), [fixture.Verified[1]], "ended-session-cut");
            Assert.Equal("staged", await fixture.DeliverAsync(2));
            Assert.Equal(requestsAtTermination + 1, fixture.Requests);
            Assert.Equal(frozen, WriteCut(fixture, Pin(fixture, 1), [fixture.Verified[1]], "ended-session-cut-reproduced"));
            fixture.Save("network-lifecycle-comparison.json", new { requestsAtTermination,
                RequestsAfterIndependentReconnect = fixture.Requests, WorkerReason = result.Rows[^1].GetProperty("reason").GetString() });
        }
        finally { fixture.Retain(scenario); }
    }

    [Fact]
    public async Task LoopbackSourceAndTemporaryStateAreIsolatedAndReleased()
    {
        var fixture = await StartAsync("resource-cleanup", [1]);
        var inbox = fixture.Inbox;
        var checkpoint = fixture.Checkpoint;
        var endpoint = fixture.Endpoint;
        try
        {
            Assert.Equal(IPAddress.Loopback.ToString(), endpoint.Host);
            Assert.Equal("staged", await fixture.DeliverAsync(1));
            Assert.False(File.Exists(checkpoint));
            Assert.False(File.Exists(checkpoint + ".lock"));
            fixture.Retain("resource-cleanup");
        }
        finally { await fixture.DisposeAsync(); }
        Assert.False(Directory.Exists(inbox));
        Assert.False(Directory.Exists(Path.GetDirectoryName(checkpoint)));
        using var client = new HttpClient(new SocketsHttpHandler { UseProxy = false }) { Timeout = TestLimit };
        await Assert.ThrowsAsync<HttpRequestException>(async () => { using var response = await client.PostAsync(endpoint, null); });
    }

    private static async Task<Mt5LoopbackReceiptFixture> StartAsync(string scenario, long[] delivery, bool invalidNativeClock = false)
    {
        var fixture = await Mt5LoopbackReceiptFixture.StartAsync();
        try
        {
            var last = (int)delivery.Max();
            fixture.Save("scenario.json", new { scenario, fixture.Identity, GeneratedSequences = Enumerable.Range(1, last),
                DeliverySequence = delivery, invalidNativeClock, EvidenceScope = "synthetic_diagnostic_only",
                ProviderTimeAuthenticated = false });
            fixture.Generate(source =>
            {
                source.Add();
                if (last < 2) return;
                source.AddUnavailable(2, 1);
                if (last < 3) return;
                source.Add(3, 2, ev: "source_recovery");
                source.ChangeRecord(3, r => r["previous_committed_m1_head_native"] = Mt5ReceiptSyntheticFixture.Native(Head));
                if (invalidNativeClock)
                    source.ChangeProbe(3, p => p["server_quote_before"]!["display"] = "2001.01.01 00:00:00");
                for (var sequence = 4; sequence <= last; sequence++)
                    source.Add(sequence, sequence - 1);
            });
            return fixture;
        }
        catch
        {
            await fixture.DisposeAsync();
            throw;
        }
    }

    private static string Name(long sequence) => FormattableString.Invariant($"record-{sequence:D12}.json");
    private static Mt5ReceiptPrefixBoundary Pin(Mt5LoopbackReceiptFixture fixture, long sequence) =>
        new(sequence, Mt5ReceiptSyntheticFixture.Hash(Path.Combine(fixture.Inbox, Name(sequence))));

    private static Mt5ReceiptCutReport Inspect(Mt5LoopbackReceiptFixture fixture, Mt5ReceiptPrefixBoundary pin) =>
        new Mt5ReceiptCutDiagnostic().Inspect(fixture.Reader.ReadPrefix(fixture.Inbox, pin), Mt5ReceiptCutDiagnostic.SupportedSource,
            pin, labels: fixture.Verified.Values);

    private static string WriteCut(Mt5LoopbackReceiptFixture fixture, Mt5ReceiptPrefixBoundary pin, Mt5LocalReceiptLabel[] labels, string name)
    {
        var folder = Path.GetDirectoryName(fixture.Checkpoint)!;
        var journal = Path.Combine(folder, name + "-journal.ndjson");
        File.WriteAllLines(journal, labels.OrderBy(item => item.Sequence).Select(item =>
            JsonSerializer.Serialize(new { sequence = item.Sequence, sha256 = item.Sha256,
                observedAtHostUtcCandidate = item.ObservedAtHostUtcCandidate })));
        var path = Path.Combine(folder, name + ".json");
        var command = new Mt5CausalAvailabilityCommand();
        using var message = new StringWriter(CultureInfo.InvariantCulture);
        var exit = command.Execute(["mt5-causal-availability", "--view", "receipt-cut", "--source", fixture.Inbox,
            "--through-sequence", pin.Sequence.ToString(CultureInfo.InvariantCulture), "--through-sha256", pin.RecordSha256!,
            "--observer-journal", journal, "--observer-journal-sha256", Mt5ReceiptSyntheticFixture.Hash(journal), "--report", path],
            message, message);
        Assert.True(exit == 0, message.ToString());
        return Mt5ReceiptSyntheticFixture.Hash(path);
    }

    private static async Task<(int Exit, JsonElement[] Rows)> ObserveAsync(Mt5LoopbackReceiptFixture fixture, int passes,
        Func<TimeSpan, CancellationToken, Task> wait, DateTimeOffset? cutoff = null, TimeProvider? clock = null,
        CancellationToken token = default)
    {
        string[] args = ["mt5-receipt", "observe", "--source", fixture.Inbox, "--checkpoint", fixture.Checkpoint,
            "--max-passes", passes.ToString(CultureInfo.InvariantCulture), "--interval-ms", "60000"];
        if (cutoff is { } deadline) args = [.. args, "--mode", "scheduled", "--deadline-utc",
            deadline.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)];
        using var log = new StringWriter(CultureInfo.InvariantCulture);
        using var errors = new StringWriter(CultureInfo.InvariantCulture);
        var exit = await new Mt5ReceiptObservationCommand(wait: wait, clock: clock).ExecuteAsync(args, log, errors, token);
        fixture.SaveText("worker.ndjson", log.ToString());
        Assert.Empty(errors.ToString());
        return (exit, log.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => JsonSerializer.Deserialize<JsonElement>(line)).ToArray());
    }

    private static void AssertSafety(Mt5ReceiptCutReport report)
    {
        Assert.False(report.CanonicalReady || report.CanonicalAdmissionPermitted || report.OperationalSignal);
        Assert.Equal("Unresolved", report.NativeToUtcMapping);
        Assert.Equal("Unresolved", report.ProviderFinalization);
        Assert.Equal("Unresolved", report.MarketAvailabilityUtc);
        Assert.Equal("NotEvaluated", report.StandardEvaluation);
    }

    private sealed class TestClock(DateTimeOffset initial) : TimeProvider
    {
        private long ticks = initial.UtcTicks;
        public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref ticks), TimeSpan.Zero);
        internal void AdvanceTo(DateTimeOffset at) => Interlocked.Exchange(ref ticks, at.UtcTicks);
    }
}
