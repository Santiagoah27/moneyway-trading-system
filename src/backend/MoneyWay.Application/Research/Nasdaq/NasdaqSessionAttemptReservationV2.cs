using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqReservationExecutionEvidence(NasdaqProtectionQuote Quote, NasdaqProtectionSpecification Specification);

public sealed record NasdaqProspectiveProtectionReview(string Profile, string Status, M5StructuralPivot? Pivot = null,
    NasdaqProtectionFeasibilityAssessment? Execution = null,
    [property: System.Text.Json.Serialization.JsonIgnore] M5StructuralStopObservation? Reference = null);

public sealed record NasdaqReservationEvent(NasdaqResearchSimulationOutcome Outcome, bool EligibleAtModeledEntry,
    string EligibilityReason, bool RejectedBeforeReservation, NasdaqProtectionFeasibilityAssessment? ExecutionFeasibility);

public sealed record NasdaqReservationEvaluation(IReadOnlyList<NasdaqReservationEvent> Events,
    string? ReservationEventId, DateTimeOffset? ReservedAtUtc, DateTimeOffset? EntryEvidenceCloseUtc,
    IReadOnlyList<string> AmbiguousCandidateIds, IReadOnlyList<string> SubsequentEligibleEventIds, bool EarlierFrozenReservationWouldBlockEntry)
{
    public int DetectedSetups => Events.Count;
    public int RejectedBeforeReservation => Events.Count(row => row.RejectedBeforeReservation);
    public string? SimulatedEntryId => ReservationEventId;
}

public sealed record NasdaqReservationLaneComparison(string StopProfile, StructuralTargetPolicy TargetPolicy,
    NasdaqResearchSessionReservation FrozenReservation, IReadOnlyList<NasdaqResearchSimulationOutcome> FrozenOutcomes,
    NasdaqReservationEvaluation AfterResearchRequirements, NasdaqReservationEvaluation AfterExecutionFeasibility);

public sealed record NasdaqReservationArmComparison(string Arm, IReadOnlyList<NasdaqReservationLaneComparison> Lanes);

public sealed record NasdaqSessionAttemptReservationComparison(IReadOnlyList<NasdaqReservationArmComparison> Arms)
{
    public string CandidateId => NasdaqSessionAttemptReservationV2.CandidateId;
    public bool IndependentDatasetQualified => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

/// <summary>Opt-in matched comparison. All lanes retain the existing setup geometry, timing model and outcome simulation.</summary>
public static class NasdaqSessionAttemptReservationV2
{
    public const string CandidateId = "EXP-NQ-SESSION-ATTEMPT-RESERVATION-V2";
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);

    public static IReadOnlyList<NasdaqProspectiveProtectionReview> ReviewProspective(NasdaqDownstreamGeometry geometry,
        CandleSeries m5, DateTimeOffset asOfUtc, bool fvgPassed, Mt5CorrelatedExecutionInput? correlated)
    {
        return geometry.Stops.Select(Review).ToArray();

        NasdaqProspectiveProtectionReview Review(M5StructuralStopObservation stop)
        {
            var profile = stop.Profile.Id;
            if (!fvgPassed) return new(profile, "RequiredContinuationFvgUnavailableAtRealignment");
            if (stop.AsOfUtc > asOfUtc) return new(profile, "SetupNotYetObservable");
            if (NasdaqActiveStructuralStop.Select(stop, m5) is not { } pivot)
                return new(profile, "ActiveProtectiveStopUnavailable");
            var buy = stop.Direction == M5FvgDirection.Bullish;
            var rejection = CheckStop(pivot, buy, stop.AsOfUtc, m5, asOfUtc);
            if (rejection is not null) return new(profile, rejection, pivot);
            var evidence = correlated?.Evidence.At(asOfUtc, m5.ProviderId, m5.Symbol, correlated.Qualification);
            var assessment = evidence?.Input is { } input
                ? NasdaqExecutableStructuralProtection.AssessExecution(asOfUtc, buy, pivot.Price,
                    buy ? input.Quote.Ask : input.Quote.Bid, input.Quote, input.Specification)
                : new(NasdaqProtectionFeasibilityStatus.EvidenceUnavailable, evidence?.Reason ?? "DecisionQuoteUnavailable");
            return new(profile, "ActiveProtectionObserved", pivot, assessment, stop);
        }
    }

