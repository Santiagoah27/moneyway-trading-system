using MoneyWay.Application.Research.Nasdaq;

namespace MoneyWay.Worker;

internal sealed record NasdaqProspectiveFeasibilityRequest(string Version, NasdaqProspectiveEntryCut Decision,
    DateTimeOffset DeclaredAtUtc, NasdaqEvidenceFile PolicyBasis,
    NasdaqProspectiveQuoteBinding? Quote = null, NasdaqProspectiveEntryRisk? Risk = null);

internal sealed record NasdaqProspectiveFeasibilityBasis(string Version, DateOnly DevelopmentDate,
    string LifecycleResearchVersion, DateTimeOffset DeclaredAtUtc, string RiskProfile);

internal sealed record NasdaqProspectiveFeasibilityQuote(string EvidenceSha256, string ResponseSha256, string ReviewBasisSha256,
    DateTimeOffset DiscoveryHostUtcCandidate, DateTimeOffset EarliestQuoteUtc, DateTimeOffset ObservationUpperUtc,
    DateTimeOffset CaptureAvailableByUtc, DateTimeOffset QualificationAvailableByUtc);

internal sealed record NasdaqProspectiveFeasibilityLane(string CandidateId, string Version, string Status, string? Reason = null)
{
    public bool StructurallyEligibleAtDecision { get; init; }
    public bool StructurallyEligibleAtCut { get; init; }
    public string? SequenceId { get; init; }
    public string? RealignmentId { get; init; }
    public NasdaqProspectiveLifecycleStep? Signal { get; init; }
    public string? StopPivotId { get; init; }
    public decimal? TargetPrice { get; init; }
    public IReadOnlyList<string>? TargetReferenceIds { get; init; }
    public NasdaqProtectionFeasibilityAssessment? Protection { get; init; }
    public NasdaqDemoRiskSizingResult? Risk { get; init; }
}

