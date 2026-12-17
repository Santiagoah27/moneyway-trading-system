using System.Text.Json;
using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqFollowUpCut(long Receipt, DateTimeOffset AsOfUtc, string Provenance,
    string Coverage, CrossingM5Binding Binding, NasdaqObservedCandle? EvaluatedM5,
    IReadOnlyList<NasdaqObservedCandle> Prefix, IReadOnlyList<ContextualStructuralSelection> References,
    IReadOnlyList<M5ConfirmationDiagnostic> Assertions, NasdaqConfirmationComparison Arbitration,
    NasdaqConfirmationComparison TriggerDependent, bool ExtendsOriginal, IReadOnlyList<string> OppositeTakes)
{
    public int CrossingIntervals => Binding.Contrast?.DemonstratedCrossingIntervals ?? 0;
    internal ContextualLiquidityTrackingResult? Tracking { get; init; }
    public bool ActiveTargetEstablished => false;
    public bool ActiveTriggerEstablished => false;
    public string InvalidationAssessment => OppositeTakes.Count > 0
        ? Binding.Claims?.Count > 0 ? "MaterialEventsAtSameCut" : "OppositeTakeObserved"
        : ExtendsOriginal ? "AnchorReplacementUnresolved" : "NoOppositeTakeObserved";
    public bool HumanValidationRequired => true;
}

public sealed record NasdaqFollowUpReport(IReadOnlyList<NasdaqFollowUpCut> Cuts, string Stop)
{
    public string CandidateId => "EXP-NQ-CAUSAL-CROSSING-CONFIRMATION-FOLLOW-UP-V1";
    public NasdaqFollowUpCut? FirstObserved => Cuts.FirstOrDefault(c => c.Assertions.Count > 0);
    public NasdaqFollowUpCut? FirstCompatible => Stop == "DocumentaryConfirmation" ? Cuts[^1] : null;
    public NasdaqFollowUpCut? FirstStrategicallyEligible => null;
    public string CandidateValidity => "unresolved";
    public bool GrantsStrategicProgression => false;
    public bool CanonicalAdmissionPermitted => false;
}

public static class NasdaqCrossingConfirmationFollowUp
{
    public static NasdaqFollowUpCut Evaluate(DateOnly day, DateTimeOffset asOfUtc, long receipt, string category,
        MarketDataProviderId provider, MarketSymbol symbol, IEnumerable<NasdaqObservedCandle> observations,
        string provenance) => EvaluatePrepared(day, asOfUtc, receipt, category, provider, symbol, observations, provenance, null);

    internal static NasdaqFollowUpCut EvaluatePrepared(DateOnly day, DateTimeOffset asOfUtc, long receipt, string category,
        MarketDataProviderId provider, MarketSymbol symbol, IEnumerable<NasdaqObservedCandle> observations,
        string provenance, NasdaqPreparedH1Inventory? inventory)
    {
        var m1 = new Timeframe(1, TimeframeUnit.Minute);
        var m5 = new Timeframe(5, TimeframeUnit.Minute);
        var h1 = new Timeframe(1, TimeframeUnit.Hour);
        var rows = observations.Where(r => r.Candle.ProviderId == provider && r.Candle.Symbol == symbol &&
            (r.Candle.Timeframe == m1 || r.Candle.Timeframe == m5 || r.Candle.Timeframe == h1) &&
            r.AvailableAtUtc.Offset == TimeSpan.Zero && r.AvailableAtUtc <= asOfUtc &&
            r.Candle.CloseTimeUtc <= r.AvailableAtUtc && !string.IsNullOrWhiteSpace(r.EvidenceId))
            .OrderBy(r => r.Candle.CloseTimeUtc).ThenBy(r => r.EvidenceId, StringComparer.Ordinal).ToArray();
        ContextualStructuralSelection[] references = [];
        ContextualLiquidityTrackingResult? tracking = null;
        M5SequenceResult? sequence = null;
        var report = NasdaqCausalCrossingM5Binding.EvaluatePrepared(day, asOfUtc, provider, symbol, rows, provenance,
            inventory, StructuralAvailabilityCut.BeforeCrossing, (id, sc, result) =>
            {
                if (id != category) return;
                tracking = sc.Tracking;
                references = sc.Comparisons.Select(c => c.StructuralReference).OfType<ContextualStructuralSelection>().ToArray();
                sequence = result;
            });
        var binding = report.Bindings.Single(b => b.Category == category);
        var bar = rows.LastOrDefault(r => r.Candle.Timeframe == m5);
        var anchor = binding.Anchor?.Candle;
        var high = binding.Reference?.HighSide == true;
        var later = bar is not null && anchor is not null && bar.Candle.OpenTimeUtc >= anchor.CloseTimeUtc;
        var extends = later && NasdaqConditionalH1LifecycleProjectorV3.Extends(bar!.Candle, anchor!, high);
        // Only the opposite-take predicate is observable without a selected target or active trigger.
        var opposite = later ? report.Bindings.Select(b => b.Reference).OfType<ContextualLiquidityReference>()
            .Where(r => r.HighSide != high && rows.Any(m => m.Candle.Timeframe == m1 &&
                m.Candle.OpenTimeUtc >= bar!.Candle.OpenTimeUtc && m.Candle.CloseTimeUtc <= bar.Candle.CloseTimeUtc &&
                AnalyzeLondonAsiaInteractionUseCase.ObserveSide(m.Candle, r.Price, r.HighSide).StrictPenetration))
            .Select(r => r.Category).ToArray() : [];
        var assertions = sequence?.Confirmations.Where(c => c.Event.ConfirmedAtUtc == bar?.Candle.CloseTimeUtc).ToArray() ?? [];
        return new(receipt, asOfUtc, provenance, binding.Order == CrossingM5Order.InsufficientCoverage
            ? "InsufficientCoverage" : inventory is null ? "Strict" : "ConditionalClosure", binding, bar, rows,
            references, assertions, NasdaqSimultaneousConfirmationResearch.Compare(report, category),
            NasdaqSimultaneousConfirmationResearch.Compare(report, category, NasdaqConfirmationScope.TriggerDependentLifecycle),
            extends, opposite) { Tracking = tracking };
    }

