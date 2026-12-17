using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Infrastructure.MarketData.Mt5;
using MoneyWay.Worker;
using Xunit.Abstractions;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqConditionalH1CoverageTests(ITestOutputHelper output)
{
    private readonly List<NasdaqIntegratedPrefix> prefixes = [];

    private NasdaqIntegratedTrace Integrated(int day)
    {
        var date = new DateOnly(2026, 12, day);
        var inputs = prefixes.Where(p => p.Day == date).ToArray();
        var trace = NasdaqIntegratedCausalLifecycle.Run(date, new(NasdaqIntegratedCoverage.ConditionalReceipt),
            inputs[^1].AsOfUtc, inputs);
        Assert.False(trace.EntryAuthorized);
        Assert.Equal(inputs.Length, trace.Steps.Count);
        foreach (var step in trace.Steps)
        foreach (var lane in step.References.Where(r => r.CandidateId is not null || r.Category == "AH" && step.Sequence <= 18455))
            output.WriteLine($"Integrated {step.Sequence} {lane.Category} {lane.Progress} {lane.DocumentaryReady} " +
                $"{lane.Window}/{lane.Episode} {lane.Target?.Status}/{lane.Target?.Selected?.Price:F1}/" +
                $"{string.Join(",", lane.Target?.Considered.Select(r => $"{r.Category}={r.Price:F1}") ?? [])} " +
                $"{lane.Target?.Contact?.Candle.OpenTimeUtc:O} {lane.Replacement?.Arbitration.Reason} " +
                string.Join(",", lane.Blockers));
        return trace;
    }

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
        Check(15, 15269, 15686, "e5ed862fce63650f958c2518f2e2608a26e7030b844a7b7995ba69c309e94c84");
        Check(15, 15269, 15687, "b2ba4f21c5b48a1eea323e063c8fa8ed253f1b07e1873259089ff664d2d3b0e5");
        Check(16, 16659, 17075, "e5f96f596959e6228734471f5bf030cf887673b1003c714ca6bbf7c9196a3e31");
        Check(17, 18039, 18455, "32a34abc30d9be8af1a2cf53b9dcfc549ae47021afcc2a07f2abf8e4564cdae9");
        Check(17, 18039, 18512, "844cfcb29bff5c32c6d58bac476f10cc9770c6f57e3bcbfcd476d72e02820ce0");
        Check(17, 18039, 18515, "dc5de40fb30cdbb61e1c32808a7187406e9725ea8e14d93bea478a8e450b6a17");
        Assert.Equal("RequiredM1CoverageUnavailable", Integrated(14).Stop);
        var fifteen = Integrated(15).Steps[^1].References.Single(r => r.Category == "AH");
        Assert.Equal("DistinctStructuralReferences", fifteen.Replacement!.Arbitration.Reason);
        Assert.Equal(26057.7m, decimal.Round(fifteen.Target!.Selected!.Price, 1));
        Assert.Equal(H4Compatibility.DirectionContradicted, fifteen.Preparation);
        Assert.Equal("TriggerArbitrationUnresolved", fifteen.Progress);
        Assert.False(fifteen.DocumentaryReady);
        var sixteen = Integrated(16).Steps.Single().References.Single(r => r.Category == "AH");
        Assert.Equal("OrderingUnresolved", sixteen.Progress);
        Assert.Equal(H4Compatibility.ConflictingEvidence, sixteen.Episode);
        Assert.Null(sixteen.CandidateId);
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void LondonHighFollowUp()
    {
        Check(17, 18039, 18455, "32a34abc30d9be8af1a2cf53b9dcfc549ae47021afcc2a07f2abf8e4564cdae9");
        Check(17, 18039, 18512, "844cfcb29bff5c32c6d58bac476f10cc9770c6f57e3bcbfcd476d72e02820ce0");
        string[] hashes =
        [
            "dc5de40fb30cdbb61e1c32808a7187406e9725ea8e14d93bea478a8e450b6a17",
            "f24f3cb76e5296394a6ade94d923d1d4191afd8c47d8f5e882b35a94d0b5a6f3",
            "0376a33c8afd6744cec4f3a205939b356280d1343a95492678b885b8ea801bc5",
            "83dcd2822b61d46cba1e97dc831fb0a2c721a4ce216f3a6fd559d5ee2fc41822",
            "17ed0c87bd74482b4c32d2e035b290affb49f5071933e792f9a03f481c5ea35b",
            "44e839fe3f5bdf107de19390a3fd9fda2e3880582c936ffa8a44b9eaa8049be1",
            "a47fcdb7333d3e7affdd452704c43d760cb0d972468d2492412913bad6d00845",
            "94ad08455a2f93586aa59955a76fe68774e41ce0b0a66ef32fa6b56aef7170de",
            "970074a17e398340588602aa157e17659873ca6b8737587f44581a47b0119b89",
            "0e5bcddffb7d96a3f8a8bf3fec0e0b6207fa2e85b9a27509befa7160a4bc8fda",
            "8bca12bea2a6750e41ea697f6322cd1e992d7aed5a861507c0adbb9209436691",
            "e5b3ac162b550343da2c2d784e129287513d606390f99d3e624add8a73573ec1",
            "08f9d66641ecb179e12f7d46e7fe90740b829c284d6383cfa9a2276e28d57fac",
            "2f6242bb2076e5a97816030d806a0fe3da921d236f000cbe9009ad0560614bdf",
            "ba83f647bec37c44873017e9c770bc469dc44708886dcf7eb46afcd79cb16155",
            "ea4d5ebe8edd32b56c22d06ee0d96f7bc6db3a41fd5f1ed7d30dc59c3cac20fc",
            "a00f1bf5450159bfcdbf25fb0df4eb55d9bfecfeaf549c18033d8e12a55c4dd1",
            "6107e3f77b564baed5539e68e8d9583ceede7d4dca2f00d96adeefb675c9b809",
            "6e9c272a9a59c66c0d47242ba464b46e5cef48a580c0260cb85793e4d556c7e2",
            "e8f2ef75395a73843b03692df4bf1ad96b8d8825fdeb66346fab2fd3697289cd",
            "8bf4b50ead5950b473d0502d3d1a2aa2cf992b184ee51f631050a02a7c7e741c",
            "a6127bee198d25e3a2403c282872f4f09ff33010e87abcbe46b026eef5df8be3",
            "a59e280fcf4660bb6fbfc89170ad13e24fcac620317bbf4b6b4b43b4426fa092",
        ];
        var day = new DateOnly(2026, 12, 17);
        var report = NasdaqCrossingConfirmationFollowUp.Follow(day, hashes.Select((hash, i) =>
        {
            NasdaqFollowUpCut? cut = null;
            Check(17, 18039, 18515 + 5 * i, hash, result => cut = result);
            return cut!;
        }));
        foreach (var c in report.Cuts)
            output.WriteLine($"Follow {c.Receipt} {c.AsOfUtc:O} {c.Binding.Order} {c.Arbitration.Reason} " +
                $"ext={c.ExtendsOriginal} crosses={c.CrossingIntervals} opp={string.Join(',', c.OppositeTakes)} " +
                $"H={c.EvaluatedM5!.Candle.High:F1} C={c.EvaluatedM5.Candle.Close:F1} " +
                string.Join(',', c.Assertions.Select(a => $"{a.Event.Kind}/{a.Event.Direction}/{a.Reason}/" +
                    $"{a.Event.OriginZone?.Formation.FormationUtc:O}/{a.Event.OriginZone?.Formation.LowerBoundary:F1}/{a.Event.OriginZone?.Formation.UpperBoundary:F1}")));
        output.WriteLine($"Follow stop {report.Stop}");
        Assert.Equal("DocumentaryConfirmation", report.Stop);
        Assert.Equal(14, report.Cuts.Count);
        Assert.Equal(18515, report.FirstObserved!.Receipt);
        Assert.Equal("DirectionMismatch", Assert.Single(report.FirstObserved.Assertions).Reason);
        Assert.All(report.Cuts, c =>
        {
            Assert.Equal("ConditionalClosure", c.Coverage);
            Assert.Equal(2, c.CrossingIntervals);
            Assert.Empty(c.OppositeTakes);
            Assert.Equal(c.Receipt != 18515, c.ExtendsOriginal);
            Assert.Equal(26785.6m, decimal.Round(c.Binding.Reference!.Price, 1));
            Assert.StartsWith("18512/", c.Binding.Contrast!.FirstDemonstratedCrossing!.Evidence.EvidenceId);
            Assert.StartsWith("18515/", c.Binding.Anchor!.EvidenceId);
            Assert.Equal(2, c.References.Count);
            if (c.Receipt < 18580) Assert.Empty(c.Binding.Claims!);
        });
        var first = report.FirstCompatible!;
        var validity = NasdaqCausalCandidateValidity.Compare(day, report.Cuts);
        foreach (var step in validity.Transitions)
            output.WriteLine($"Validity {step.Cut.Receipt} {step.Replaced} {step.B.Anchor.Candle.High:F1} " +
                $"{step.B.State} {step.B.Arbitration.Reason} {step.Invalidation.Reason} " +
                string.Join(",", step.B.References.Select(r => $"{r.Price:F1}")) + " " +
                string.Join(",", step.B.Assertions.Select(a => $"{a.Event.Kind}/{a.Reason}/{a.Event.FrozenStructuralReference?.Price:F1}")));
        output.WriteLine($"Validity stop {validity.Stop}");
        Assert.Equal(14, validity.Transitions.Count);
        Assert.Equal("BranchesComplete", validity.Stop);
        Assert.Equal(8, validity.Transitions.Count(t => t.Replaced));
        Assert.All(validity.Transitions, step =>
        {
            Assert.Equal("unresolved", step.Validity);
            Assert.Equal("NoEstablishedInvalidation", step.Invalidation.Reason);
            Assert.Equal(step.Cut.Receipt > 18515, step.ExceedsOriginal);
            Assert.Equal(step.Cut.Receipt is > 18515 and <= 18555, step.ExceedsCurrent);
            Assert.Equal(step.ExceedsCurrent, step.Replaced);
            Assert.Equal(step.A.Anchor.EvidenceId, step.C.Anchor.EvidenceId);
            Assert.StartsWith("18515/", step.A.Anchor.EvidenceId);
            Assert.All(new[] { step.A, step.B, step.C }, arm =>
                Assert.Equal(step.Cut.Receipt == 18580, arm.Compatible));
        });
        var final = validity.Transitions[^1];
        Assert.StartsWith("18555/", final.B.Anchor.EvidenceId);
        Assert.Equal(27117.9m, decimal.Round(final.B.Anchor.Candle.High, 1));
        Assert.Equal(final.B.Anchor.AvailableAtUtc, final.B.FreezeUtc);
        Assert.Contains(final.B.References, r => decimal.Round(r.Price, 1) == 27025.2m);
        var originalClaim = Assert.Single(final.A.Claims);
        foreach (var arm in new[] { final.B, final.C })
        {
            Assert.Equal(CrossingM5Order.CrossingBeforeConfirmation, arm.Order);
            Assert.Equal("SingleBranch", arm.Arbitration.Reason);
            var same = Assert.Single(arm.Claims);
            Assert.Equal(originalClaim.Id, same.Id);
            Assert.Equal(originalClaim.OriginZone!.Formation.Id, same.OriginZone!.Formation.Id);
        }
        Assert.False(validity.GrantsStrategicProgression);
        var probe = NasdaqH4DirectionProbe.FromConfirmation(first.Binding);
        Assert.Equal(H4ResearchDirection.Sell, probe!.Direction);
        Assert.Equal(first.AsOfUtc, probe.AvailableAtUtc);
        Assert.Equal(18580, first.Receipt);
        Assert.Equal(new DateTimeOffset(2026, 12, 17, 15, 40, 0, TimeSpan.Zero), first.EvaluatedM5!.Candle.CloseTimeUtc);
        Assert.Equal(first.AsOfUtc, first.Binding.ConfirmationSupportingCutUtc);
        Assert.Equal("SingleBranch", first.Arbitration.Reason);
        Assert.Empty(first.Arbitration.StructuralChanges);
        var claim = Assert.Single(first.Binding.Claims!);
        Assert.Equal(M5ConfirmationKind.IFVG, claim.Kind);
        Assert.Equal(M5FvgDirection.Bearish, claim.Direction);
        Assert.Equal(27049.6m, decimal.Round(claim.OriginZone!.Formation.LowerBoundary, 1));
        Assert.True(claim.OriginZone.Formation.FormationUtc <= claim.EvidenceCandle.OpenTimeUtc);
        Assert.Null(report.FirstStrategicallyEligible);
        var timeline = Integrated(17).Steps;
        var asia = timeline[0].References.Single(r => r.Category == "AH");
        Assert.Equal("NoDemonstratedCrossing", asia.Progress);
        Assert.Null(asia.CandidateId);
        var london = timeline.Skip(1).Select(s => s.References.Single(r => r.Category == "LH")).ToArray();
        Assert.Single(london.Select(l => l.CandidateId).Distinct());
        Assert.Equal("AwaitingClosedAnchor", london[0].Progress);
        Assert.Equal(8, london.Count(l => l.Replaced));
        Assert.All(london, l => Assert.Equal(H4Compatibility.DirectionIndeterminate, l.Window));
        Assert.All(london.Skip(1), l =>
        {
            Assert.Equal("LL", Assert.Single(l.Target!.Selected!.References).Category);
            Assert.Equal(26527.3m, decimal.Round(l.Target.Selected.Price, 1));
            Assert.Equal(timeline[2].AsOfUtc, l.Target.Selected.SelectedAtUtc);
            Assert.NotEmpty(l.Target.Sources);
            Assert.Null(l.Target.Contact);
            Assert.False(l.GrantsStrategicProgression);
            Assert.Equal("unresolved", l.CandidateValidity);
        });
        Assert.True(london[^1].DocumentaryReady);
        Assert.Equal("SingleBranch", london[^1].TriggerDependent!.Reason);
        Assert.Equal("H4/Preparation/DirectionIndeterminate", london[^1].FirstMaterialBlocker);
        Assert.All(london.SkipLast(1), l => Assert.False(l.DocumentaryReady));
        Assert.Equal(27117.9m, decimal.Round(london[^1].Replacement!.Anchor.Candle.High, 1));
        Assert.Equal(M5ConfirmationKind.IFVG, Assert.Single(london[^1].Replacement!.Claims).Kind);
        Assert.False(report.GrantsStrategicProgression);
    }

    private void Check(int day, long baseline, int sequence, string hash, Action<NasdaqFollowUpCut>? follow = null)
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
        var expectedBlocker = sequence == 15686 ? null : day == 14 ? "RequiredM1CoverageUnavailable" : "UnresolvedTakeTriggerOrder";
        Assert.All(lanes, lane => Assert.Equal(expectedBlocker, lane.GetProperty("lifecycle").GetProperty("blocker").GetString()));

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
        if (sequence is 14290 or 15687 or 17075 or 18455 or 18512 or 18515 or 18580)
        {
            void Inspect(DateTimeOffset at, bool preparationWindow = false)
            {
                var prefix = labels.Where(l => l.ObservedAtHostUtcCandidate <= at).ToArray();
                var last = prefix[^1];
                var through = new Mt5ReceiptPrefixBoundary(last.Sequence, last.Sha256);
                var originalBatch = last.Sequence == sequence ? batch :
                    new LocalMt5CollectorReceiptReader().ReadDiagnosticRange(manifest.SourceDirectory, anchor, through);
                var cut = new Mt5ReceiptCutDiagnostic().Inspect(originalBatch, Mt5ReceiptCutDiagnostic.SupportedSource,
                    through, anchor, prefix);
                if (last.Sequence == sequence)
                    Assert.Equal(latest.GetProperty("prefix_manifest_sha256").GetString(), cut.PrefixManifestSha256);
                NasdaqH4DirectionProbe? probe = last.Sequence is 15687 or 18512 or 18515 or 18580
                    ? new(H4ResearchDirection.Sell, at, last.Sha256) : null;
                var (report, episode) = NasdaqH4ReceiptCompatibility.Evaluate(manifest.Date, at, cut, prefix, probe, preparationWindow);
                output.WriteLine($"H4 {day} {last.Sequence} {at:O} {report.Sources.Count}/{report.RequiredBars} " +
                    $"{report.AvailableByUtc:O} {report.Sources.LastOrDefault()?.Observation.EvidenceId.Split('/')[0]} " +
                    NasdaqCrossingBindingDevelopmentTests.DescribeH4(report));
                Assert.False(report.GrantsStrategicProgression);
                output.WriteLine($"H4 episode {last.Sequence} {episode.Sources.Count} " +
                    NasdaqCrossingBindingDevelopmentTests.DescribeH4(episode));
                if (day is 14 or 15 && !preparationWindow)
                    Assert.Equal(H4Compatibility.InsufficientCoverage, report.Compatibility);
                if (day == 16 && !preparationWindow)
                {
                    Assert.Equal(H4ResearchDirection.Sell, report.Profiles[0].Persistent.Direction);
                    Assert.Equal(H4Compatibility.ConflictingEvidence, episode.Compatibility);
                    Assert.Equal(H4ResearchDirection.Buy, episode.Profiles[1].Retained.Decision.Direction);
                }
                if (day == 17)
                {
                    Assert.Equal(H4Compatibility.DirectionIndeterminate, report.Compatibility);
                    Assert.All(report.Profiles, p => Assert.Equal(H4ResearchStatus.InsufficientConfirmedPivots,
                        p.Evidence.StructureEvidence.Status));
                    var before = last.Sequence < 18480;
                    Assert.Equal(before ? 10 : 14, report.ExpectedCloseUtc.Hour);
                    Assert.StartsWith(before ? "18240/" : "18480/", report.Sources[^1].Observation.EvidenceId);
                    Assert.True(report.AvailableByUtc <= at);
                    Assert.False(report.ExactCloseAvailable);
                    Assert.Equal(H4Compatibility.DirectionIndeterminate, episode.Compatibility);
                    if (!preparationWindow)
                    {
                        var structure = episode.Profiles[0].Evidence.StructureEvidence;
                        Assert.Equal(H4StructureClassification.Mixed, structure.Classification);
                        Assert.Equal(H4HighRelation.LowerHigh, structure.HighRelation);
                        Assert.Equal(H4LowRelation.HigherLow, structure.LowRelation);
                        Assert.Equal(before ? 16 : 17, episode.Sources.Count);
                        Assert.Equal(before ? 26740.8m : 26699.8m,
                            decimal.Round(episode.Sources[^1].Observation.Candle.Close, 1));
                    }
                }
            }
            if (day < 17) Inspect(NasdaqRetrospectiveScope.Preparation(manifest.Date), true);
            if (sequence == 18455)
            {
                var prep = NasdaqRetrospectiveScope.Preparation(manifest.Date);
                Inspect(prep, true);
                Inspect(prep);
                Inspect(prep.AddMinutes(30));
            }
            Inspect(labels[^1].ObservedAtHostUtcCandidate);
        }
        var preparation = latest.GetProperty("preparation").Deserialize<NasdaqProspectiveEntryCut>(json)!;
        var request = new NasdaqConditionalReceiptSimulationRequest(NasdaqConditionalReceiptSimulation.Version,
            manifest.Date, anchor, boundary, labels[^1].ObservedAtHostUtcCandidate, preparation, manifest.Closure);
        if (follow is not null)
        {
            var coverage = NasdaqConditionalH1CoverageCompatibility.FollowUp(request, pin,
                preparation.AsOfUtc, batch, labels, "LH", out var cut, prefixes.Add);
            Assert.Equal(latest.GetProperty("prefix_manifest_sha256").GetString(), coverage.PrefixManifestSha256);
            Assert.Null(coverage.Blocker);
            Assert.NotNull(cut);
            follow(cut);
            return;
        }
        if (sequence == 15687)
        {
            var coverage = NasdaqConditionalH1CoverageCompatibility.FollowUp(request, pin,
                preparation.AsOfUtc, batch, labels, "AH", out var cut);
            Assert.Null(coverage.Blocker);
            var followUp = NasdaqCrossingConfirmationFollowUp.Follow(manifest.Date, [cut!]);
            var validity = NasdaqCausalCandidateValidity.Compare(manifest.Date, followUp.Cuts);
            Assert.Equal("DistinctStructuralReferences", Assert.Single(validity.Transitions).B.Arbitration.Reason);
            Assert.Equal(H4ResearchDirection.Sell, NasdaqH4DirectionProbe.FromConfirmation(cut!.Binding)!.Direction);
            Assert.Equal("DistinctStructuralReferences", followUp.FirstCompatible!.Arbitration.Reason);
            Assert.Null(followUp.FirstStrategicallyEligible);
        }
        var result = NasdaqConditionalH1CoverageCompatibility.CompareStructuralAvailability(request, pin,
            preparation.AsOfUtc, batch, labels, out var comparison, prefixes.Add);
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
            Assert.Null(comparison);
            return;
        }

        Assert.Null(result.Blocker);
        var id = sequence >= 18512 ? "LH" : "AH";
        var binding = result.Binding!.Bindings.Single(b => b.Category == id);
        var arms = comparison!.References.Single(r => r.Category == id);
        Assert.Equal(JsonSerializer.Serialize(binding), JsonSerializer.Serialize(arms.A.Binding));
        foreach (var arm in new[] { arms.A, arms.B, arms.C })
        {
            Assert.False(arm.GrantsStrategicProgression);
            output.WriteLine($"Cut {sequence} {arm.Cut} {arm.Binding.Order} {arm.Arbitration.Reason} " +
                string.Join(",", (arm.Binding.Claims ?? []).Select(c => $"{c.Kind}/{c.FrozenStructuralReference?.Price}/{c.OriginZone?.Formation.LowerBoundary}")));
        }
        var first = binding.Contrast!.FirstDemonstratedCrossing?.Evidence;
        output.WriteLine($"{id} {binding.Reference!.Price} {binding.Order} {binding.Contrast.RequireCrossing} " +
            $"{first?.EvidenceId} {binding.Anchor?.EvidenceId} {binding.Claims?.Count}");
        Assert.Equal(4, result.Comparisons.Count);
        if (day == 15)
        {
            Assert.Equal(new DateTimeOffset(2026, 12, 15, 13, 33, 0, TimeSpan.Zero), arms.EarliestPossibleCrossingUtc);
            Assert.Equal(arms.EarliestPossibleCrossingUtc!.Value.AddMinutes(1), arms.LatestPossibleCrossingUtc);
            if (sequence == 15686)
            {
                Assert.Equal(1, binding.Contrast.DemonstratedCrossingIntervals);
                Assert.Null(arms.B.Binding.Anchor);
                Assert.Null(arms.C.Binding.Claims);
                return;
            }
            Assert.True(arms.B.ContextEvaluated);
            Assert.True(arms.C.ContextEvaluated);
            foreach (var arm in new[] { arms.B, arms.C })
            {
                Assert.Equal("DistinctStructuralReferences", arm.Arbitration.Reason);
                Assert.Equal(2, arm.Arbitration.StructuralChanges.Count);
                Assert.Single(arm.Arbitration.Inversions);
                Assert.Equal(3, arm.Binding.Claims!.Count);
                Assert.All(arm.Binding.Claims, c => Assert.Equal(M5FvgDirection.Bearish, c.Direction));
                Assert.StartsWith("15687/", arm.ConfirmationEvidence!.EvidenceId);
            }
            var second = binding.Contrast.Evidence.Observations.Single(o => o.Evidence.EvidenceId.StartsWith("15687/", StringComparison.Ordinal));
            Assert.Equal(arms.LatestPossibleCrossingUtc, second.Evidence.Candle.OpenTimeUtc);
            Assert.Equal(binding.Anchor!.Candle.CloseTimeUtc, second.Evidence.Candle.CloseTimeUtc);
            Assert.Equal(CrossingM5Order.InsufficientCoverage, binding.Order);
            Assert.Equal(15682, Assert.Single(result.LateStructuralSources(id)).Sequence);
            Assert.StartsWith("15686/", first!.EvidenceId);
            Assert.Equal(2, binding.Contrast.DemonstratedCrossingIntervals);
        }
        else if (day == 16)
        {
            Assert.Equal(binding.Order, arms.B.Binding.Order);
            Assert.Equal(binding.Order, arms.C.Binding.Order);
            Assert.Equal(CrossingM5Order.OrderingUnresolved, binding.Order);
            Assert.Null(first);
        }
        else if (sequence == 18455)
        {
            Assert.Equal(CrossingM5Order.NoDemonstratedCrossing, arms.B.Binding.Order);
            Assert.Null(arms.C.Binding.Claims);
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
                Assert.True(arms.B.ContextEvaluated);
                Assert.True(arms.C.ContextEvaluated);
                Assert.Empty(arms.B.Binding.Claims!);
                Assert.Empty(arms.C.Binding.Claims!);
                Assert.Equal(CrossingM5Order.ConfirmationUnavailable, arms.B.Binding.Order);
                Assert.StartsWith("18510/", arms.LastStructuralDependency!.EvidenceId);
                Assert.True(arms.LastStructuralDependency.AvailableAtUtc < arms.EarliestPossibleCrossingUtc);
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
