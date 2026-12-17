using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqConditionalCoverageReport(DateOnly Date, DateTimeOffset AsOfUtc,
    Mt5ReceiptPrefixBoundary Boundary, string? PrefixManifestSha256, string SessionSha256,
    DateTimeOffset ClosureAvailableUtc, NasdaqConditionalClosureTrace? Closure,
    IReadOnlyList<NasdaqProspectiveDecisionCandle> Evidence, string? Blocker, CrossingM5Report? Binding,
    IReadOnlyList<NasdaqConfirmationComparison> Comparisons)
{
    public string CandidateId => NasdaqConditionalH1CoverageCompatibility.CandidateId;
    public bool AuthenticatedTemporalAvailability => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool GrantsStrategicProgression => false;
    public IReadOnlyList<NasdaqProspectiveDecisionCandle> LateStructuralSources(string category)
    {
        var binding = Binding?.Bindings.Single(b => b.Category == category);
        if (binding?.Anchor is not { } anchor) return [];
        return Evidence.Where(item => item.Timeframe == "M5" && item.NominalClose <= anchor.Candle.OpenTimeUtc &&
            item.AvailableBy > anchor.Candle.OpenTimeUtc).ToArray();
    }
}

/// <summary>Receipt-bound research only. Never runs the simulation or resumes a terminal lane.</summary>
internal static class NasdaqConditionalH1CoverageCompatibility
{
    internal const string CandidateId = "EXP-NQ-CONDITIONAL-H1-COVERAGE-COMPATIBILITY-V1";

    internal static NasdaqConditionalCoverageReport Evaluate(NasdaqConditionalReceiptSimulationRequest request,
        NasdaqEvidenceFile authorizedSession, DateTimeOffset closureAvailableUtc,
        Mt5ReceiptBatch batch, IReadOnlyList<Mt5LocalReceiptLabel> journal) =>
        EvaluateCore(request, authorizedSession, closureAvailableUtc, batch, journal, false, out _);

    internal static NasdaqConditionalCoverageReport CompareStructuralAvailability(NasdaqConditionalReceiptSimulationRequest request,
        NasdaqEvidenceFile authorizedSession, DateTimeOffset closureAvailableUtc,
        Mt5ReceiptBatch batch, IReadOnlyList<Mt5LocalReceiptLabel> journal, out StructuralAvailabilityReport? comparison,
        Action<NasdaqIntegratedPrefix>? integrated = null) =>
        EvaluateCore(request, authorizedSession, closureAvailableUtc, batch, journal, true, out comparison, integrated: integrated);

    internal static NasdaqConditionalCoverageReport FollowUp(NasdaqConditionalReceiptSimulationRequest request,
        NasdaqEvidenceFile authorizedSession, DateTimeOffset closureAvailableUtc, Mt5ReceiptBatch batch,
        IReadOnlyList<Mt5LocalReceiptLabel> journal, string category, out NasdaqFollowUpCut? cut,
        Action<NasdaqIntegratedPrefix>? integrated = null)
    {
        NasdaqFollowUpCut? evaluated = null;
        var report = EvaluateCore(request, authorizedSession, closureAvailableUtc, batch, journal, false, out _,
            (observations, provenance, inventory) => evaluated = NasdaqCrossingConfirmationFollowUp.EvaluatePrepared(
                request.Date, request.ObservedThroughHostUtcCandidate, request.Boundary.Sequence, category,
                NasdaqEvidenceSources.Provider, NasdaqEvidenceSources.Instrument, observations, provenance, inventory), integrated);
        cut = evaluated;
        return report;
    }

