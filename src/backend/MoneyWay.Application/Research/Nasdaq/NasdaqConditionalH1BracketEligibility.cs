using MoneyWay.Application.Strategies.Nasdaq.Liquidity;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum NasdaqBracketTargetAgreement
{
    NotAssessed, ActiveTargetUnavailable, TakeProfitUnavailable, PriceMismatch, SourceIdentityMismatch, ExactMatch
}

public sealed record NasdaqConditionalH1BracketEvaluation(NasdaqConditionalLifecycleProjectionV2 Lifecycle,
    NasdaqStructuralProtectionAssessment? StopLoss, StructuralTargetEvaluation? TakeProfit,
    NasdaqBracketTargetAgreement TargetAgreement, IReadOnlyList<string> RejectionReasons)
{
    public string CandidateId => NasdaqConditionalH1BracketEligibility.CandidateId;
    public string Version => "1.0.0";
    public DateTimeOffset AsOfUtc => Lifecycle.AsOfUtc;
    public string TraceId => $"{CandidateId}/{Lifecycle.TraceId}";
    public bool BracketEligible => RejectionReasons.Count == 0;
    public bool AuthenticatedTemporalAvailability => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

/// <summary>Evaluates two structural levels at the exact Lifecycle V2 realignment cutoff.</summary>
public sealed class NasdaqConditionalH1BracketEligibility
{
    public const string CandidateId = "EXP-NQ-CONDITIONAL-H1-BRACKET-ELIGIBILITY-V1";
    private static readonly M5StructuralPivotProfile StopProfile = new(1, 1);

    public NasdaqConditionalH1BracketEvaluation Evaluate(NasdaqConditionalLifecycleRequest request) =>
        Evaluate(new NasdaqConditionalH1LifecycleProjectorV2().Project(request), request.H1, request.M5);

    internal static NasdaqConditionalH1BracketEvaluation Evaluate(NasdaqConditionalLifecycleProjectionV2 lifecycle,
        CandleSeries h1, CandleSeries m5, NasdaqPreparedH1Inventory? conditionalInventory = null)
    {
        if (lifecycle.State != NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation)
            return Rejected("LifecycleNotEligible");
        if (lifecycle.Realignment is not { WindowEligible: true, Realignment: { } signal } ||
            signal.CloseTimeUtc != lifecycle.AsOfUtc || lifecycle.Direction is not { } direction)
            return Rejected("ExactLifecycleRealignmentUnavailable");

        var cutoff = lifecycle.AsOfUtc;
        var stop = EvaluateStop(m5, signal, direction, lifecycle.SourceProvenance);
        conditionalInventory?.VerifyReplay(h1, lifecycle.OperatingDate, cutoff);
        var sessions = conditionalInventory?.Sessions ??
            new NasdaqSessionLiquidityCalculator().CalculateExplicitSessions(h1, lifecycle.OperatingDate, cutoff);
        var takeProfit = NasdaqStructuralTakeProfitCandidate.Sessions(new(signal), direction, m5, sessions,
            lifecycle.SourceProvenance, [], conditionalClosure: conditionalInventory is not null);
        var agreement = CompareTarget(lifecycle, h1, takeProfit);
        var rejections = new List<string>();
        if (stop.Status != NasdaqStructuralProtectionStatus.Valid)
            rejections.Add(stop.Reason);
        if (takeProfit.TargetPrice is null)
            rejections.Add("TakeProfitUnavailable");
        if (agreement is NasdaqBracketTargetAgreement.ActiveTargetUnavailable or
            NasdaqBracketTargetAgreement.PriceMismatch or NasdaqBracketTargetAgreement.SourceIdentityMismatch)
            rejections.Add(agreement.ToString());
        return new(lifecycle, stop, takeProfit, agreement, rejections.AsReadOnly());

        NasdaqConditionalH1BracketEvaluation Rejected(string reason) =>
            new(lifecycle, null, null, NasdaqBracketTargetAgreement.NotAssessed, Array.AsReadOnly(new[] { reason }));
    }

    private static NasdaqStructuralProtectionAssessment EvaluateStop(CandleSeries m5, Candle signal,
        M5FvgDirection direction, string provenance)
    {
        var observation = new EvaluateM5StructuralStopLossCandidateUseCase().Execute(m5, signal, direction, StopProfile, provenance);
        var selected = NasdaqActiveStructuralStop.Select(observation, m5);
        if (selected is not null)
            return selected.Price > 0m
                ? new(NasdaqStructuralProtectionStatus.Valid, "ActiveStructuralProtection", observation, selected)
                : new(NasdaqStructuralProtectionStatus.InvalidGeometry, "NonPositiveProtectiveStop", observation, selected);

        var invalidatingClose = observation.Selected is { } baseline
            ? NasdaqActiveStructuralStop.FirstAdverseClose(
                m5.Candles.TakeWhile(c => c.CloseTimeUtc <= signal.CloseTimeUtc), baseline.Pivot,
                direction == M5FvgDirection.Bullish)
            : null;
        if (invalidatingClose is not null)
            return new(NasdaqStructuralProtectionStatus.Invalidated, "FrozenPivotBreachedWithoutEligibleReplacement",
                observation, InvalidatingClose: invalidatingClose);
        return observation.Outcome == M5StructuralStopOutcome.ReferenceNotProtective
            ? new(NasdaqStructuralProtectionStatus.InvalidGeometry, observation.ReasonCode, observation)
            : new(NasdaqStructuralProtectionStatus.EvidenceUnavailable, "ActiveProtectiveStopUnavailable", observation);
    }

    private static NasdaqBracketTargetAgreement CompareTarget(NasdaqConditionalLifecycleProjectionV2 lifecycle,
        CandleSeries h1, StructuralTargetEvaluation takeProfit)
    {
        if (lifecycle.ActiveTarget is not { References.Count: > 0 } active)
            return NasdaqBracketTargetAgreement.ActiveTargetUnavailable;
        if (takeProfit.TargetPrice is not { } price)
            return NasdaqBracketTargetAgreement.TakeProfitUnavailable;
        if (active.Price != price)
            return NasdaqBracketTargetAgreement.PriceMismatch;

        // TP uses endpoint IDs. Reproduce the exact contextual IDs from those endpoints before comparing sets.
        var endpointIds = takeProfit.Candidates.Where(candidate => takeProfit.SelectedIds.Contains(candidate.Id))
            .Select(EndpointIdentity);
        var activeIds = active.References.Select(reference => reference.Id);
        return active.SelectedAtUtc <= lifecycle.AsOfUtc && active.References.All(reference =>
                   reference.Price == price && reference.OperatingDate == lifecycle.OperatingDate &&
                   reference.Provider == lifecycle.Provider && reference.Instrument == lifecycle.Instrument &&
                   reference.AvailableAtUtc <= lifecycle.AsOfUtc && reference.SourceCandles.Count > 0 &&
                   reference.SourceCandles.All(c => c.CloseTimeUtc <= reference.AvailableAtUtc) &&
                   reference.Id == TrackContextualLiquidityUseCase.Identity(reference.OperatingDate, reference.Category,
                       h1.ProviderId, h1.Symbol, reference.Price, reference.SourceCandles, reference.Provenance)) &&
               activeIds.Order(StringComparer.Ordinal).SequenceEqual(endpointIds.Order(StringComparer.Ordinal))
            ? NasdaqBracketTargetAgreement.ExactMatch : NasdaqBracketTargetAgreement.SourceIdentityMismatch;

        string EndpointIdentity(StructuralTargetReference endpoint)
        {
            var session = endpoint.Session!;
            var category = (session.Session == "Asia" ? "A" : "L") +
                (endpoint.Kind == M5StructuralPivotKind.High ? "H" : "L");
            var provenance = FormattableString.Invariant(
                $"{lifecycle.SourceProvenance} | {session.StrategyVersion} | {session.Session} | {session.StartUtc:O}/{session.EndUtc:O}");
            return TrackContextualLiquidityUseCase.Identity(session.OperatingDate, category, h1.ProviderId,
                h1.Symbol, price, session.ExtremeCandles, provenance);
        }
    }
}