internal sealed record NasdaqProspectiveFeasibilityResult(NasdaqProspectiveEntryCut Decision, NasdaqProspectiveEntryCut Cut,
    string PolicyBasisSha256, string Status, string? Reason, NasdaqProspectiveFeasibilityQuote? Quote,
    IReadOnlyList<NasdaqProspectiveFeasibilityLane> Lanes)
{
    public string CandidateId => NasdaqProspectiveEntryFeasibility.Version;
    public DateTimeOffset AsOfUtc => Cut.AsOfUtc;
    public bool QualifiedEntryEligible => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

internal static class NasdaqProspectiveEntryFeasibility
{
    internal const string Version = "EXP-NQ-PROSPECTIVE-ENTRY-FEASIBILITY-V1";

    internal static NasdaqProspectiveFeasibilityResult Evaluate(NasdaqProspectiveFeasibilityRequest request,
        NasdaqProspectiveEntryCut cut, int hostBudget, NasdaqCausalPreparationResult? original, NasdaqCausalPreparationResult current,
        Func<NasdaqProspectiveQuoteBinding, DateTimeOffset, (Mt5CorrelatedExecutionInput? Input, string Status)> readQuote)
    {
        NasdaqProspectiveFeasibilityQuote? quoteTrace = null;
        NasdaqProspectiveFeasibilityResult Result(string status, string? reason, NasdaqProspectiveFeasibilityLane[]? lanes = null) =>
            new(request.Decision, cut, request.PolicyBasis.Sha256, status, reason, quoteTrace, lanes ?? []);

        var decision = request.Decision.AsOfUtc;
        var at = cut.AsOfUtc;
        if (request.Version != Version || request.DeclaredAtUtc.Offset != TimeSpan.Zero || request.DeclaredAtUtc == default ||
            decision.Offset != TimeSpan.Zero || at.Offset != TimeSpan.Zero || request.DeclaredAtUtc >= decision || decision >= at ||
            request.Decision.Boundary.Sequence > cut.Boundary.Sequence)
            return Result("Abstained", "FeasibilityDecisionCutOrderInvalid");
        if (original?.DecisionConsumer?.LifecycleResearch is not { } first || first.AsOfUtc != decision ||
            original.DecisionConsumer.Boundary != request.Decision.Boundary)
            return Result("Abstained", original?.Reason ?? "DecisionLifecyclePrefixUnavailable");
        if (current.DecisionConsumer?.LifecycleResearch is not { } latest || latest.AsOfUtc != at ||
            current.DecisionConsumer.Boundary != cut.Boundary)
            return Result("Abstained", current.Reason ?? "FeasibilityLifecyclePrefixUnavailable");
        if (first.NativeMinusUtcSeconds != latest.NativeMinusUtcSeconds || first.ClockBasisSha256 != latest.ClockBasisSha256 ||
            original.EstimatedOffsetSeconds != first.NativeMinusUtcSeconds || current.EstimatedOffsetSeconds != latest.NativeMinusUtcSeconds ||
            original.EstimatedUncertaintyMs is null || current.EstimatedUncertaintyMs is null)
            return Result("Abstained", "FeasibilityClockMappingUnavailableOrChanged");
        if (first.Lanes.Count == 0 || latest.Lanes.Count == 0)
            return Result("Abstained", first.Reason ?? latest.Reason ?? "LifecycleCandidateEvidenceUnavailable");

        Mt5CorrelatedExecutionInput? input = null;
        string quoteReadStatus = "DecisionQuoteUnavailable";
        if (request.Quote is { } binding && first.Lanes.Any(lane =>
            lane.Bracket?.StructurallyEligible == true && lane.NominalProjection?.Realignment?.Id == binding.RealignmentId))
            (input, quoteReadStatus) = readQuote(binding, at);
        var lanes = first.Lanes.Select(lane => Review(lane, latest.Lanes.Single(row => row.CandidateId == lane.CandidateId))).ToArray();
        return lanes.Any(lane => lane.Status == "ConditionallyFeasible")
            ? Result("ConditionallyFeasible", null, lanes)
            : Result("Abstained", string.Join(" | ", lanes.Select(lane => lane.Reason).Distinct(StringComparer.Ordinal)), lanes);

        NasdaqProspectiveFeasibilityLane Review(NasdaqProspectiveLifecycleLane before, NasdaqProspectiveLifecycleLane after)
        {
            var signal = before.Steps.SingleOrDefault(step => step.NominalTransition.Reason == "FirstEligibleRealignmentObserved");
            var old = before.NominalProjection;
            var now = after.NominalProjection;
            var geometry = before.Bracket?.NominalGeometry;
            var pivot = geometry?.StopLoss?.Selected;
            var target = geometry?.TakeProfit;
            var trace = new NasdaqProspectiveFeasibilityLane(before.CandidateId, before.Version, "Abstained")
            {
                StructurallyEligibleAtDecision = before.Bracket?.StructurallyEligible == true,
                StructurallyEligibleAtCut = after.Bracket?.StructurallyEligible == true,
                SequenceId = old?.SequenceId, RealignmentId = old?.Realignment?.Id, Signal = signal,
                StopPivotId = pivot?.Id, TargetPrice = target?.TargetPrice, TargetReferenceIds = target?.SelectedIds
            };
            if (!trace.StructurallyEligibleAtDecision || pivot is null || target?.TargetPrice is not { } targetPrice ||
                target.SelectedIds.Count == 0 || signal is null || signal.PrefixAvailableByUtc > decision ||
                old?.Realignment?.Id is not { } eventId || old.Direction is not { } direction)
                return trace with { Reason = before.Blocker ?? before.Bracket?.Blocker ?? "DecisionBracketOrSignalReceiptUnavailable" };
            if (!trace.StructurallyEligibleAtCut)
                return trace with { Reason = after.Blocker ?? after.Bracket?.Blocker ?? "CurrentStructuralBracketUnavailable" };
            if (now?.Realignment?.Id != eventId || now.SequenceId != old.SequenceId ||
                now.Trigger?.MarketEventId != old.Trigger?.MarketEventId || now.Direction != direction ||
                after.Bracket?.NominalGeometry is not { StopLoss.Selected: { } currentStop, TakeProfit: { } currentTarget } ||
                currentStop != pivot || currentTarget.TargetPrice != targetPrice ||
                !currentTarget.SelectedIds.SequenceEqual(target.SelectedIds) ||
                after.Steps.SingleOrDefault(step => step.NominalTransition.Reason == "FirstEligibleRealignmentObserved")?.Evidence != signal.Evidence)
                return trace with { Reason = "SignalOrStructuralBracketIdentityChanged" };
            if (input is null || request.Quote is not { } quote || quote.RealignmentId != eventId)
                return trace with { Reason = request.Quote?.RealignmentId == eventId ? quoteReadStatus : "DecisionQuoteUnavailable" };

            var candle = old.Realignment.Realignment!;
            var observation = input.Evidence.At(at, candle.ProviderId, candle.Symbol, input.Qualification);
            if (observation is not { Input: { } executable, Capture: { } capture } || input.Qualification is not { } qualification)
                return trace with { Reason = observation.Reason };
            if (qualification.QualificationAvailableByUtc > at.AddMilliseconds(-hostBudget))
                return trace with { Reason = "ExecutionQualificationNotYetObservable" };
            var nominalQuote = DateTimeOffset.FromUnixTimeMilliseconds(capture.NativeQuoteTimeMs).AddSeconds(-latest.NativeMinusUtcSeconds);
            if (NasdaqProspectiveEntry.QuoteClockBlock(decision, hostBudget, latest.ClockRadiusMs, capture, qualification, nominalQuote) is { } clockBlock)
                return trace with { Reason = clockBlock };
            quoteTrace = new(qualification.EvidenceSha256, qualification.ResponseSha256, qualification.BasisSha256,
                capture.ReceiptHostUtcCandidate, nominalQuote.AddMilliseconds(-latest.ClockRadiusMs), qualification.ObservationUpperUtc,
                qualification.CaptureAvailableByUtc, qualification.QualificationAvailableByUtc);

            var buy = direction == M5FvgDirection.Bullish;
            var price = buy ? executable.Quote.Ask : executable.Quote.Bid;
            var execution = input.Assess(at, candle.ProviderId, candle.Symbol, buy, pivot.Price, price);
            trace = trace with { Protection = execution };
            if (execution.Status != NasdaqProtectionFeasibilityStatus.FeasibleUnderObservedConstraints)
                return trace with { Reason = execution.Reason };
            if (targetPrice % executable.Specification.TickSize != 0m || (buy ? targetPrice <= price : targetPrice >= price))
                return trace with { Reason = "TargetNotFeasibleAtExecutableQuote" };
            if (request.Risk?.Allowance is not
                { Currency: "USD", Budget: NasdaqProspectiveEntry.ResearchRiskBudgetUsd,
                    MaximumExposureLots: > 0 and <= NasdaqProspectiveEntry.ResearchExposureCapLots } limits ||
                limits.Direction != direction || limits.Source != capture.Source || limits.Window?.IsUsableAt(at) != true)
                return trace with { Reason = "ApplicableResearchRiskProfileUnavailable" };
            var risk = request.Risk;
            if (risk.Capacity?.IsUsableAt(at) != true || risk.RemainingDirectionalLots < 0)
                return trace with { Reason = "DirectionalCapacityEvidenceUnavailable" };
            if (limits.MaximumMarginLots is null or < 0)
                return trace with { Reason = "MarginCapacityEvidenceUnavailable" };
            if (qualification.MonetarySpecificationBasisSha256 != quote.ReviewBasis.Sha256)
                return trace with { Reason = "QualifiedMonetarySpecificationUnavailable" };

            var sizing = NasdaqDemoRiskSizing.EvaluateQuoteFeasibility(new(at, NasdaqDemoSizingBasis.QualifiedQuote,
                new(at, geometry!.StopLoss!, execution), limits, risk.RemainingDirectionalLots, risk.Capacity,
                Correlated: input, Conversion: risk.Conversion, Costs: risk.Costs),
                new(eventId, direction, candle.CloseTimeUtc, price, pivot.Price, pivot.Id, targetPrice));
            return sizing.AdmissibleLots is > 0 && sizing.MarginCapApplied
                ? trace with { Status = "ConditionallyFeasible", Risk = sizing }
                : trace with { Reason = sizing.Status, Risk = sizing };
        }
    }
}