    private static NasdaqConditionalCoverageReport EvaluateCore(NasdaqConditionalReceiptSimulationRequest request,
        NasdaqEvidenceFile authorizedSession, DateTimeOffset closureAvailableUtc,
        Mt5ReceiptBatch batch, IReadOnlyList<Mt5LocalReceiptLabel> journal, bool compare, out StructuralAvailabilityReport? comparison,
        Action<IReadOnlyList<NasdaqObservedCandle>, string, NasdaqPreparedH1Inventory>? follow = null,
        Action<NasdaqIntegratedPrefix>? integrated = null)
    {
        comparison = null;
        var at = request.ObservedThroughHostUtcCandidate;
        var date = request.Date;
        var labels = journal.Where(r => r.Sequence > request.Anchor.Sequence && r.Sequence <= request.Boundary.Sequence).ToArray();
        var cut = new Mt5ReceiptCutDiagnostic().Inspect(batch, Mt5ReceiptCutDiagnostic.SupportedSource,
            request.Boundary, request.Anchor, labels);
        NasdaqConditionalReceiptSimulationReport? prefix = null;
        var observations = new List<NasdaqObservedCandle>();
        NasdaqPreparedH1Inventory? inventory = null;
        NasdaqConditionalCoverageReport Report(string? blocker, CrossingM5Report? binding = null)
        {
            if (integrated is not null)
            {
                var h4 = NasdaqH4ReceiptCompatibility.ReadRows(date, at, cut, labels);
                integrated(NasdaqIntegratedLifecycleEvidence.Create(date, at, request.Boundary.Sequence,
                    NasdaqIntegratedCoverage.ConditionalReceipt, binding?.Provenance ?? cut.PrefixManifestSha256!,
                    observations, h4, inventory, blocker));
            }
            return new(date, at, request.Boundary, cut.PrefixManifestSha256, authorizedSession.Sha256, closureAvailableUtc,
                prefix?.Closure, prefix?.Evidence ?? [],
                blocker, binding, binding?.Bindings.Select(b =>
                    NasdaqSimultaneousConfirmationResearch.Compare(binding, b.Category)).ToArray() ?? []);
        }

        if (closureAvailableUtc == default || closureAvailableUtc.Offset != TimeSpan.Zero ||
            closureAvailableUtc > request.Preparation.AsOfUtc || closureAvailableUtc > at)
            return Report("ClosureEvidenceUnavailableAtPreparation");
        if (request.Closure is null) return Report("MissingClosureEvidence");
        if (request.Closure.NativeMinusUtcSeconds != NasdaqConditionalProviderClosure.OffsetSeconds)
            return Report("UnsupportedOffset");
        if (NasdaqConditionalProviderClosure.Declare(request.Closure, date) is null ||
            !MatchesSession(authorizedSession, request) ||
            Mt5CausalAvailabilityCommand.ReadClosureResearchEvidence(request.Closure) is not { } quotes)
            return Report("UnsupportedOrUnverifiedClosure");
        if (labels.LongLength != request.Boundary.Sequence - request.Anchor.Sequence ||
            labels.Where((label, index) => label.Sequence != request.Anchor.Sequence + index + 1).Any())
            return Report("ReceiptSequenceGap");

        prefix = NasdaqConditionalReceiptSimulation.Project(request, cut, labels, date, batch, quotes, out var projection);
        if (prefix.Closure is { Slots: not null } trace)
        {
            var slots = ClassifySlots(trace, cut.Exclusions);
            prefix = prefix with { Closure = trace with { Slots = slots } };
            if (slots.Any(slot => slot.Status == "IncompleteAcquisition")) return Report("IncompleteH1Acquisition");
            if (slots.Any(slot => slot.Status == "UnknownInterval")) return Report("AmbiguousH1Coverage");
        }
        if (prefix.Blocker is not null || projection is null) return Report(prefix.Blocker ?? "ProjectionUnavailable");
        inventory = projection.Admission.Inventory;
        var london = inventory.Sessions[1].StartUtc;
        var preparation = inventory.Sessions[1].EndUtc;
        if (at > projection.EntryEnd) return Report("OutsideResearchWindow");

        var samples = cut.Samples.ToDictionary(s => (s.Timeframe, s.OpenTimeNative.Raw));
        var bars = projection.Streams.SelectMany(stream => stream.Candles)
            .ToDictionary(c => (c.Timeframe, c.CloseTimeUtc));
        foreach (var item in prefix.Evidence)
        {
            if (!samples.TryGetValue((item.Timeframe, item.NativeOpen.Raw), out var sample) ||
                sample.FirstUsableHistorical.Receipt.Sequence != item.Sequence ||
                sample.FirstUsableHistorical.Receipt.ProbeSha256 != item.ProbeSha256)
                return Report("ReceiptProvenanceMismatch");
            if (!sample.FirstUsableHistorical.Usable) return Report("IncompleteAcquisition");
            var candle = bars[(NasdaqEvidenceCoverage.Timeframes[item.Timeframe], item.NominalClose)];
            observations.Add(new(candle, item.AvailableBy, FormattableString.Invariant(
                $"{item.Sequence}/{item.ReceiptSha256}/{item.ProbeSha256}/{item.Timeframe}/{item.NativeOpen.Raw}")));
        }

        for (var close = london.AddMinutes(1); close <= at; close = close.AddMinutes(1))
        {
            if (!bars.ContainsKey((NasdaqEvidenceCoverage.Timeframes["M1"], close)))
                return Report("RequiredM1CoverageUnavailable");
            if (close.Minute % 5 == 0 && !bars.ContainsKey((NasdaqEvidenceCoverage.Timeframes["M5"], close)))
                return Report("RequiredM5CoverageUnavailable");
        }
        if (at < preparation.AddMinutes(30)) return Report("BeforeEntryWindow");
        var provenance = $"{CandidateId}/{projection.Admission.Trace.ProvenanceSha256}/{cut.PrefixManifestSha256}";
        var binding = NasdaqCausalCrossingM5Binding.EvaluatePrepared(date, at, NasdaqEvidenceSources.Provider,
            NasdaqEvidenceSources.Instrument, observations, provenance, inventory);
        follow?.Invoke(observations, provenance, inventory);
        if (compare)
            comparison = NasdaqM5StructuralAvailabilityResearch.ComparePrepared(date, at, NasdaqEvidenceSources.Provider,
                NasdaqEvidenceSources.Instrument, observations, provenance, inventory);
        return Report(binding.Bindings.All(b => b.Contrast is null) ? "InsufficientCoverage" : null, binding);
    }

