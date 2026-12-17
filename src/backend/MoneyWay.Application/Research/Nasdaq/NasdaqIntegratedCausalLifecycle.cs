using System.Text.Json;
using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum NasdaqIntegratedCoverage { StrictDevelopment, ConditionalReceipt }

public sealed record NasdaqIntegratedConfiguration(NasdaqIntegratedCoverage Coverage)
{
    public string CandidateId => "EXP-NQ-INTEGRATED-CAUSAL-LIFECYCLE-V1";
    public string Id => $"{CandidateId}/{Coverage}/Crossing-B/Structural-B/Validity-ABC/SessionTarget-V3/Arbitration-ABC/1130";
    public string H4 => "EXP-NQ-CAUSAL-H4-DIRECTIONAL-COMPATIBILITY-V1";
    public string FollowUp => "EXP-NQ-CAUSAL-CROSSING-CONFIRMATION-FOLLOW-UP-V1";
    public string Window => NasdaqTradingWindowAlignment.ConfigurationId;
    public string Crossing => NasdaqObservableLiquidityCrossingCandidate.CandidateId;
    public string Structural => NasdaqM5StructuralAvailabilityResearch.CandidateId;
    public string Validity => NasdaqCausalCandidateValidity.CandidateId;
    public string Arbitration => NasdaqSimultaneousConfirmationResearch.CandidateId;
}

public sealed record NasdaqIntegratedPrefix(DateOnly Day, DateTimeOffset AsOfUtc, long Sequence,
    NasdaqIntegratedCoverage Coverage, string Provenance, IReadOnlyList<NasdaqObservedCandle> Rows,
    NasdaqH4DirectionReport Preparation, NasdaqH4DirectionReport Window,
    NasdaqH4DirectionReport Episode, string? Blocker = null)
{
    internal NasdaqPreparedH1Inventory? Inventory { get; init; }
}

public sealed record NasdaqIntegratedTarget(string Status, NasdaqConditionalLifecycleTarget? Selected,
    NasdaqObservedCandle? Contact, IReadOnlyList<ContextualLiquidityReference> Considered,
    IReadOnlyList<NasdaqObservedCandle> Sources);

public sealed record NasdaqIntegratedReference(string Category, decimal? Price, string? CandidateId,
    H4ResearchDirection? Direction, H4Compatibility Preparation, H4Compatibility Window, H4Compatibility Episode,
    IReadOnlyList<NasdaqLiquidityObservation> Events, NasdaqObservedCandle? Crossing, int DemonstratedIntervals,
    NasdaqObservedCandle? OriginalAnchor, NasdaqObservedCandle? EvaluatedM5, NasdaqAnchorAssessment? Persistence,
    NasdaqAnchorAssessment? Replacement, NasdaqAnchorAssessment? Cancellation,
    bool Replaced, NasdaqIntegratedTarget? Target, NasdaqCandidateInvalidation? Invalidation,
    NasdaqConfirmationComparison? TriggerDependent, string Progress, bool DocumentaryReady,
    IReadOnlyList<string> Blockers)
{
    public string? FirstMaterialBlocker => Blockers.FirstOrDefault();
    public string CandidateValidity => Target?.Status == "ActiveTargetReached" ? "Invalidated" : "unresolved";
    public string StrategicEligibility => Target?.Status == "ActiveTargetReached" ? "failed" : "human_validation_required";
    public bool GrantsStrategicProgression => false;
}

public sealed record NasdaqIntegratedStep(DateTimeOffset AsOfUtc, long Sequence, string ConfigurationId,
    string Provenance, string? CoverageBlocker, NasdaqH4DirectionReport Preparation,
    NasdaqH4DirectionReport Window, NasdaqH4DirectionReport Episode,
    IReadOnlyList<NasdaqIntegratedReference> References);

public sealed record NasdaqIntegratedTrace(DateOnly Day, NasdaqIntegratedConfiguration Configuration,
    IReadOnlyList<NasdaqIntegratedStep> Steps, string Stop)
{
    public bool CanonicalAdmissionPermitted => false;
    public bool GrantsStrategicProgression => false;
    public bool EntryAuthorized => false;
}

/// <summary>One bounded replay per invocation. No state survives the run or enters a deployed lane.</summary>
public static class NasdaqIntegratedCausalLifecycle
{
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe H1 = new(1, TimeframeUnit.Hour);

