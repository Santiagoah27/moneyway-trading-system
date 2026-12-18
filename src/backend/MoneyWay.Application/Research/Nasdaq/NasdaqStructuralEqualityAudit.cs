using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum StructuralTiming { Missing, StrictlyEarlier, BoundaryEquality, Overlap, Later }

public sealed record StructuralEqualitySnapshot(string State, StructuralTiming Timing,
    NasdaqObservedCandle? Dependency, CrossingM5Binding Baseline, CrossingM5Binding Diagnostic,
    IReadOnlyList<ContextualSwingScComparison> Families, NasdaqConfirmationComparison Arbitration)
{
    public bool GrantsStrategicProgression => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool RetroactiveEligibility => false;
}

// Development only. Reconstruct the anchor-close snapshot even when called with a later prefix.
public static class NasdaqStructuralEqualityAudit
{
    public const string Id = "EXP-NQ-PROSPECTIVE-ANCHOR-CLOSE-STRUCTURE-V1";
    private static readonly Timeframe Five = new(5, TimeframeUnit.Minute);

    public static StructuralTiming Classify(DateTimeOffset? available, Candle crossing) =>
        available is null ? StructuralTiming.Missing :
        available < crossing.OpenTimeUtc ? StructuralTiming.StrictlyEarlier :
        available == crossing.OpenTimeUtc ? StructuralTiming.BoundaryEquality :
        available <= crossing.CloseTimeUtc ? StructuralTiming.Overlap : StructuralTiming.Later;

    public static StructuralEqualitySnapshot Evaluate(NasdaqIntegratedPrefix prefix, string category)
    {
        if (prefix.Coverage != NasdaqIntegratedCoverage.StrictDevelopment || prefix.Blocker != null ||
            prefix.Inventory != null || prefix.AsOfUtc.Minute % 5 != 0 || prefix.AsOfUtc.Ticks % TimeSpan.TicksPerMinute != 0)
            throw new ArgumentException("Expected an exact closed Development M5 cutoff.");
        var provider = new MarketDataProviderId("oanda-global-markets-mt5-demo");
        var symbol = new MarketSymbol("US100");
        var rows = prefix.Rows.Where(r => r.Candle.ProviderId == provider && r.Candle.Symbol == symbol &&
            r.Candle.CloseTimeUtc <= r.AvailableAtUtc && r.AvailableAtUtc <= prefix.AsOfUtc &&
            r.AvailableAtUtc.Offset == TimeSpan.Zero && !string.IsNullOrWhiteSpace(r.EvidenceId)).ToArray();
        CrossingM5Report Bind(DateTimeOffset at, StructuralAvailabilityCut mode,
            Action<string, ContextualSwingScReport, M5SequenceResult>? inspect = null) =>
            NasdaqCausalCrossingM5Binding.EvaluatePrepared(prefix.Day, at, provider, symbol, rows,
                prefix.Provenance, null, mode, inspect);
        CrossingM5Binding Lane(CrossingM5Report report) => report.Bindings.Single(b => b.Category == category);
        var baseline = Lane(Bind(prefix.AsOfUtc, StructuralAvailabilityCut.BeforeCrossing));
        IReadOnlyList<ContextualSwingScComparison> families = [];
        var report = Bind(prefix.AsOfUtc, StructuralAvailabilityCut.Confirmation);
        var diagnostic = Lane(report);
        var arbitration = NasdaqSimultaneousConfirmationResearch.Compare(report, category);
        NasdaqObservedCandle? dependency = null;
        var timing = StructuralTiming.Missing;
        StructuralEqualitySnapshot Finish(string state) =>
            new(state, timing, dependency, baseline, diagnostic, families, arbitration);
        if (baseline.Anchor is not { } anchor || baseline.Contrast?.FirstDemonstratedCrossing?.Evidence is not { } hit)
            return Finish("MissingAnchorOrCrossing");
        var start = anchor.Candle.OpenTimeUtc;
        var cutoff = anchor.Candle.CloseTimeUtc;
        dependency = rows.Where(r => r.Candle.Timeframe == Five && r.Candle.CloseTimeUtc <= start)
            .MaxBy(r => r.AvailableAtUtc);
        timing = Classify(dependency?.AvailableAtUtc, hit.Candle);
        if (timing != StructuralTiming.BoundaryEquality || baseline.StructuralEvidence != null ||
            dependency!.Candle.CloseTimeUtc != start || start != hit.Candle.OpenTimeUtc)
            return Finish("OutsideNominalEquality");
        if (rows.Any(r => r.Candle.CloseTimeUtc <= cutoff && r.AvailableAtUtc > cutoff) ||
            baseline.Reference!.AvailableAtUtc >= start)
            return Finish("LateEvidence");
        var frozen = Lane(Bind(cutoff, StructuralAvailabilityCut.Confirmation, (id, sc, _) =>
        {
            if (id == category) families = sc.Comparisons;
        }));
        if (frozen.Anchor?.EvidenceId != anchor.EvidenceId || frozen.StructuralEvidence == null ||
            frozen.Contrast?.FirstDemonstratedCrossing?.Evidence.EvidenceId != hit.EvidenceId)
            return Finish("UnavailableAtAnchorClose");
        if (frozen.Claims?.Count > 0) return Finish("SameAnchorConfirmation");
        var high = baseline.Reference.HighSide;
        var claims = diagnostic.Claims ?? [];
        var first = claims.FirstOrDefault()?.ConfirmedAtUtc;
        // Never follow the original anchor through a revision or an opposing take.
        foreach (var bar in rows.Where(r => r.Candle.Timeframe == Five && r.Candle.OpenTimeUtc >= cutoff &&
            (first == null || r.Candle.CloseTimeUtc <= first)).OrderBy(r => r.Candle.OpenTimeUtc))
        {
            var extension = NasdaqConditionalH1LifecycleProjectorV3.Extends(bar.Candle, anchor.Candle, high);
            var opposite = report.Bindings.Any(b => b.Reference is { } level && level.HighSide != high &&
                AnalyzeLondonAsiaInteractionUseCase.ObserveSide(bar.Candle, level.Price, !high).StrictPenetration);
            if (extension || opposite)
                return Finish(first == bar.Candle.CloseTimeUtc ? "MaterialEventsAtSameCut" :
                    opposite ? "OppositeTakeObserved" : "AnchorRevisionRequired");
        }
        if (first == null) return Finish("WaitingForConfirmation");
        if (first <= cutoff || diagnostic.Order != CrossingM5Order.CrossingBeforeConfirmation ||
            diagnostic.ConfirmationSupportingCutUtc != first)
            return Finish("UnresolvedConfirmationTiming");
        return Finish(arbitration.Reason == "SingleBranch" &&
            arbitration.StructuralChanges.Count + arbitration.Inversions.Count == 1
            ? "ProspectiveDocumentaryConfirmation" : "ArbitrationRequired");
    }
}