    internal static NasdaqClosureAwareSlot[] ClassifySlots(NasdaqConditionalClosureTrace trace,
        IReadOnlyList<Mt5ReceiptCutExclusion> exclusions)
    {
        var excluded = exclusions.Where(e => e.Timeframe == "H1").ToLookup(e => e.OpenTimeNative.Raw);
        return trace.Slots!.Select(slot =>
        {
            var native = slot.OpenUtc.ToUnixTimeSeconds() + trace.NativeMinusUtcSeconds;
            if (!excluded.Contains(native)) return slot;
            var incomplete = excluded[native].Any(e => e.Reason == "no_usable_historical_observation");
            return slot with { Coverage = "Unresolved", Status = incomplete ? "IncompleteAcquisition" : "UnknownInterval", Candle = null };
        }).ToArray();
    }

    private static bool MatchesSession(NasdaqEvidenceFile pin, NasdaqConditionalReceiptSimulationRequest request)
    {
        try
        {
            var manifest = JsonSerializer.Deserialize<NasdaqConditionalDemoObserverManifest>(
                NasdaqEvidenceSources.ReadPinned(pin.Path, pin.Sha256), Mt5CausalAvailabilityCommand.Json);
            return manifest is { Schema: NasdaqConditionalDemoObserver.Schema } && manifest.Date == request.Date &&
                JsonSerializer.Serialize(manifest.Closure) == JsonSerializer.Serialize(request.Closure);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or JsonException)
        {
            return false;
        }
    }
}