    private sealed record EntryAssessment(NasdaqResearchSimulationOutcome Setup, NasdaqResearchSimulationOutcome Assessed,
        NasdaqProtectionFeasibilityAssessment? Feasibility)
    {
        public bool IsEligible(bool requireFeasibility) => Assessed.EntryUtc.HasValue &&
            (!requireFeasibility || Feasibility?.Status == NasdaqProtectionFeasibilityStatus.FeasibleUnderObservedConstraints);
    }

    public static NasdaqSessionAttemptReservationComparison Compare(NasdaqH4ScenarioComparison comparison,
        CandleSeries m1, CandleSeries m5, bool nextBarOpen, bool requireFvg = false,
        bool useActiveStop = false, NasdaqActiveStructuralTarget? activeTarget = null,
        IReadOnlyDictionary<string, NasdaqReservationExecutionEvidence>? executionEvidence = null,
        IReadOnlyDictionary<string, Mt5CorrelatedExecutionInput>? correlatedExecution = null)
    {
        var report = comparison.Baseline;
        if (m1.Timeframe != M1 || m1.ProviderId.Value != report.Provider || m1.Symbol.Value != report.Instrument ||
            m5.Timeframe != M5 || m5.ProviderId != m1.ProviderId || m5.Symbol != m1.Symbol)
            throw new ArgumentException("Reservation evidence must match the original synchronized M1 and M5 research series.");
        if (activeTarget is not null && !useActiveStop)
            throw new ArgumentException("The structural target comparison requires the active stop component.", nameof(useActiveStop));
        if (executionEvidence is not null && correlatedExecution is not null)
            throw new ArgumentException("Use one execution evidence source per comparison.", nameof(correlatedExecution));

        var cutoff = report.ReplayCutoff.RequestedUtc;
        var window = report.Window.Candidate!;
        var closed = NasdaqResearchTradeSimulation.ReadClosedMinutes(m1, cutoff);
        var confirmed = requireFvg ? NasdaqResearchFvgConfirmation.Inspect(comparison)
            .ToDictionary(arm => arm.Arm, arm => arm.ConfirmedSetupIds(), StringComparer.Ordinal) : null;
        return new(NasdaqResearchTradeSimulation.Project(comparison, useActiveStop ? m5 : null, activeTarget,
            includeIncompleteGeometry: true).Select(arm =>
            new NasdaqReservationArmComparison(arm.Id, arm.Lanes.Select(lane => CompareLane(lane,
                window.StartUtc, window.EndUtc, cutoff, closed, m5, nextBarOpen, confirmed?[arm.Id], executionEvidence, correlatedExecution))
                .ToArray())).ToArray());
    }

