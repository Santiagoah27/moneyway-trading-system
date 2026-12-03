using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Infrastructure.MarketData.Mt5;
using MoneyWay.Worker;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqProspectiveClockResearchTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 13, 0, 0, TimeSpan.Zero);

    [Fact]
    public void BracketedSnapshotUsesOnlyFirstUsableReceiptsAndExcludesBoundaryUncertainty()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var (shadow, journal) = Setup(fixture);
        var request = new NasdaqResearchClockRequest(Start, Start.AddMinutes(3.75), 250, [], []);
        var points = new[] { Point("left", Start.AddSeconds(-15)), Point("right", Start.AddMinutes(4.75)) };
        var result = NasdaqProspectiveClockResearch.Assess(request, shadow, journal, points);
        Assert.Equal("ResearchOnlySnapshotAtReceiptCut", result.Status);
        Assert.Equal(7200, result.OffsetSeconds);
        var included = Assert.Single(result.SynchronizedSnapshot);
        Assert.Equal(Start.AddMinutes(2), included.ModeledOpen);
        Assert.Equal(3, included.Evidence.FirstUsableHistorical.Receipt.Sequence);
        Assert.Equal("M1", included.Evidence.Timeframe);
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.False(result.OperationalSignal);
        Assert.Equal("NoBoundarySafeObservedSamples", NasdaqProspectiveClockResearch.Assess(
            request with { Boundaries = [Start.AddMinutes(2)] }, shadow, journal, points).Reason);
    }

    [Fact]
    public void ProspectiveReplayRejectsLaterCutAndCannotBackdateTheRightPoint()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var (shadow, journal) = Setup(fixture);
        var request = new NasdaqResearchClockRequest(Start, Start.AddMinutes(3.75), 250, [], []);
        var left = Point("left", Start.AddSeconds(-15)) with { BindingReceipt = journal[0].Receipt };
        var right = Point("right", Start.AddMinutes(4.75)) with { BindingReceipt = journal[^1].Receipt };
        var clock = NasdaqProspectiveClockResearch.Assess(request, shadow, journal, [left, right]);
        Assert.Equal("ResearchOnlySnapshotAtReceiptCut", clock.Status);

        var historical = NasdaqProspectiveReplayAvailability.Assess(request.Through, request, shadow, clock);
        Assert.All(historical.Arms, arm => Assert.Equal("ReceiptCutNotObservableAtDecision", Assert.Single(arm.Blockers)));
        Assert.All(historical.KnownHistoricalSamples.Values, count => Assert.Equal(0, count));
        Assert.Empty(historical.ClockBindingReceipts);

        var later = NasdaqProspectiveReplayAvailability.Assess(Start.AddMinutes(5).AddSeconds(1), request, shadow, clock);
        Assert.Equal("Abstained", later.Status);
        Assert.Equal(journal[^1].Receipt.ObservedAtHostUtcCandidate.AddMilliseconds(250), later.MappingAvailableFromHostUtcCandidate);
        Assert.All(later.Arms, arm =>
        {
            Assert.Contains("DecisionOutsideSupportedClockInterval", arm.Blockers);
            Assert.Contains("AsiaLondonWarmupOutsideClockCoverage", arm.Blockers);
        });
        Assert.DoesNotContain("H4WarmupOutsideClockCoverage", later.Arms[0].Blockers);
        Assert.All(later.Arms.Skip(1), arm => Assert.Contains("H4WarmupOutsideClockCoverage", arm.Blockers));
        Assert.False(later.CanonicalAdmissionPermitted);
        Assert.False(later.OperationalSignal);
    }

    [Fact]
    public void DecisionVisibilityDeduplicatesFirstSamplesAndKeepsBoundaryUncertaintyExplicit()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var (shadow, journal) = Setup(fixture);
        var decision = Start.AddMinutes(5).AddMilliseconds(250);
        var request = new NasdaqResearchClockRequest(Start, decision, 250, [], [decision]);
        var single = new NasdaqResearchClockAssessment("Abstained", "NoBoundarySafeObservedSamples", 7200, 250, [], 1,
            [Point("right", Start.AddMinutes(4.75)) with { BindingReceipt = journal[^1].Receipt }]);
        var prior = NasdaqProspectiveReplayAvailability.Assess(decision, request, shadow, single);
        Assert.Contains("ClockMappingNotObservableBeforeDecision", prior.Arms[0].Blockers);
        Assert.Contains("BoundaryUncertaintyAtDecision", prior.Arms[0].Blockers);
        Assert.True(prior.KnownHistoricalSamples["M1"] > 0);
        var evidence = shadow.Evidence!;
        var sample = evidence.Samples.First(row => row.Timeframe == "M1");
        var late = sample with { OpenTimeNative = new(sample.OpenTimeNative.Raw + 3600, "later"),
            LocalReceiptClockLabel = decision.AddSeconds(1) };
        var reprocessed = shadow with { Evidence = evidence with { Samples = [.. evidence.Samples, sample, late] } };
        var next = NasdaqProspectiveReplayAvailability.Assess(decision, request, reprocessed, single);
        Assert.Equal(JsonSerializer.Serialize(prior), JsonSerializer.Serialize(next));
    }

    [Fact]
    public void DecisionCommandRejectsFutureCutWithoutOpeningAnUnavailableSidecar()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        using var output = new Mt5ReceiptSyntheticFixture();
        var (shadow, journal) = Setup(fixture);
        var request = Path.Combine(output.DirectoryPath, "clock-request.json");
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
        File.WriteAllText(request, JsonSerializer.Serialize(new NasdaqResearchClockRequest(Start, Start.AddMinutes(4), 250,
            [new(Path.Combine(output.DirectoryPath, "not-yet-observed.json"), new string('a', 64))], []), options));
        var discoveries = Path.Combine(output.DirectoryPath, "discoveries.ndjson");
        File.WriteAllLines(discoveries, journal.Select(row => JsonSerializer.Serialize(new
        {
            sequence = row.Receipt.Sequence, sha256 = row.Receipt.Sha256,
            observedAtHostUtcCandidate = row.Receipt.ObservedAtHostUtcCandidate, monotonicNs = row.MonotonicNs
        })));
        var path = Path.Combine(output.DirectoryPath, "decision.json");
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();
        var exit = new Mt5CausalAvailabilityCommand().Execute(["mt5-causal-availability", "--view", "shadow",
            "--source", fixture.DirectoryPath, "--anchor-sequence", "1", "--anchor-sha256", shadow.Anchor!.RecordSha256!,
            "--through-sequence", "4", "--through-sha256", shadow.Boundary.RecordSha256!,
            "--observer-journal", discoveries, "--observer-journal-sha256", Mt5ReceiptSyntheticFixture.Hash(discoveries),
            "--research-date", "2026-12-01", "--report", path, "--clock-request", request,
            "--clock-request-sha256", Mt5ReceiptSyntheticFixture.Hash(request), "--replay-decision-utc", "2026-12-01T13:04:00Z"],
            stdout, stderr);
        Assert.Equal(3, exit);
        Assert.Contains("ReceiptCutNotObservableAtDecision", File.ReadAllText(path));
        Assert.DoesNotContain("synchronized_snapshot", File.ReadAllText(path));
    }

    [Fact]
    public void SidecarPinMustBindToTheSameFirstUsableM1Probe()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        using var output = new Mt5ReceiptSyntheticFixture();
        var (shadow, _) = Setup(fixture);
        var sample = Assert.Single(shadow.Evidence!.Samples, item => item.Timeframe == "M1" &&
            item.FirstUsableHistorical.Receipt.Sequence == 3);
        var point = Point(new string('a', 64), Start.AddMinutes(2.5));
        var source = Mt5ReceiptCutDiagnostic.SupportedSource;
        object Reference(DateTimeOffset utc) => new
        {
            query = new { utc_before_candidate = utc, utc_after_candidate = utc.AddMilliseconds(1) },
            parsed = new { reference_host = point.ReferenceHost, status = "context_specific",
                samples = new[] { new { reported_roundtrip_seconds = 0.001m, reported_ntp_offset_seconds = 0.001m } } }
        };
        var json = JsonSerializer.SerializeToNode(new
        {
            schema = "moneyway.nasdaq-prospective-temporal-basis-sidecar", version = 1,
            UtcCorrelationCandidate = true, UtcMappingVerified = false, CanonicalAdmissionPermitted = false, OperationalSignal = false,
            session = new { date = "2026-12-01" }, source = new { company = source.Company, server = source.Server, symbol = source.NativeSymbol, demo = true },
            receipt_cut = new
            {
                anchor = new { sequence = shadow.Anchor!.Sequence, record_sha256 = shadow.Anchor.RecordSha256 },
                cut_receipt = new { sequence = shadow.Boundary.Sequence, sha256 = shadow.Boundary.RecordSha256 }
            },
            correlated_tick = new
            {
                nonce = point.Nonce, tick_native = new { time_msc = point.NativeTickMs },
                host_brackets = new { request_publish_before = new { utc_candidate = point.Before, monotonic = point.MonotonicBefore },
                    receipt_after = new { utc_candidate = point.After, monotonic = point.MonotonicAfter },
                    monotonic_frequency = point.MonotonicFrequency },
                utc_reference = new { before = Reference(point.Before.AddSeconds(-1)), after = Reference(point.After.AddSeconds(1)) }
            },
            same_session_link = new { matching_m1 = new { native_open = new { raw = sample.OpenTimeNative.Raw },
                first_usable_historical = new { receipt = new { sequence = sample.FirstUsableHistorical.Receipt.Sequence,
                    record_sha256 = sample.FirstUsableHistorical.Receipt.RecordSha256,
                    probe_sha256 = sample.FirstUsableHistorical.Receipt.ProbeSha256 } } } }
        })!;
        var path = Path.Combine(output.DirectoryPath, "point.json");
        File.WriteAllText(path, json.ToJsonString());
        Assert.Equal(point.Nonce, NasdaqProspectiveClockResearch.ReadPoint(
            new(path, Mt5ReceiptSyntheticFixture.Hash(path)), shadow).Nonce);
        json["same_session_link"]!["matching_m1"]!["first_usable_historical"]!["receipt"]!["probe_sha256"] = new string('b', 64);
        File.WriteAllText(path, json.ToJsonString());
        Assert.Throws<JsonException>(() => NasdaqProspectiveClockResearch.ReadPoint(
            new(path, Mt5ReceiptSyntheticFixture.Hash(path)), shadow));
    }

    [Fact]
    public void SinglePointConflictingOffsetsAndClockStepsAbstain()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var (shadow, journal) = Setup(fixture);
        var request = new NasdaqResearchClockRequest(Start, Start.AddMinutes(3.75), 250, [], []);
        var left = Point("left", Start.AddSeconds(-15));
        var right = Point("right", Start.AddMinutes(4.75));
        string? Reason(params NasdaqResearchClockPoint[] points) =>
            NasdaqProspectiveClockResearch.Assess(request, shadow, journal, points).Reason;
        Assert.Equal("IndependentBracketingPointsRequired", Reason(left));
        Assert.Equal("IndependentBracketingPointsRequired", Reason(left, left));
        Assert.Equal("ConsumedIntervalNotBracketed", Reason(left, Point("right", Start.AddMinutes(3))));
        Assert.Equal("OffsetNotUniqueAndConsistent", Reason(left, right with { NativeTickMs = right.NativeTickMs + 3_600_000 }));
        Assert.Equal("PointReferenceOrClockDiscontinuity", Reason(left, right with { MonotonicBefore = right.MonotonicBefore - 1000 }));
        var suffix = journal.Append(journal[^1] with { Receipt = journal[^1].Receipt with { Sequence = 6 }, MonotonicNs = 0 }).ToArray();
        var expected = NasdaqProspectiveClockResearch.Assess(request, shadow, journal, [left, right]);
        var actual = NasdaqProspectiveClockResearch.Assess(request, shadow, suffix, [left, right]);
        Assert.Equal(expected.SynchronizedSnapshot, actual.SynchronizedSnapshot);
        journal[1] = journal[1] with { MonotonicNs = journal[1].MonotonicNs + 1_000_000_000 };
        Assert.Equal("ReceiptClockDiscontinuity", NasdaqProspectiveClockResearch.Assess(request, shadow, journal, [left, right]).Reason);
        journal[1] = journal[1] with { MonotonicNs = null };
        Assert.Equal("MonotonicReceiptCoverageMissing", NasdaqProspectiveClockResearch.Assess(request, shadow, journal, [left, right]).Reason);
    }

    private static (NasdaqProspectiveShadowReport, NasdaqResearchClockLabel[]) Setup(Mt5ReceiptSyntheticFixture fixture)
    {
        var head = Start.ToUnixTimeSeconds() + 7200 + 60;
        fixture.Add(head: head);
        for (var sequence = 2; sequence <= 4; sequence++)
        {
            var originalHead = head + (sequence - 2) * 60;
            fixture.Add(sequence, sequence - 1, head: originalHead + 60);
            fixture.ChangeRecord(sequence, record => record["previous_committed_m1_head_native"] =
                Mt5ReceiptSyntheticFixture.Native(originalHead));
        }
        Mt5ReceiptPrefixBoundary Pin(int sequence) => new(sequence, Mt5ReceiptSyntheticFixture.Hash(fixture.RecordPath(sequence)));
        var anchor = Pin(1);
        var boundary = Pin(4);
        var source = Mt5ReceiptCutDiagnostic.SupportedSource;
        var measurements = new[] { Start.AddSeconds(-30), Start.AddMinutes(3.5), Start.AddMinutes(5) };
        var journal = measurements.Select((time, i) => new NasdaqResearchClockLabel(new(i + 2, Pin(i + 2).RecordSha256!, time),
            (time - Start.AddHours(-1)).Ticks * 100)).ToArray();
        var labels = journal.Select(row => row.Receipt).ToArray();
        var batch = new LocalMt5CollectorReceiptReader().ReadDiagnosticRange(fixture.DirectoryPath, anchor, boundary);
        var cut = new Mt5ReceiptCutDiagnostic().Inspect(batch, source, boundary, anchor, labels);
        var shadow = NasdaqProspectiveShadowResearch.Evaluate(cut, labels, new(2026, 12, 1));
        Assert.NotNull(shadow.Evidence);
        return (shadow, journal);
    }

    private static NasdaqResearchClockPoint Point(string id, DateTimeOffset time)
    {
        var mono = (long)(time - Start.AddHours(-1)).TotalMilliseconds;
        return new(id, id, "reference", time.ToUnixTimeMilliseconds() + 7_200_000, time.AddMilliseconds(-10),
            time.AddMilliseconds(10), mono - 10, mono + 10, 1000, 1);
    }
}
