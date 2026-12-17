using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Infrastructure.MarketData.Mt5;
using MoneyWay.Worker;
using Xunit.Abstractions;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqConditionalH1CoverageTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("no_usable_historical_observation", "IncompleteAcquisition")]
    [InlineData("position_zero_only", "UnknownInterval")]
    public void ExcludedNativeEvidenceCannotBecomeAClosure(string reason, string expected)
    {
        var start = new DateTimeOffset(2026, 12, 16, 22, 0, 0, TimeSpan.Zero);
        var native = start.ToUnixTimeSeconds() + 7200;
        var trace = new NasdaqConditionalClosureTrace(NasdaqConditionalProviderClosure.CandidateId, 7200,
            native, native + 3600, new string('a', 64), start, start.AddHours(1),
            [new("Asia", start, start.AddHours(1), "HypothesizedClosed", "OmittedClosure", null),
             new("Asia", start.AddHours(1), start.AddHours(2), "StrictH1Required", "MissingQuotedCandle", null)]);
        var slots = NasdaqConditionalH1CoverageCompatibility.ClassifySlots(trace,
            [new("H1", new(native, "2026.12.17 00:00:00"), reason)]);
        Assert.Equal(expected, slots[0].Status);
        Assert.Equal("Unresolved", slots[0].Coverage);
        Assert.Null(slots[0].Candle);
        Assert.Equal("MissingQuotedCandle", slots[1].Status);
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void RetainedDecemberPrefixesKeepTheirOriginalBoundaries()
    {
        Check(14, 13886, 14290, "ab32b9e0c4d8759231bbc3e0efba0321c6bb1be7fb7e24c0ca306426efe2f69e");
        Check(15, 15269, 15687, "b2ba4f21c5b48a1eea323e063c8fa8ed253f1b07e1873259089ff664d2d3b0e5");
        Check(16, 16659, 17075, "e5f96f596959e6228734471f5bf030cf887673b1003c714ca6bbf7c9196a3e31");
        Check(17, 18039, 18455, "32a34abc30d9be8af1a2cf53b9dcfc549ae47021afcc2a07f2abf8e4564cdae9");
        Check(17, 18039, 18512, "844cfcb29bff5c32c6d58bac476f10cc9770c6f57e3bcbfcd476d72e02820ce0");
        Check(17, 18039, 18515, "dc5de40fb30cdbb61e1c32808a7187406e9725ea8e14d93bea478a8e450b6a17");
    }

    private void Check(int day, long baseline, int sequence, string hash)
    {
        var root = Environment.GetEnvironmentVariable("MONEYWAY_BINDING_DEVELOPMENT_ROOT")!;
        var directory = Path.Combine(root, $"demo-v1-conditional-tail-handoff-202612{day}-" + (day == 14 ? "27a9c5ab" : "v1"));
        var json = Mt5CausalAvailabilityCommand.Json;
        using var publication = JsonDocument.Parse(NasdaqEvidenceSources.ReadPinned(
            Path.Combine(directory, "publication", hash + ".json"), hash));
        var original = publication.RootElement;
        var pin = new NasdaqEvidenceFile(Path.Combine(directory, "conditional-session.json"),
            original.GetProperty("manifest_sha256").GetString()!);
        var manifest = JsonSerializer.Deserialize<NasdaqConditionalDemoObserverManifest>(
            NasdaqEvidenceSources.ReadPinned(pin.Path, pin.Sha256), json)!;
        var demo = original.GetProperty("demo");
        var latest = demo.GetProperty("latest");
        var boundary = demo.GetProperty("boundary").Deserialize<Mt5ReceiptPrefixBoundary>(json)!;
        Assert.Equal(sequence, boundary.Sequence);
        Assert.Equal(new DateOnly(2026, 12, day), manifest.Date);
        var lanes = latest.GetProperty("lanes").EnumerateArray().ToArray();
        Assert.Equal(2, lanes.Length);
        Assert.All(lanes, lane => Assert.Equal(day == 14 ? "RequiredM1CoverageUnavailable" : "UnresolvedTakeTriggerOrder",
            lane.GetProperty("lifecycle").GetProperty("blocker").GetString()));

        var journal = File.ReadAllBytes(manifest.ObserverJournal);
        var length = 0;
        for (var i = baseline; i < sequence; i++)
        {
            length = Array.IndexOf(journal, (byte)'\n', length) + 1;
            Assert.True(length > 0);
        }
        var bytes = journal[..length];
        Assert.Equal(original.GetProperty("observer_journal_sha256").GetString(), NasdaqConditionalDemoPublication.Hash(bytes));
        var labels = Mt5CausalAvailabilityCommand.ParseLabels(bytes, includeMonotonic: false).Select(l => l.Receipt).ToArray();
        using var launch = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(manifest.ObserverJournal)!,
            "observer-launch.json")));
        var anchor = new Mt5ReceiptPrefixBoundary(baseline, launch.RootElement.GetProperty("baseline").GetProperty("sha256").GetString());
        var batch = new LocalMt5CollectorReceiptReader().ReadDiagnosticRange(manifest.SourceDirectory, anchor, boundary);
        var preparation = latest.GetProperty("preparation").Deserialize<NasdaqProspectiveEntryCut>(json)!;
        var request = new NasdaqConditionalReceiptSimulationRequest(NasdaqConditionalReceiptSimulation.Version,
            manifest.Date, anchor, boundary, labels[^1].ObservedAtHostUtcCandidate, preparation, manifest.Closure);
        var result = NasdaqConditionalH1CoverageCompatibility.Evaluate(request, pin, preparation.AsOfUtc, batch, labels);
        output.WriteLine($"{sequence} {result.Blocker} {result.Evidence.Count}");
        Assert.Equal(latest.GetProperty("prefix_manifest_sha256").GetString(), result.PrefixManifestSha256);
        Assert.Equal(15, result.Closure!.Slots!.Count);
        Assert.Null(Assert.Single(result.Closure.Slots, s => s.Status == "OmittedClosure").Candle);
        Assert.Equal(14, result.Closure.Slots.Count(s => s.Status == "Eligible"));
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.False(result.GrantsStrategicProgression);
        if (day == 14)
        {
            Assert.Equal("RequiredM1CoverageUnavailable", result.Blocker);
            Assert.Null(result.Binding);
            return;
        }

        Assert.Null(result.Blocker);
        var id = sequence >= 18512 ? "LH" : "AH";
        var binding = result.Binding!.Bindings.Single(b => b.Category == id);
        var first = binding.Contrast!.FirstDemonstratedCrossing?.Evidence;
        output.WriteLine($"{id} {binding.Reference!.Price} {binding.Order} {binding.Contrast.RequireCrossing} " +
            $"{first?.EvidenceId} {binding.Anchor?.EvidenceId} {binding.Claims?.Count}");
        Assert.Equal(4, result.Comparisons.Count);
        if (day == 15)
        {
            Assert.Equal(CrossingM5Order.InsufficientCoverage, binding.Order);
            Assert.Equal(15682, Assert.Single(result.LateStructuralSources(id)).Sequence);
            Assert.StartsWith("15686/", first!.EvidenceId);
            Assert.Equal(2, binding.Contrast.DemonstratedCrossingIntervals);
        }
        else if (day == 16)
        {
            Assert.Equal(CrossingM5Order.OrderingUnresolved, binding.Order);
            Assert.Null(first);
        }
        else if (sequence == 18455)
        {
            string? Reject(NasdaqConditionalClosurePolicy closure, DateTimeOffset? available = null) =>
                NasdaqConditionalH1CoverageCompatibility.Evaluate(request with { Closure = closure }, pin,
                    available ?? preparation.AsOfUtc, batch, labels).Blocker;
            var policy = request.Closure;
            Assert.Equal("MissingClosureEvidence", Reject(null!));
            Assert.Equal("UnsupportedOffset", Reject(policy with { NativeMinusUtcSeconds = 10800 }));
            Assert.Equal("UnsupportedOrUnverifiedClosure", Reject(policy with { DevelopmentDate = manifest.Date.AddDays(-1) }));
            Assert.Equal("UnsupportedOrUnverifiedClosure", Reject(policy with { ClosedThroughNative = policy.ClosedThroughNative + 1 }));
            Assert.Equal("UnsupportedOrUnverifiedClosure", Reject(policy with
            {
                Provenance = policy.Provenance with { Sha256 = new string('a', 64) }
            }));
            Assert.Equal("ClosureEvidenceUnavailableAtPreparation", Reject(policy, request.ObservedThroughHostUtcCandidate.AddSeconds(1)));
            var future = labels[^1] with { Sequence = sequence + 1, ObservedAtHostUtcCandidate = labels[^1].ObservedAtHostUtcCandidate.AddMinutes(1) };
            var repeated = NasdaqConditionalH1CoverageCompatibility.Evaluate(request, pin, preparation.AsOfUtc, batch, [.. labels, future]);
            Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(repeated));
            Assert.Equal(26606.6m, decimal.Round(binding.Reference.Price, 1));
            Assert.True(binding.Contrast.Evidence.FirstE2M5Penetration!.Candle.Low > binding.Reference.Price);
            Assert.Equal(CrossingM5Order.NoDemonstratedCrossing, binding.Order);
            Assert.Null(first);
        }
        else
        {
            Assert.Equal(26785.6m, decimal.Round(binding.Reference.Price, 1));
            Assert.StartsWith("18512/", first!.EvidenceId);
            Assert.Equal(new DateTimeOffset(2026, 12, 17, 14, 31, 0, TimeSpan.Zero), first.Candle.OpenTimeUtc);
            if (sequence == 18512)
            {
                Assert.Equal(CrossingM5Order.ConfirmationUnavailable, binding.Order);
                Assert.Null(binding.Anchor);
            }
            else
            {
                Assert.Equal(CrossingM5Order.InsufficientCoverage, binding.Order);
                var late = Assert.Single(result.LateStructuralSources(id));
                Assert.Equal(18510, late.Sequence);
                Assert.True(late.AvailableBy > late.NominalClose);
                Assert.Null(binding.Claims);
                Assert.StartsWith("18515/", binding.Anchor!.EvidenceId);
                Assert.Equal(first.Candle.OpenTimeUtc.AddMinutes(-1), binding.Anchor.Candle.OpenTimeUtc);
            }
        }
    }
}