    internal static NasdaqReservationLaneComparison CompareLane(NasdaqResearchTradeSimulation.Lane lane,
        DateTimeOffset start, DateTimeOffset end, DateTimeOffset cutoff, IReadOnlyDictionary<DateTimeOffset, Candle> closed,
        CandleSeries m5, bool nextBarOpen, IReadOnlySet<string>? confirmed = null,
        IReadOnlyDictionary<string, NasdaqReservationExecutionEvidence>? evidence = null,
        IReadOnlyDictionary<string, Mt5CorrelatedExecutionInput>? correlatedExecution = null)
    {
        var visible = lane.Setups.Where(setup => setup.Outcome.AvailableAtUtc <= cutoff)
            .OrderBy(setup => setup.Outcome.AvailableAtUtc).ThenBy(setup => setup.Outcome.RealignmentId, StringComparer.Ordinal).ToArray();
        var outcomes = visible.Where(setup => setup.InFrozenSetupSet).Select(setup => setup.Outcome).ToArray();
        var frozen = NasdaqResearchTradeSimulation.SessionReservation(outcomes, start, end, cutoff);
        var frozenOutcomes = NasdaqResearchTradeSimulation.EvaluateLane(outcomes, start, end, cutoff, closed, nextBarOpen, confirmed);
        var assessments = visible.Select(Assess).ToArray();
        return new(lane.StopProfile, lane.TargetPolicy, frozen, frozenOutcomes,
            Reserve(assessments, frozen, cutoff, closed, requireFeasibility: false),
            Reserve(assessments, frozen, cutoff, closed, requireFeasibility: true));

        EntryAssessment Assess(NasdaqResearchTradeSimulation.Setup candidate)
        {
            var setup = candidate.Outcome;
            if (!NasdaqResearchTradeSimulation.InEntryWindow(setup, start, end, cutoff))
                return new(setup, setup with { Reason = "SetupOutsideVisibleEntryWindow" }, null);
            if (!candidate.InFrozenSetupSet)
                return new(setup, setup with { Reason = "ExistingSetupGeometryUnavailable" }, null);
            if (!NasdaqResearchTradeSimulation.FvgConfirmed(setup, confirmed))
                return new(setup, setup with { Reason = "RequiredContinuationFvgUnavailableAtRealignment" }, null);
            if (setup.Stop is null || setup.Target is null) return new(setup, setup, null);

            var entry = NasdaqResearchTradeSimulation.EvaluateEntry(setup, end, cutoff, closed, nextBarOpen);
            if (entry.EntryUtc is not { } at || entry.EntryPrice is not { } price) return new(setup, entry, null);
            if (price <= 0m || setup.Stop <= 0m || setup.Target <= 0m)
                return new(setup, setup with { Reason = "NonPositiveEntryGeometry" }, null);
            if (CheckStop(candidate, m5, at) is { } rejection)
                return new(setup, setup with { Reason = rejection }, null);

            var input = evidence?.GetValueOrDefault(setup.RealignmentId);
            var correlated = correlatedExecution?.GetValueOrDefault(setup.RealignmentId);
            var buy = setup.Direction == M5FvgDirection.Bullish;
            var feasibility = correlated is null
                ? NasdaqExecutableStructuralProtection.AssessExecution(at, buy, setup.Stop.Value, price, input?.Quote, input?.Specification)
                : correlated.Assess(at, m5.ProviderId, m5.Symbol, buy, setup.Stop.Value, price);
            return new(setup, entry, feasibility);
        }
    }

    private static string? CheckStop(NasdaqResearchTradeSimulation.Setup candidate, CandleSeries m5, DateTimeOffset entryAt)
        => CheckStop(candidate.SelectedStop, candidate.Outcome.Direction == M5FvgDirection.Bullish,
            candidate.Outcome.AvailableAtUtc, m5, entryAt);

    internal static string? CheckStop(M5StructuralPivot? pivot, bool buy, DateTimeOffset signal, CandleSeries m5,
        DateTimeOffset entryAt)
    {
        if (pivot is null || pivot.ConfirmedAtUtc > signal)
            return "ConfirmedProtectiveStopUnavailable";
        var closed = m5.Candles.TakeWhile(candle => candle.CloseTimeUtc <= entryAt).ToArray();
        if (NasdaqActiveStructuralStop.FirstAdverseClose(closed, pivot, buy) is not null)
            return "SelectedProtectiveStopInvalidated";
        if (!closed.Any(candle => candle.OpenTimeUtc == pivot.ExtremeOpenUtc && candle.CloseTimeUtc == pivot.ExtremeCloseUtc &&
            (pivot.Kind == M5StructuralPivotKind.Low ? candle.Low : candle.High) == pivot.Price) ||
            !closed.Any(candle => candle.CloseTimeUtc == pivot.ConfirmedAtUtc) ||
            !NasdaqExecutableStructuralProtection.HasContinuousStopCoverage(pivot.ConfirmedAtUtc, entryAt,
                closed.Where(candle => candle.CloseTimeUtc > pivot.ConfirmedAtUtc)))
            return "ProtectiveStopCoverageUnavailable";
        return null;
    }

