using System.Security.Cryptography;
using System.Text;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;

namespace MoneyWay.Worker;

internal sealed record NasdaqProspectiveEntryCut(DateTimeOffset AsOfUtc, Mt5ReceiptPrefixBoundary Boundary);

internal sealed record NasdaqProspectiveEntryRisk(NasdaqDemoRiskAllowance Allowance, decimal RemainingDirectionalLots,
    NasdaqProtectionEvidenceWindow Capacity, NasdaqDemoConversion? Conversion = null, NasdaqDemoRiskCostAllowance? Costs = null);

internal sealed record NasdaqProspectiveEntryAttempt(NasdaqProspectiveEntryCut Decision, NasdaqProspectiveEntryCut Entry,
    NasdaqProspectiveQuoteBinding Quote, NasdaqProspectiveEntryRisk? Risk = null);

internal sealed record NasdaqProspectiveEntryRequest(string Version, string Arm, string StopProfile, string TargetProfile,
    DateTimeOffset DeclaredAtUtc, NasdaqEvidenceFile PolicyBasis, NasdaqProspectiveEntryAttempt[] Attempts,
    NasdaqProspectiveExitRequest? Exit = null);

internal sealed record NasdaqProspectiveEntryBasis(string Version, string Arm, string StopProfile, string TargetProfile,
    DateTimeOffset DeclaredAtUtc, DateOnly DevelopmentDate, bool RequireContinuationFvg, string? ExitVersion = null,
    string? PreparationVersion = null, string? QualifiedWarmupVersion = null, string? LowerTimeframeBoundaryVersion = null,
    string? LowerTimeframeWarmupManifestSha256 = null, string? ClosureAwareManifestSha256 = null);

