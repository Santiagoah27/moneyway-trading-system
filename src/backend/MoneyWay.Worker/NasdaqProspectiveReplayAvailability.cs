using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Strategies.Nasdaq.Liquidity;
using MoneyWay.Domain.MarketData;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqProspectiveReplayArmAvailability(string Arm, string Decision,
    IReadOnlyList<string> Blockers);
internal sealed record NasdaqProspectiveReplayDecision(DateTimeOffset DecisionUtc, Mt5ReceiptPrefixBoundary? Anchor,
    Mt5ReceiptPrefixBoundary Cut, string Status, DateTimeOffset? MappingAvailableFromHostUtcCandidate,
    IReadOnlyList<Mt5LocalReceiptLabel> ClockBindingReceipts, IReadOnlyDictionary<string, int> KnownHistoricalSamples,
    IReadOnlyList<NasdaqProspectiveReplayArmAvailability> Arms)
{
    public string Schema => "moneyway.nasdaq-prospective-replay-decision.v1";
    public string SimulatedOutcomes => "NotEvaluated";
    public string StandardEvaluation => "NotEvaluated";
    public bool CanonicalReady => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

internal static class NasdaqProspectiveReplayAvailability
{
    private static readonly Timeframe H1 = NasdaqEvidenceCoverage.Timeframes["H1"];
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");

    internal static NasdaqProspectiveReplayDecision Assess(DateTimeOffset decisionUtc, NasdaqResearchClockRequest request,
        NasdaqProspectiveShadowReport shadow, NasdaqResearchClockAssessment clock)
    {
        if (FrontierBlock(decisionUtc, request, shadow) is { } frontier)
            return Result([frontier], [], null, []);
        var preparation = NasdaqTradingWindowAlignment.Evaluate(decisionUtc, decisionUtc).PreparationUtc!.Value;

        var observed = shadow.DiscoveryPrefix.ToDictionary(row => row.Sequence);
        var known = shadow.Evidence!.Samples
            .Where(sample => observed.TryGetValue(sample.FirstUsableHistorical.Receipt.Sequence, out var discovery) &&
                discovery.Sha256 == sample.FirstUsableHistorical.Receipt.RecordSha256 &&
                sample.LocalReceiptClockLabel == discovery.ObservedAtHostUtcCandidate &&
                discovery.ObservedAtHostUtcCandidate.AddMilliseconds(request.HostDeviationBudgetMs) <= decisionUtc)
            .DistinctBy(sample => (sample.Timeframe, sample.OpenTimeNative.Raw)).ToArray();
        var reasons = new List<string>();
        if (decisionUtc < request.From || decisionUtc > request.Through)
            reasons.Add("DecisionOutsideSupportedClockInterval");
        var bindings = clock.Points.Select(point => point.BindingReceipt).OfType<Mt5LocalReceiptLabel>()
            .DistinctBy(row => row.Sequence).OrderBy(row => row.Sequence).ToArray();
        var available = bindings.Length > 0
            ? bindings.Max(row => row.ObservedAtHostUtcCandidate).AddMilliseconds(request.HostDeviationBudgetMs)
            : (DateTimeOffset?)null;
        if (clock.Points.Count < 2 || clock.Points.Any(point => point.BindingReceipt is not { } binding ||
                point.After > binding.ObservedAtHostUtcCandidate ||
                !shadow.DiscoveryPrefix.Contains(binding) ||
                binding.ObservedAtHostUtcCandidate.AddMilliseconds(request.HostDeviationBudgetMs) >= decisionUtc))
            reasons.Add("ClockMappingNotObservableBeforeDecision");
        else if (clock.Status != "ResearchOnlySnapshotAtReceiptCut")
            reasons.Add(clock.Reason ?? "BoundedClockSnapshotUnavailable");

        var asia = new NasdaqSessionLiquidityCalculator().CalculateExplicitSessions(
            new CandleSeries(Provider, Symbol, H1, []), shadow.DeclaredDevelopmentDate, decisionUtc).Min(session => session.StartUtc);
        if (request.From > asia)
            reasons.Add("AsiaLondonWarmupOutsideClockCoverage");
        if ((request.Boundaries.Contains(decisionUtc) && clock.Reason == "NoBoundarySafeObservedSamples") ||
            (clock.ModeledUncertaintyMs is { } error && clock.SynchronizedSnapshot.Any(bar =>
                (bar.EarliestOpen <= decisionUtc && decisionUtc <= bar.ModeledOpen.AddMilliseconds(error)) ||
                (bar.ModeledClose.AddMilliseconds(-error) <= decisionUtc && decisionUtc <= bar.LatestClose))))
            reasons.Add("BoundaryUncertaintyAtDecision");

        // ADR 0031 requires a right-hand observation at or after Through and binds it to
        // a subsequent receipt. Its snapshot cannot satisfy both decision-time checks.
        // Keep an explicit abstention even if an in-memory caller constructs inconsistent data.
        if (reasons.Count == 0)
            reasons.Add("Adr0031RequiresRightPointAtOrAfterDecisionInterval");
        var h4Only = request.From > preparation.AddHours(-40) ? new[] { "H4WarmupOutsideClockCoverage" } : [];
        return Result(reasons.ToArray(), h4Only, available, bindings, known);

        NasdaqProspectiveReplayDecision Result(string[] common, string[] h4Only, DateTimeOffset? availableAt,
            Mt5LocalReceiptLabel[] clockReceipts, Mt5ReceiptCutSample[]? samples = null)
        {
            var arms = new[] { new NasdaqProspectiveReplayArmAvailability("CompleteH1Inventory", "Abstained", common) }
                .Concat(H4PivotProfile.InitialResearchProfiles.Select(profile => new NasdaqProspectiveReplayArmAvailability(
                    profile.Id, "Abstained", [.. common, .. h4Only]))).ToArray();
            var counts = NasdaqEvidenceCoverage.Timeframes.Keys.ToDictionary(frame => frame,
                frame => (samples ?? []).Count(sample => sample.Timeframe == frame), StringComparer.Ordinal);
            return new(decisionUtc, shadow.Anchor, shadow.Boundary, "Abstained", availableAt, clockReceipts, counts, arms);
        }
    }

    internal static string? FrontierBlock(DateTimeOffset decisionUtc, NasdaqResearchClockRequest request,
        NasdaqProspectiveShadowReport shadow)
    {
        var window = NasdaqTradingWindowAlignment.Evaluate(decisionUtc, decisionUtc);
        if (window.EventBogota is not { } local || DateOnly.FromDateTime(local.DateTime) != shadow.DeclaredDevelopmentDate)
            return "InvalidDecisionDateOrClock";
        if (shadow.Evidence is not { Integrity: Mt5ReceiptStatus.Validated, CutLocalReceiptClockLabel: { } cutLabel } ||
            request.HostDeviationBudgetMs is < 1 or > 60_000)
            return "VerifiedReceiptScopeAndClockBudgetRequired";
        // A later verified cut is a different input, even when its first usable candles are older.
        return cutLabel.AddMilliseconds(request.HostDeviationBudgetMs) > decisionUtc ? "ReceiptCutNotObservableAtDecision" : null;
    }
}