    private static NasdaqReservationEvaluation Reserve(
        IEnumerable<EntryAssessment> assessments,
        NasdaqResearchSessionReservation frozen, DateTimeOffset cutoff, IReadOnlyDictionary<DateTimeOffset, Candle> closed,
        bool requireFeasibility)
    {
        var events = new List<NasdaqReservationEvent>();
        var subsequent = new List<string>();
        string[] ambiguous = [];
        NasdaqResearchSimulationOutcome? reservation = null;
        var disposition = new SessionAttempt();
        foreach (var group in assessments.GroupBy(item => item.Setup.AvailableAtUtc))
        {
            var eligible = group.Where(Eligible).ToArray();
            var previousReservation = disposition.Reserved;
            var previousAmbiguity = disposition.Ambiguous;
            switch (disposition.Consider(eligible.Length))
            {
                case "SimultaneousEligibleEntries":
                    ambiguous = eligible.Select(item => item.Setup.RealignmentId).ToArray();
                    break;
                case "Reserved":
                    reservation = eligible[0].Assessed;
                    break;
            }

            foreach (var item in group)
            {
                var isEligible = Eligible(item);
                var reason = item.Assessed.EntryUtc is null ? item.Assessed.Reason
                    : requireFeasibility ? item.Feasibility!.Reason : "ResearchEntryRequirementsMet";
                var outcome = item.Assessed;
                if (!isEligible && item.Assessed.EntryUtc is not null)
                    outcome = item.Setup with { Reason = reason };
                if (isEligible)
                {
                    if (previousReservation)
                    {
                        subsequent.Add(item.Setup.RealignmentId);
                        outcome = item.Setup with { Reason = "SessionEntryAlreadyReserved" };
                    }
                    else if (ambiguous.Length > 0)
                        outcome = item.Setup with { Status = NasdaqResearchTradeStatus.Unresolved,
                            Reason = previousAmbiguity ? "EarlierSimultaneousEligibleEntriesUnresolved" : "SimultaneousEligibleEntries" };
                    else
                        outcome = NasdaqResearchTradeSimulation.ResolveOutcome(item.Assessed, cutoff, closed);
                }
                var rejectedBefore = !previousReservation && !previousAmbiguity && !isEligible &&
                    item.Assessed.Reason != "SetupOutsideVisibleEntryWindow";
                events.Add(new(outcome, isEligible, reason, rejectedBefore, item.Feasibility));
            }
        }

        return new(events.AsReadOnly(), reservation?.RealignmentId, reservation?.EntryUtc, reservation?.EntryEvidenceCloseUtc,
            Array.AsReadOnly(ambiguous), subsequent.AsReadOnly(), reservation is not null && frozen.ReservedAtUtc < reservation.AvailableAtUtc);

        bool Eligible(EntryAssessment item) => item.IsEligible(requireFeasibility);
    }

    public sealed class SessionAttempt
    {
        public bool Reserved { get; private set; }
        public bool Ambiguous { get; private set; }

        public string Consider(int eligibleAtSameCut)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(eligibleAtSameCut);
            if (Reserved) return "SessionEntryAlreadyReserved";
            if (Ambiguous) return "EarlierSimultaneousEligibleEntriesUnresolved";
            if (eligibleAtSameCut == 0) return "NoEligibleEntry";
            if (eligibleAtSameCut > 1)
            {
                Ambiguous = true;
                return "SimultaneousEligibleEntries";
            }
            Reserved = true;
            return "Reserved";
        }
    }
}