    // Enumerate on demand so a terminal prefix never reads the next publication.
    internal static string? ValidateNext(DateOnly day, NasdaqFollowUpCut? previous, NasdaqFollowUpCut cut)
    {
        DateTimeOffset end = TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(NasdaqTradingWindowAlignment.Closing),
            NasdaqSupervisedSessionPolicy.Zone);
        static string Identity(NasdaqFollowUpCut cut) => JsonSerializer.Serialize(new
        {
            cut.Coverage, cut.Binding.Category, cut.Binding.Reference?.Price, cut.Binding.Reference?.HighSide,
            cut.Binding.Reference?.SourceCandles, cut.Binding.Reference?.AvailableAtUtc,
            cut.Binding.Contrast?.FirstDemonstratedCrossing,
            cut.Binding.FirstSupportingCutUtc, cut.Binding.Anchor, cut.References
        });

        if (cut.AsOfUtc >= end) return "ExclusiveWindowEnd";
        var binding = cut.Binding;
        if (binding.Reference is { } reference && reference.OperatingDate != day) return "SessionMismatch";
        if (previous is not null && (cut.Receipt <= previous.Receipt || cut.AsOfUtc <= previous.AsOfUtc))
            return "UnresolvedReceiptOrder";
        if (binding.Order is CrossingM5Order.InsufficientCoverage or CrossingM5Order.NoDemonstratedCrossing
            or CrossingM5Order.OrderingUnresolved) return binding.Order.ToString();
        if (binding.Anchor is null || cut.EvaluatedM5 is not { } bar || binding.StructuralEvidence is null)
            return "ContextUnavailable";
        if (bar.Candle.OpenTimeUtc != (previous?.EvaluatedM5?.Candle.CloseTimeUtc ?? binding.Anchor.Candle.OpenTimeUtc))
            return "MissingM5Cut";
        if (previous is not null && (Identity(cut) != Identity(previous) ||
            JsonSerializer.Serialize(previous.Prefix) != JsonSerializer.Serialize(cut.Prefix.Take(previous.Prefix.Count))))
            return "ChangedEvidence";
        return null;
    }

    public static NasdaqFollowUpReport Follow(DateOnly day, IEnumerable<NasdaqFollowUpCut> prefixes)
    {
        DateTimeOffset end = TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(NasdaqTradingWindowAlignment.Closing),
            NasdaqSupervisedSessionPolicy.Zone);
        var cuts = new List<NasdaqFollowUpCut>();
        NasdaqFollowUpReport Stop(string reason) => new(cuts.AsReadOnly(), reason);
        foreach (var cut in prefixes)
        {
            var blocker = ValidateNext(day, cuts.LastOrDefault(), cut);
            if (blocker is "ExclusiveWindowEnd" or "SessionMismatch" or "UnresolvedReceiptOrder") return Stop(blocker);
            cuts.Add(cut);
            if (blocker is not null) return Stop(blocker);
            var binding = cut.Binding;
            var bar = cut.EvaluatedM5!;
            if (cut.OppositeTakes.Count > 0) return Stop(cut.InvalidationAssessment);
            if (binding.Order == CrossingM5Order.CrossingBeforeConfirmation)
                return Stop(binding.ConfirmationSupportingCutUtc <= cut.AsOfUtc &&
                    binding.Claims?.FirstOrDefault()?.ConfirmedAtUtc == bar.Candle.CloseTimeUtc &&
                    cut.Arbitration.Reason is "SingleBranch" or "DistinctStructuralReferences" or "SharedConfirmationClose"
                    ? "DocumentaryConfirmation" : "UnresolvedConfirmation");
            if (bar.Candle.CloseTimeUtc == end.AddMinutes(-5)) return Stop("ExclusiveWindowEnd");
        }
        return Stop("AwaitingNextPrefix");
    }
}
