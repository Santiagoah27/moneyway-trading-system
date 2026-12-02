using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqMt5ReceiptResearchTests
{
    private const long Head = 1796137200; // Synthetic native coordinate on 2026-12-01.
    private const string Date = "2026-12-01";

    [Fact]
    public void ResearchUsesFirstHistoricalVersionAndRespectsEveryReceiptCut()
    {
        using var source = new Mt5ReceiptSyntheticFixture();
        using var results = new Mt5ReceiptSyntheticFixture();
        source.Add(head: Head);
        Add(source, 2, Head + 60, Head);
        Add(source, 3, Head + 120, Head + 60);
        source.ChangeProbe(3, p =>
        {
            Bar(p)["high"] = 110m;
            Bar(p)["low"] = 95m;
        });
        Add(source, 4, Head + 180, Head + 120);
        var journal = Journal(source, results, 4);

        var early = Run(source, results, journal, 2);
        var earlyAudit = early["audit"]!;
        Assert.Contains(earlyAudit["exclusions"]!.AsArray(), e => e!["timeframe"]!.GetValue<string>() == "M1" &&
            e["open_time_native"]!["raw"]!.GetValue<long>() == Head + 60 &&
            e["reason"]!.GetValue<string>() == "position_zero_only");
        Assert.Empty(Frame(early, "M1")["pivots"]!.AsArray());
        var transition = Run(source, results, journal, 3);
        Assert.Equal(3, Sample(transition, Head + 60)["first_usable_historical"]!["receipt"]!["sequence"]!.GetValue<long>());
        Assert.Empty(Frame(transition, "M1")["pivots"]!.AsArray());
        var atCut = Run(source, results, journal, 4);
        var pivot = Assert.Single(Frame(atCut, "M1")["pivots"]!.AsArray())!;
        Assert.Equal(Head + 60, pivot["extreme_open"]!["raw"]!.GetValue<long>());
        Assert.Equal(4, pivot["first_usable_through_receipt_sequence"]!.GetValue<long>());
        Assert.True(pivot["high"]!.GetValue<bool>());
        Assert.True(pivot["low"]!.GetValue<bool>());
        Assert.All(new[] { "H4", "H1", "M5" }, frame =>
        {
            Assert.Equal(1, Frame(atCut, frame)["eligible_bars"]!.GetValue<int>());
            Assert.Equal("InsufficientContiguousCoverage", Frame(atCut, frame)["status"]!.GetValue<string>());
        });
        Assert.Equal("AbstainedNativeCoordinatesOnly", atCut["research"]!["session_classification"]!.GetValue<string>());
        Assert.Null(atCut["research"]!["authenticated_availability_utc"]);
        foreach (var flag in new[] { "canonical_ready", "canonical_admission_permitted", "operational_signal" })
            Assert.False(atCut["research"]![flag]!.GetValue<bool>());

        Add(source, 5, Head + 180, Head + 180, "incomplete_snapshot_retry");
        source.ChangeProbe(5, p => Bar(p)["high"] = 112m);
        File.WriteAllText(source.RecordPath(6), "unreadable future suffix");
        var later = Run(source, results, Journal(source, results, 5), 5);
        var right = Sample(later, Head + 120);
        Assert.Equal(1, right["later_historical_revisions"]!.GetValue<int>());
        Assert.Equal("102.5", right["first_usable_historical"]!["values"]!["high"]!.GetValue<string>());
        Assert.True(JsonNode.DeepEquals(pivot, Assert.Single(Frame(later, "M1")["pivots"]!.AsArray())));
        Assert.Equal(atCut.ToJsonString(), Run(source, results, journal, 4).ToJsonString());
    }

    [Theory]
    [InlineData("2026-06-25", Head, false, "protected_or_pre_prospective_acquisition_date")]
    [InlineData("2026-06-30", Head, false, "protected_or_pre_prospective_acquisition_date")]
    [InlineData("2026-12-01", Mt5ReceiptSyntheticFixture.Head, false, "pre_prospective_native_history_outside_research_scope")]
    [InlineData("2026-12-02", Head, false, "discovery_label_outside_declared_bogota_date")]
    [InlineData(Date, Head, true, "complete_ordered_discovery_labels_required")]
    public void ScopeAndUnverifiedDiscoveryFailClosed(string date, long nativeHead, bool wrongHash, string reason)
    {
        using var source = new Mt5ReceiptSyntheticFixture();
        using var results = new Mt5ReceiptSyntheticFixture();
        source.Add(head: nativeHead);
        Add(source, 2, nativeHead + 60, nativeHead);
        var report = Run(source, results, Journal(source, results, 2, wrongHash), 2, date, 3);
        Assert.Null(report["audit"]);
        Assert.Empty(report["research"]!["frames"]!.AsArray());
        Assert.Contains(report["research"]!["blockers"]!.AsArray(), b => b!.GetValue<string>() == reason);
    }

    [Fact]
    public void ShadowResumesAnImmutableCutAndPublishesOnlyItsNewHistoricalObservations()
    {
        using var source = new Mt5ReceiptSyntheticFixture();
        using var results = new Mt5ReceiptSyntheticFixture();
        source.Add(head: Head);
        Add(source, 2, Head + 60, Head);
        Add(source, 3, Head + 120, Head + 60);
        var path = Path.Combine(results.DirectoryPath, "shadow-2.json");
        var early = Run(source, results, Journal(source, results, 2), 2, view: "shadow", reportPath: path);
        var earlyBytes = File.ReadAllBytes(path);
        var laterJournal = Journal(source, results, 3);
        var later = Run(source, results, laterJournal, 3, view: "shadow");
        var shadow = later["shadow"]!;
        Assert.Equal(2, shadow["discovery_prefix"]!.AsArray().Count);
        var fresh = Assert.Single(shadow["new_samples"]!.AsArray())!;
        Assert.Equal("M1", fresh["timeframe"]!.GetValue<string>());
        Assert.Equal(Head + 60, fresh["open_time_native"]!["raw"]!.GetValue<long>());
        Assert.Equal(3, fresh["first_usable_historical"]!["receipt"]!["sequence"]!.GetValue<int>());
        Assert.Equal(4, shadow["session_arms"]!.AsArray().Count);
        Assert.All(shadow["session_arms"]!.AsArray(), arm =>
        {
            Assert.Equal("Abstained", arm!["decision"]!.GetValue<string>());
            Assert.Equal("UnverifiedNativeToBogotaAlignment", arm["reason"]!.GetValue<string>());
            Assert.Empty(arm["complete_setups"]!.AsArray());
        });
        Assert.False(shadow["canonical_admission_permitted"]!.GetValue<bool>());
        Assert.False(shadow["operational_signal"]!.GetValue<bool>());
        Assert.Equal("NotEvaluated_NoAlignedCausalExecutionSeries", shadow["simulated_outcomes"]!.GetValue<string>());

        File.WriteAllText(source.RecordPath(4), "invalid future receipt");
        var resumed = Run(source, results, laterJournal, 2, view: "shadow", reportPath: path);
        Assert.Equal(earlyBytes, File.ReadAllBytes(path));
        Assert.True(JsonNode.DeepEquals(early, resumed));
        Run(source, results, laterJournal, 3, expectedExit: 4, view: "shadow", reportPath: path);
        Assert.Equal(earlyBytes, File.ReadAllBytes(path));
        File.Delete(source.RecordPath(2));
        var broken = Run(source, results, laterJournal, 3, expectedExit: 3, view: "shadow");
        Assert.Null(broken["shadow"]!["evidence"]);
        Assert.Empty(broken["shadow"]!["native_h4_profiles"]!.AsArray());
    }

    [Fact]
    public void ShadowRejectsDuplicateDiscoveriesAndProtectedNativeDates()
    {
        using var source = new Mt5ReceiptSyntheticFixture();
        using var results = new Mt5ReceiptSyntheticFixture();
        source.Add(head: Head);
        Add(source, 2, Head + 60, Head);
        var journal = Journal(source, results, 2);
        File.AppendAllText(journal, File.ReadAllText(journal));
        var duplicate = Run(source, results, journal, 2, expectedExit: 3, view: "shadow")["shadow"]!;
        Assert.Contains("complete_ordered_discovery_labels_required", duplicate["blockers"]!.Deserialize<string[]>()!);
        var protectedDay = Run(source, results, Journal(source, results, 2), 2, date: "2026-11-24", expectedExit: 3,
            view: "shadow")["shadow"]!;
        Assert.Contains("protected_shadow_date_or_native_history", protectedDay["blockers"]!.Deserialize<string[]>()!);
    }

    [Fact]
    public void NativeGapsExcludeNeighborhoodsAndReceiptOrderControlsAvailability()
    {
        NasdaqNativeResearchBar BarAt(long open, long receipt, decimal high) =>
            new(new Mt5NativeTimestamp(open, open.ToString(CultureInfo.InvariantCulture)), receipt, high, 0m);
        NasdaqNativeResearchBar[] sparse = [BarAt(60, 4, 4), BarAt(120, 2, 6), BarAt(240, 3, 4)];
        var missing = NasdaqNativeReceiptPivotResearch.Evaluate("M1", 60, 4, sparse, 0, false);
        Assert.Equal("InsufficientContiguousCoverage", missing.Status);
        NasdaqNativeResearchBar[] complete = [.. sparse, BarAt(180, 3, 5)];
        var known = NasdaqNativeReceiptPivotResearch.Evaluate("M1", 60, 4, complete, 0, false);
        Assert.Equal(4, Assert.Single(known.Pivots).FirstUsableThroughReceiptSequence);
        Assert.Empty(NasdaqNativeReceiptPivotResearch.Evaluate("M1", 60, 4, complete, 0, true).Pivots);
        Assert.Throws<ArgumentException>(() => NasdaqNativeReceiptPivotResearch.Evaluate("M1", 60, 3, complete, 0, false));
    }

    private static JsonNode Bar(JsonObject probe) => probe["timeframes"]![0]!["bars"]![1]!;

    private static void Add(Mt5ReceiptSyntheticFixture source, int sequence, long head, long previousHead, string? ev = null)
    {
        source.Add(sequence, sequence - 1, head: head, ev: ev);
        source.ChangeRecord(sequence, r => r["previous_committed_m1_head_native"] = Mt5ReceiptSyntheticFixture.Native(previousHead));
    }

    private static JsonNode Frame(JsonNode report, string timeframe) =>
        report["research"]!["frames"]!.AsArray().Single(f => f!["timeframe"]!.GetValue<string>() == timeframe)!;

    private static JsonNode Sample(JsonNode report, long open) => report["audit"]!["samples"]!.AsArray().Single(s =>
        s!["timeframe"]!.GetValue<string>() == "M1" && s["open_time_native"]!["raw"]!.GetValue<long>() == open)!;

    private static string Journal(Mt5ReceiptSyntheticFixture source, Mt5ReceiptSyntheticFixture results, int through,
        bool wrongHash = false)
    {
        var path = Path.Combine(results.DirectoryPath, $"journal-{through}.ndjson");
        File.WriteAllLines(path, Enumerable.Range(2, through - 1).Select(sequence => JsonSerializer.Serialize(new
        {
            sequence,
            sha256 = wrongHash ? new string('f', 64) : Mt5ReceiptSyntheticFixture.Hash(source.RecordPath(sequence)),
            observedAtHostUtcCandidate = new DateTimeOffset(2026, 12, 1, 13, sequence, 0, TimeSpan.Zero)
        })));
        return path;
    }

    private static JsonNode Run(Mt5ReceiptSyntheticFixture source, Mt5ReceiptSyntheticFixture results,
        string journal, int through, string date = Date, int expectedExit = 0, string view = "research-pivots",
        string? reportPath = null)
    {
        var report = reportPath ?? Path.Combine(results.DirectoryPath, Guid.NewGuid().ToString("N") + ".json");
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = new Mt5CausalAvailabilityCommand().Execute(["mt5-causal-availability", "--view", view,
            "--source", source.DirectoryPath, "--anchor-sequence", "1", "--anchor-sha256", Mt5ReceiptSyntheticFixture.Hash(source.RecordPath(1)),
            "--through-sequence", through.ToString(CultureInfo.InvariantCulture), "--through-sha256", Mt5ReceiptSyntheticFixture.Hash(source.RecordPath(through)),
            "--observer-journal", journal, "--observer-journal-sha256", Mt5ReceiptSyntheticFixture.Hash(journal),
            "--research-date", date, "--report", report], output, error);
        Assert.True(exit == expectedExit, $"Expected {expectedExit}, got {exit}. {output} {error}");
        return JsonNode.Parse(File.ReadAllText(report))!;
    }
}