    private sealed class Lineage(string id, NasdaqObservedCandle crossing, decimal price)
    {
        internal string Id { get; } = id;
        internal NasdaqObservedCandle Crossing { get; } = crossing;
        internal decimal Price { get; } = price;
        internal List<NasdaqFollowUpCut> Anchors { get; } = [];
        internal NasdaqIntegratedTarget? Target { get; set; }
        internal NasdaqCandidateTransition? Last { get; set; }
        internal NasdaqCandidateInvalidation? Invalidation { get; set; }
        internal string? Terminal { get; set; }
    }

    public static NasdaqIntegratedTrace Run(DateOnly day, NasdaqIntegratedConfiguration configuration,
        DateTimeOffset throughUtc, IEnumerable<NasdaqIntegratedPrefix> prefixes)
    {
        if (throughUtc.Offset != TimeSpan.Zero || !Enum.IsDefined(configuration.Coverage))
            throw new ArgumentException("Explicit UTC frontier and known coverage required.");
        DateTimeOffset Boundary(TimeOnly time) => TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(time), NasdaqSupervisedSessionPolicy.Zone);
        var steps = new List<NasdaqIntegratedStep>();
        var lineages = new Dictionary<string, Lineage>();
        var observed = new HashSet<(string, string, NasdaqLiquidityPriceRelation)>();
        var end = Boundary(NasdaqTradingWindowAlignment.Closing);
        var clock = configuration.Coverage == NasdaqIntegratedCoverage.StrictDevelopment
            ? H4ClockBasis.DevelopmentNominalPlusThree : H4ClockBasis.DecemberReceiptPlusTwo;
        NasdaqIntegratedTrace Finish(string reason) => new(day, configuration, steps.AsReadOnly(), reason);
        foreach (var prefix in prefixes)
        {
            var at = prefix.AsOfUtc;
            if (at > throughUtc) break;
            if (at >= end) return Finish("ExclusiveWindowEnd");
            if (prefix.Day != day || at.Offset != TimeSpan.Zero || prefix.Coverage != configuration.Coverage ||
                prefix.Window.AsOfUtc != at || prefix.Episode.AsOfUtc != at ||
                new[] { prefix.Preparation, prefix.Window, prefix.Episode }.Any(h =>
                    h.Clock != clock || h.AvailableByUtc > h.AsOfUtc || h.ExpectedCloseUtc > h.AsOfUtc) ||
                prefix.Preparation.AsOfUtc != Boundary(NasdaqTradingWindowAlignment.Preparation) ||
                prefix.Preparation.AsOfUtc > at || string.IsNullOrWhiteSpace(prefix.Provenance))
                return Finish("InconsistentPrefix");
            if (steps.LastOrDefault() is { } prior && (prior.AsOfUtc >= at || prior.Sequence >= prefix.Sequence))
                return Finish("UnresolvedReceiptOrder");
            void Record(string? blocker, IReadOnlyList<NasdaqIntegratedReference> references) =>
                steps.Add(new(at, prefix.Sequence, configuration.Id, prefix.Provenance, blocker,
                    prefix.Preparation, prefix.Window, prefix.Episode, references));

            if (prefix.Blocker is { } missing)
            {
                Record(missing, []);
                return Finish(missing);
            }
            if (at < Boundary(NasdaqTradingWindowAlignment.Opening))
            {
                Record("BeforeEntryWindow", []);
                continue;
            }
            if ((configuration.Coverage == NasdaqIntegratedCoverage.ConditionalReceipt) != (prefix.Inventory is not null))
                return Finish("CoveragePolicyMismatch");
            var cuts = new[] { "AH", "AL", "LH", "LL" }.Select(category =>
                NasdaqCrossingConfirmationFollowUp.EvaluatePrepared(day, at, prefix.Sequence, category,
                    new("oanda-global-markets-mt5-demo"), new("US100"), prefix.Rows, prefix.Provenance, prefix.Inventory)).ToArray();
            if (cuts.All(c => c.Binding.Contrast is null))
            {
                Record("InsufficientCoverage", []);
                return Finish("InsufficientCoverage");
            }
            var crossingCount = cuts.Count(c => c.Binding.Contrast?.FirstDemonstratedCrossing is not null);
            var references = new List<NasdaqIntegratedReference>();
            foreach (var cut in cuts)
            {
                var binding = cut.Binding;
                var category = binding.Category;
                var contrast = binding.Contrast!;
                var crossing = contrast.FirstDemonstratedCrossing?.Evidence;
                var events = contrast.Evidence.Observations.Where(o =>
                    observed.Add((category, o.Evidence.EvidenceId, o.Relation))).ToArray();
                H4ResearchDirection? direction = crossing is null ? null :
                    binding.Reference!.HighSide ? H4ResearchDirection.Sell : H4ResearchDirection.Buy;
                H4Compatibility Context(NasdaqH4DirectionReport report) => report.Blocker is not null ?
                    H4Compatibility.InsufficientCoverage : NasdaqH4DirectionalCompatibility.Compare(report.Directions, direction);
                var prep = Context(prefix.Preparation);
                var window = Context(prefix.Window);
                var episode = Context(prefix.Episode);
                var blockers = new List<string>();
                var progress = binding.Order.ToString();
                var ready = false;
                lineages.TryGetValue(category, out var lane);
                if (crossing is null)
                {
                    if (lane is not null) return Finish("ChangedCrossingEvidence");
                    blockers.Add(progress);
                }
                else
                {
                    if (lane is null)
                    {
                        lane = new(FormattableString.Invariant($"{day:yyyyMMdd}/{category}/{crossing.EvidenceId}"),
                            crossing, binding.Reference!.Price);
                        lineages.Add(category, lane);
                    }
                    if (lane.Price != binding.Reference!.Price ||
                        JsonSerializer.Serialize(lane.Crossing) != JsonSerializer.Serialize(crossing))
                        return Finish("ChangedCrossingEvidence");
                    if (binding.Anchor is null) progress = "AwaitingClosedAnchor";
                    else if (binding.StructuralEvidence is null) lane.Terminal ??= "StructuralAvailabilityUnavailable";
                    else if (lane.Terminal is null)
                        Advance(day, cut, lane);

                    var transition = lane.Last;
                    progress = lane.Terminal ?? (transition?.Replaced == true ? "AnchorReplaced" :
                        transition is null ? progress : "AwaitingConfirmation");
                    if (lane.Terminal is "StructuralAvailabilityUnavailable" or "MissingM5Cut" or "ChangedEvidence")
                        blockers.Add(lane.Terminal);
                    foreach (var (name, value) in new[] { ("Preparation", prep), ("Window", window), ("Episode", episode) })
                        if (value != H4Compatibility.DirectionSupported) blockers.Add($"H4/{name}/{value}");
                    blockers.Add("H4/HumanDirectionRequired");
                    if (crossingCount > 1) blockers.Add("CandidateIndependenceUnresolved");
                    if (contrast.UnresolvedOrderBeforeFirstDemonstratedCrossing) blockers.Add("PriorOrderingUnresolved");
                    if (contrast.DemonstratedCrossingIntervals > 1) blockers.Add("RepeatedCrossingNotIndependent");
                    if (lane.Target?.Status != "Tracking") blockers.Add(lane.Target?.Status ?? "TargetNotEstablished");
                    if (lane.Invalidation?.Confirmed != true) blockers.Add("CandidateValidityUnresolved");
                    if (lane.Invalidation?.Evidence is not null) blockers.Add(lane.Invalidation.Reason);
                    if (transition?.B is { } revised)
                    {
                        if (revised.Arbitration.ArbitrationUnresolved || revised.Arbitration.StructuralChanges.Count > 1 ||
                            revised.Arbitration.Inversions.Count > 1) blockers.Add(revised.Arbitration.Reason);
                        ready = lane.Terminal == "DocumentaryConfirmation" && revised.Compatible &&
                            !revised.Arbitration.ArbitrationUnresolved && revised.Arbitration.StructuralChanges.Count +
                            revised.Arbitration.Inversions.Count == 1;
                    }
                    if (progress == "DocumentaryConfirmation")
                        progress = ready ? "DownstreamDocumentaryReady" : "TriggerArbitrationUnresolved";
                    if (!ready) blockers.Add(progress);
                    blockers.Add("TemporalAuthenticationRequired");
                    if (prefix.Inventory is not null) blockers.Add("ConditionalClosureOnly");
                }
                var last = lane?.Last;
                references.Add(new(category, binding.Reference?.Price, lane?.Id, direction, prep, window, episode,
                    events, crossing, contrast.DemonstratedCrossingIntervals, binding.Anchor, cut.EvaluatedM5,
                    last?.A, last?.B, last?.C, last?.Cut.Receipt == cut.Receipt && last.Replaced,
                    lane?.Target, lane?.Invalidation, last is null ? null : TriggerDependent(last),
                    progress, ready, blockers.Distinct().ToArray()));
            }
            Record(null, references);
        }
        return Finish(throughUtc >= end ? "ExclusiveWindowEnd" : "AsOfUtc");
    }

    private static NasdaqConfirmationComparison TriggerDependent(NasdaqCandidateTransition transition)
    {
        var active = transition.B;
        if (active.Anchor.EvidenceId == transition.A.Anchor.EvidenceId) return transition.Cut.TriggerDependent;
        var comparison = active.Arbitration;
        return NasdaqSimultaneousConfirmationResearch.Evaluate(comparison.AsOfUtc,
            comparison.StructuralChanges.Concat(comparison.Inversions).SelectMany(e => e.Assertions),
            NasdaqConfirmationScope.TriggerDependentLifecycle, active.Order, active.Anchor);
    }

    private static void Advance(DateOnly day, NasdaqFollowUpCut cut, Lineage lane)
    {
        if (lane.Anchors.LastOrDefault()?.EvaluatedM5?.Candle.CloseTimeUtc != cut.EvaluatedM5!.Candle.CloseTimeUtc)
        {
            if (NasdaqCrossingConfirmationFollowUp.ValidateNext(day, lane.Anchors.LastOrDefault(), cut) is { } blocker)
            {
                lane.Terminal = blocker;
                return;
            }
            lane.Anchors.Add(cut);
            lane.Target ??= SelectTarget(cut);
            var validity = NasdaqCausalCandidateValidity.Compare(day, lane.Anchors, lane.Target.Selected);
            if (validity.Transitions.Count != lane.Anchors.Count)
            {
                lane.Terminal = validity.Stop;
                return;
            }
            lane.Last = validity.Transitions[^1];
            lane.Invalidation = lane.Last.Invalidation;
        }
        var current = lane.Last!;
        if (lane.Target?.Selected is { } target)
        {
            var sell = cut.Binding.Reference!.HighSide;
            var hit = cut.Prefix.FirstOrDefault(m => m.Candle.Timeframe == M1 && m.Candle.CloseTimeUtc > target.SelectedAtUtc &&
                (sell ? m.Candle.Low <= target.Price : m.Candle.High >= target.Price));
            if (hit is not null)
            {
                var collision = hit.Candle.OpenTimeUtc < target.SelectedAtUtc ||
                    (current.B.Claims.Count > 0 || current.Replaced) &&
                    hit.Candle.CloseTimeUtc == cut.EvaluatedM5.Candle.CloseTimeUtc;
                lane.Terminal = collision ? "TargetOrderUnresolved" : "ActiveTargetReached";
                lane.Target = lane.Target with { Status = lane.Terminal, Contact = hit };
                lane.Invalidation = new(lane.Terminal, hit, target.References.Select(r => r.Id).ToArray(), target);
                return;
            }
        }
        if (current.B.Terminal) lane.Terminal = current.B.State;
    }

    // Mirror the frozen conditional projector's private nearest-favorable session policy.
    // No structural fallback or selection using the subsequent path.
    private static NasdaqIntegratedTarget SelectTarget(NasdaqFollowUpCut cut)
    {
        var anchor = cut.Binding.Anchor!.Candle;
        var sell = cut.Binding.Reference!.HighSide;
        var nearest = cut.Tracking!.References.Select(r => r.Reference).Where(r => r.HighSide != sell &&
                (sell ? r.Price < anchor.Close : r.Price > anchor.Close))
            .GroupBy(r => r.Price).MinBy(g => Math.Abs(g.Key - anchor.Close));
        if (nearest is null) return new("FavorableTargetUnavailable", null, null, [], []);
        var levels = nearest.OrderBy(r => r.Id, StringComparer.Ordinal).ToArray();
        var sources = cut.Prefix.Where(row => row.Candle.Timeframe == H1 &&
            levels.Any(level => level.SourceCandles.Any(c => c.OpenTimeUtc == row.Candle.OpenTimeUtc))).ToArray();
        var start = levels.Min(r => r.ObservationFromUtc);
        var hit = cut.Prefix.FirstOrDefault(row => row.Candle.Timeframe == M1 &&
            row.Candle.OpenTimeUtc >= start && row.Candle.CloseTimeUtc <= anchor.CloseTimeUtc &&
            (sell ? row.Candle.Low <= nearest.Key : row.Candle.High >= nearest.Key));
        if (hit is not null) return new("TargetReachedBeforeSelection", null, hit, levels, sources);
        return new("Tracking", new(nearest.Key, levels, cut.AsOfUtc), null, levels, sources);
    }
}