internal sealed record NasdaqProspectiveEntryTrace(string EventId, NasdaqProspectiveEntryCut Decision,
    NasdaqProspectiveEntryCut Entry, string Status)
{
    public string? DecisionId { get; init; }
    public string? EntryId { get; init; }
    public DateTimeOffset? SignalUtc { get; init; }
    public DateTimeOffset? SignalAvailableByUtc { get; init; }
    public DateTimeOffset? QuoteEarliestUtc { get; init; }
    public DateTimeOffset? ObservationUpperUtc { get; init; }
    public DateTimeOffset? CaptureAvailableByUtc { get; init; }
    public DateTimeOffset? QualificationAvailableByUtc { get; init; }
    public string? EvidenceSha256 { get; init; }
    public string? ResponseSha256 { get; init; }
    public string? ReviewBasisSha256 { get; init; }
    public NasdaqProspectiveProtectionReview? Protection { get; init; }
    public NasdaqResearchSimulationOutcome? ModeledPosition { get; init; }
    public NasdaqDemoRiskSizingResult? Risk { get; init; }
    public NasdaqDemoCostResult? Cost { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public NasdaqDemoCostEvidence? Accounting { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public int? ClockOffsetSeconds { get; init; }
}

internal sealed record NasdaqProspectiveEntryResult(string Version, string Arm, string StopProfile, string TargetProfile,
    string PolicyBasisSha256, string Status, DateTimeOffset? ReservedAtUtc, IReadOnlyList<NasdaqProspectiveEntryTrace> Attempts)
{
    public string StandardEvaluation => "NotEvaluated";
    public bool CanonicalReady => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public bool ExecutionReady => false;
    public bool IndependentDatasetQualified => false;
    public decimal? NetR => null;
}

internal static class NasdaqProspectiveEntry
{
    internal const string Version = "EXP-NQ-CAUSAL-PROSPECTIVE-ENTRY-V1";
    internal const decimal ResearchRiskBudgetUsd = 1m;
    internal const decimal ResearchExposureCapLots = 0.01m;

    internal static bool AuthorizesProfile(NasdaqProspectiveEntryRequest entry, NasdaqEffectivePreparationPolicy? effective,
        NasdaqProspectiveDecisionPolicy decision) => effective?.ClosureAwareCoverage is not null
        ? entry.Arm == NasdaqClosureAwareInventory.ProfileId && !decision.RequireContinuationFvg &&
            entry.StopProfile == new M5StructuralPivotProfile(1, 1).Id &&
            entry.TargetProfile == StructuralTargetPolicy.NearestAuditedSessionExtreme.ToString()
        : entry.Arm != NasdaqClosureAwareInventory.ProfileId;

    internal static NasdaqProspectiveEntryResult Evaluate(NasdaqProspectiveEntryRequest request,
        NasdaqProspectiveEntryCut frontier, int hostBudgetMs,
        Func<NasdaqProspectiveEntryCut, NasdaqProspectiveQuoteBinding?, NasdaqCausalPreparationResult?> replay,
        Func<NasdaqProspectiveQuoteBinding, DateTimeOffset, (Mt5CorrelatedExecutionInput? Input, string Status)> readQuote)
    {
        var traces = new List<NasdaqProspectiveEntryTrace>();
        DateTimeOffset? reservedAt = null;
        NasdaqProspectiveEntryResult Result(string status) => new(Version, request.Arm, request.StopProfile, request.TargetProfile,
            request.PolicyBasis.Sha256, status, reservedAt, traces.ToArray());
        if (request.Version != Version || request.DeclaredAtUtc.Offset != TimeSpan.Zero ||
            request.DeclaredAtUtc == default || request.DeclaredAtUtc >= frontier.AsOfUtc)
            return Result("ExplicitProspectiveEntryPolicyRequired");

        var session = new NasdaqSessionAttemptReservationV2.SessionAttempt();
        var visible = request.Attempts.Where(item => item.Entry.AsOfUtc <= frontier.AsOfUtc).Distinct()
            .OrderBy(item => item.Entry.AsOfUtc).ThenBy(item => item.Quote.RealignmentId, StringComparer.Ordinal)
            .ThenBy(item => item.Decision.AsOfUtc).ThenBy(item => item.Quote.Evidence.Sha256, StringComparer.Ordinal).ToArray();
        foreach (var cut in visible.GroupBy(item => item.Entry.AsOfUtc))
        {
            var assessed = cut.Select(attempt => (Attempt: attempt, Assessment: Observe(request, attempt, frontier, hostBudgetMs, replay, readQuote))).ToArray();
            if (request.Arm == NasdaqClosureAwareInventory.ProfileId)
                for (var index = 0; index < assessed.Length; index++)
                {
                    var (attempt, (trace, quote)) = assessed[index];
                    if (trace.ModeledPosition is not { } position) continue;
                    var risk = AssessRisk(attempt, trace, quote, position, cut.Key);
                    var approved = attempt.Risk?.Allowance is
                        { Currency: "USD", Budget: ResearchRiskBudgetUsd, MaximumExposureLots: > 0 and <= ResearchExposureCapLots } &&
                        risk.AdmissibleLots is > 0 and <= ResearchExposureCapLots &&
                        risk.ModeledRisk is > 0 and <= ResearchRiskBudgetUsd && risk.MarginCapApplied;
                    assessed[index] = (attempt, (approved ? trace with { Risk = risk } : trace with
                    {
                        Status = "ClosureAwareResearchRiskUnavailable", Risk = risk, ModeledPosition = null, EntryId = null
                    }, quote));
                }
            var status = session.Consider(assessed.Count(item => item.Assessment.Trace.ModeledPosition is not null));
            foreach (var (attempt, assessment) in assessed)
            {
                var (trace, quote) = assessment;
                if (trace.ModeledPosition is not { } position)
                {
                    traces.Add(trace);
                    continue;
                }
                if (status != "Reserved")
                {
                    traces.Add(trace with { Status = status, ModeledPosition = null, EntryId = null });
                    continue;
                }
                reservedAt = cut.Key;
                var risk = trace.Risk ?? AssessRisk(attempt, trace, quote, position, cut.Key);
                traces.Add(trace with
                {
                    Status = "QuoteBasedModeledEntry", Risk = risk,
                    Cost = NasdaqDemoExecutionCosts.Evaluate(position, cut.Key, evidence: null),
                    Accounting = risk.AdmissibleLots is { } lots && attempt.Risk is { } limits &&
                        NasdaqDemoContract.FromCorrelated(quote!, cut.Key, limits.Allowance.Source, limits.Allowance.AccountScope,
                            limits.RemainingDirectionalLots, limits.Capacity) is { } contract
                        ? new(contract, lots, EntryQuote: quote, EntryConversion: limits.Conversion) : null
                });
            }
        }
        return Result(reservedAt.HasValue ? "QuoteBasedModeledEntry" : "Abstained");
    }

    internal static (NasdaqProspectiveEntryTrace Trace, Mt5CorrelatedExecutionInput? Quote) Observe(
        NasdaqProspectiveEntryRequest request, NasdaqProspectiveEntryAttempt attempt, NasdaqProspectiveEntryCut frontier,
        int hostBudgetMs, Func<NasdaqProspectiveEntryCut, NasdaqProspectiveQuoteBinding?, NasdaqCausalPreparationResult?> replay,
        Func<NasdaqProspectiveQuoteBinding, DateTimeOffset, (Mt5CorrelatedExecutionInput? Input, string Status)> readQuote)
    {
        var eventId = attempt.Quote.RealignmentId;
        var trace = new NasdaqProspectiveEntryTrace(eventId, attempt.Decision, attempt.Entry, "EntryDecisionOrderInvalid");
        if (attempt.Decision.AsOfUtc.Offset != TimeSpan.Zero || attempt.Entry.AsOfUtc.Offset != TimeSpan.Zero ||
            request.DeclaredAtUtc >= attempt.Decision.AsOfUtc || attempt.Decision.AsOfUtc >= attempt.Entry.AsOfUtc ||
            attempt.Decision.Boundary.Sequence > attempt.Entry.Boundary.Sequence ||
            attempt.Entry.Boundary.Sequence > frontier.Boundary.Sequence)
            return (trace, null);
        var decision = replay(attempt.Decision, null);
        var original = Event(decision, eventId);
        var signal = decision?.DecisionConsumer?.Prefix.SingleOrDefault(bar => bar.Timeframe == "M1" &&
            bar.NominalClose == original?.SignalUtc);
        if (original is null || signal is null || signal.HistoricalWarmup || signal.AvailableBy > attempt.Decision.AsOfUtc)
            return (trace with { Status = "StrategyDecisionOrSignalReceiptUnavailable" }, null);
        var decisionId = Hash(FormattableString.Invariant(
            $"{request.Arm}|{request.StopProfile}|{request.TargetProfile}|{eventId}|{attempt.Decision.AsOfUtc:O}|{attempt.Decision.Boundary.RecordSha256}"));
        trace = trace with { DecisionId = decisionId, SignalUtc = original.SignalUtc, SignalAvailableByUtc = signal.AvailableBy };
        var originalStop = Stop(original);
        var target = Target(original);
        if (originalStop is not { Status: "ActiveProtectionObserved", Pivot: not null } ||
            target is not { TargetPrice: > 0, SelectedIds.Count: 1 })
            return (trace with { Status = "SelectedStrategyBracketUnavailable", Protection = originalStop }, null);

        var (quote, quoteStatus) = readQuote(attempt.Quote, attempt.Entry.AsOfUtc);
        if (quote is null) return (trace with { Status = quoteStatus }, null);
        var entry = replay(attempt.Entry, attempt.Quote);
        var current = Event(entry, eventId);
        var protection = Stop(current);
        if (current is null || entry is not { EstimatedOffsetSeconds: { } offset, EstimatedUncertaintyMs: { } uncertainty })
            return (trace with { Status = entry?.Reason ?? "EntryCutUnavailable" }, null);
        if (decision!.EstimatedOffsetSeconds != offset || current.SignalUtc != original.SignalUtc)
            return (trace with { Status = "EntryClockOrSignalChanged" }, null);
        if (protection is not { Status: "ActiveProtectionObserved", Pivot: { } pivot } || pivot != originalStop.Pivot)
            return (trace with { Status = protection?.Status ?? "SelectedProtectionNoLongerEligible", Protection = protection }, null);
        trace = trace with { Protection = protection };
        if (protection.Execution is not { Status: NasdaqProtectionFeasibilityStatus.FeasibleUnderObservedConstraints,
            QuotedEntry: { } price, Quote: { } prices, Specification: { } spec })
            return (trace with { Status = protection.Execution?.Reason ?? "QualifiedEntryQuoteUnavailable" }, null);
        var quoteAtCut = quote.Evidence.At(attempt.Entry.AsOfUtc, prices.Source.Provider, prices.Source.Symbol, quote.Qualification);
        if (quoteAtCut.Capture is not { } capture || quote.Qualification is not { } qualified ||
            quoteAtCut.Input is not { } evidence || evidence.Quote != prices || evidence.Specification != spec)
            return (trace with { Status = "QualifiedQuoteDoesNotMatchProtectionReview" }, null);
        var nominalQuote = DateTimeOffset.FromUnixTimeMilliseconds(capture.NativeQuoteTimeMs).AddSeconds(-offset);
        var earliestQuote = nominalQuote.AddMilliseconds(-(double)uncertainty);
        trace = trace with
        {
            QuoteEarliestUtc = earliestQuote, ObservationUpperUtc = qualified.ObservationUpperUtc,
            CaptureAvailableByUtc = qualified.CaptureAvailableByUtc, QualificationAvailableByUtc = qualified.QualificationAvailableByUtc,
            EvidenceSha256 = qualified.EvidenceSha256, ResponseSha256 = qualified.ResponseSha256, ReviewBasisSha256 = qualified.BasisSha256
        };
        if (QuoteClockBlock(attempt.Decision.AsOfUtc, hostBudgetMs, (double)uncertainty, capture, qualified, nominalQuote) is { } clockBlock)
            return (trace with { Status = clockBlock }, null);
        var buy = target.Direction == M5FvgDirection.Bullish;
        var currentTarget = Target(current);
        if (currentTarget is null || currentTarget.TargetPrice != target.TargetPrice || currentTarget.Direction != target.Direction ||
            !currentTarget.SelectedIds.SequenceEqual(target.SelectedIds) || target.TargetPrice % spec.TickSize != 0m ||
            (buy ? target.TargetPrice <= prices.Ask : target.TargetPrice >= prices.Bid))
            return (trace with { Status = "SelectedTargetNoLongerEligible" }, null);
        var position = new NasdaqResearchSimulationOutcome(eventId, original.SignalUtc, target.Direction, 1,
            pivot.Price, target.TargetPrice, NasdaqResearchTradeStatus.Incomplete, "QuoteBasedEntryExitEvidencePending",
            attempt.Entry.AsOfUtc, price)
        {
            StopPivotId = pivot.Id, TargetReferenceIds = target.SelectedIds
        };
        return (trace with
        {
            EntryId = Hash(FormattableString.Invariant($"{decisionId}|{attempt.Entry.AsOfUtc:O}|{qualified.EvidenceSha256}|{qualified.BasisSha256}")),
            ModeledPosition = position, ClockOffsetSeconds = offset
        }, quote);

        NasdaqProspectiveDecisionEvent? Event(NasdaqCausalPreparationResult? cut, string id) =>
            cut?.DecisionConsumer?.Arms.SingleOrDefault(arm => arm.Arm == request.Arm)?.Events.SingleOrDefault(item => item.RealignmentId == id);
        NasdaqProspectiveProtectionReview? Stop(NasdaqProspectiveDecisionEvent? item) =>
            item?.Protection.SingleOrDefault(row => row.Profile == request.StopProfile);
        StructuralTargetEvaluation? Target(NasdaqProspectiveDecisionEvent item) =>
            item.Targets.SingleOrDefault(row => row.Profile.Id == request.TargetProfile);
    }

    internal static string? QuoteClockBlock(DateTimeOffset decision, int hostBudgetMs, double uncertainty,
        Mt5ExecutionCapture capture, Mt5ExecutionReplayQualification qualification, DateTimeOffset nominalQuote)
    {
        if (nominalQuote.AddMilliseconds(-uncertainty) <= decision ||
            capture.RequestHostUtcCandidate.AddMilliseconds(-hostBudgetMs) <= decision)
            return "PostDecisionQuoteObservationUnproven";
        if (nominalQuote.AddMilliseconds(uncertainty) > qualification.ObservationUpperUtc ||
            capture.ReceiptHostUtcCandidate.AddMilliseconds(hostBudgetMs) > qualification.CaptureAvailableByUtc)
            return "QuoteQualificationBoundsInconsistent";
        return null;
    }

    private static NasdaqDemoRiskSizingResult AssessRisk(NasdaqProspectiveEntryAttempt attempt, NasdaqProspectiveEntryTrace trace,
        Mt5CorrelatedExecutionInput? quote, NasdaqResearchSimulationOutcome position, DateTimeOffset at)
    {
        if (attempt.Risk is not { } sizing || quote?.Qualification is not { } qualification ||
            qualification.MonetarySpecificationBasisSha256 != attempt.Quote.ReviewBasis.Sha256)
            return new(attempt.Risk is null ? "RiskPolicyUnavailable" : "QualifiedMonetarySpecificationUnavailable",
                NasdaqDemoSizingBasis.QualifiedQuote, position.RealignmentId);
        var protection = trace.Protection!;
        var candidate = new NasdaqReservationEvaluation(
            [new(position, true, "QualifiedQuoteBasedModeledEntry", false, protection.Execution)],
            position.RealignmentId, at, null, [], [], false);
        return NasdaqDemoRiskSizing.EvaluateProspectiveQuoteEntry(new(at, NasdaqDemoSizingBasis.QualifiedQuote, candidate,
            new(at, new(NasdaqStructuralProtectionStatus.Valid, protection.Status, protection.Reference, protection.Pivot),
                protection.Execution!), sizing.Allowance, sizing.RemainingDirectionalLots, sizing.Capacity,
            Correlated: quote, Conversion: sizing.Conversion, Costs: sizing.Costs));
    }

    private static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
