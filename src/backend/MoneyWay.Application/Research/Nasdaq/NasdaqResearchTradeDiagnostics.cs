using MoneyWay.Domain.MarketData;
using MoneyWay.Domain.TradeEvaluation;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqResearchBracket(decimal EntryReference, decimal? StopDistancePoints, decimal? TargetDistancePoints,
    decimal? RewardToRisk);

public sealed record NasdaqResearchPriceExcursion(decimal MfeLowerPoints, decimal MfeUpperPoints, decimal MaeLowerPoints,
    decimal MaeUpperPoints, DateTimeOffset CoveredThroughUtc, string EvidenceScope);

public sealed record NasdaqResearchTradeDiagnostic(DateOnly OperatingDate, NasdaqResearchSimulationOutcome Simulation,
    NasdaqResearchBracket PlannedBracket, NasdaqResearchBracket? ModeledBracket, NasdaqResearchPriceExcursion? Excursion,
    TimeSpan? EarliestTimeToResolution, TimeSpan? LatestTimeToResolution, bool OpenAtObservationCutoff,
    IReadOnlyList<M5ConfirmationKind> TriggerKinds, IReadOnlyList<string> LiquiditySources,
    IReadOnlyList<string> FvgEvidenceStatuses, string FvgConfirmation, string PublishedEntryWindowStatus,
    FailureClassification? FailureClassification, string Attribution);

public sealed record NasdaqResearchDiagnosticLane(string StopProfile, StructuralTargetPolicy TargetPolicy,
    IReadOnlyList<NasdaqResearchTradeDiagnostic> Outcomes);

public sealed record NasdaqResearchDiagnosticArm(string Arm, IReadOnlyList<NasdaqResearchDiagnosticLane> Lanes);

/// <summary>Explains immutable simulation outcomes using only their existing research lineage and closed M1 ranges.</summary>
public static class NasdaqResearchTradeDiagnostics
{
    public const string CandidateId = "EXP-NQ-TRADE-DIAGNOSTICS-V1";
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

    public static IReadOnlyList<NasdaqResearchDiagnosticArm> Execute(NasdaqH4ScenarioComparison comparison, CandleSeries m1,
        IReadOnlyList<NasdaqResearchSimulationArm> simulations)
    {
        var baseline = comparison.Baseline;
        if (m1.Timeframe != NasdaqEvidenceCoverage.Timeframes["M1"] || m1.ProviderId.Value != baseline.Provider
            || m1.Symbol.Value != baseline.Instrument)
            throw new ArgumentException("Diagnostics require the original M1 research series.", nameof(m1));
        var cutoff = baseline.ReplayCutoff.RequestedUtc;
        var closed = NasdaqResearchTradeSimulation.ReadClosedMinutes(m1, cutoff);
        var arms = baseline.Arms.Select(arm => (arm.Id, Arm: arm)).Concat(comparison.ScenarioArms
            .Select(arm => (Id: "ScenarioContext/" + arm.Progression.Id, Arm: arm.Progression)))
            .ToDictionary(item => item.Id, item => item.Arm, StringComparer.Ordinal);
        var documentary = baseline.DocumentaryPaths.ToLookup(path => (path.EpisodeId, path.Configuration.Id, path.Profile));
        return simulations.Select(arm =>
        {
            var input = arms[arm.Arm];
            var references = input.Inventory.ToDictionary(item => item.Reference.Id, item => item.Reference.Category, StringComparer.Ordinal);
            var supporting = input.Paths.Where(path => path.StructuralSl && path.StructuralTp)
                .ToLookup(path => path.MarketRealignmentId!, StringComparer.Ordinal);
            return new NasdaqResearchDiagnosticArm(arm.Arm, arm.Lanes.Select(lane =>
                new NasdaqResearchDiagnosticLane(lane.StopProfile, lane.TargetPolicy, lane.Outcomes.Select(outcome =>
                {
                    var paths = supporting[outcome.RealignmentId].ToArray();
                    var triggers = paths.SelectMany(path => documentary[(path.EpisodeId, path.ConfigurationId, path.M1Profile)]
                        .Where(row => row.MarketRealignmentId == outcome.RealignmentId).SelectMany(row => row.Triggers)
                        .Where(trigger => path.TriggerObservationIds.Contains(trigger.ConfirmationId)
                            && trigger.ConfirmedAtUtc <= outcome.AvailableAtUtc)).ToArray();
                    var referencePrice = baseline.GeometryByMarketRealignmentId[outcome.RealignmentId].Stops[0].CloseReference.Price;
                    var fvg = triggers.Select(trigger => trigger.OptionalFvgStatus).Distinct(StringComparer.Ordinal)
                        .Order(StringComparer.Ordinal).ToArray();
                    var fvgPresence = fvg.Length switch
                    {
                        0 => "NoBoundTriggerEvidence",
                        > 1 => "BranchEvidenceDiffers",
                        _ => fvg[0] switch
                        {
                            "ObservableBeforeRealignment" => "ObservedBeforeRealignment",
                            "NoEligibleFvgObservedByAssessmentTime" => "NoEligibleFvgObserved",
                            _ => "ConfirmationUnresolved"
                        }
                    };
                    var published = baseline.Window.PublishedRuntime!;
                    var timing = outcome.EntryUtc is not { } entry ? "NoModeledEntry"
                        : entry >= published.StartUtc && entry < published.EndUtc ? "InsidePublishedEntryWindow"
                        : "OutsidePublishedEntryWindow";
                    var settled = outcome.Status is NasdaqResearchTradeStatus.TakeProfit or NasdaqResearchTradeStatus.StopLoss;
                    var terminal = outcome.ExitEvidenceCloseUtc;
                    var exitAtOpen = outcome.Reason is "StopAtAdverseOpen" or "TargetAtMarketableOpen";
                    var earliest = settled ? terminal - Minute - outcome.EntryUtc : null;
                    var latest = settled && !exitAtOpen ? terminal - outcome.EntryUtc : earliest;
                    var (failure, attribution) = Attribute(outcome);
                    return new NasdaqResearchTradeDiagnostic(baseline.OperatingDate, outcome, Bracket(referencePrice, outcome),
                        outcome.EntryPrice is { } price ? Bracket(price, outcome) : null,
                        MeasureExcursion(outcome, cutoff, closed), earliest, latest,
                        outcome.Reason == "NoExitBeforeDatasetCutoff" && outcome.EntryPrice is not null,
                        triggers.Select(trigger => trigger.Kind).Distinct().Order().ToArray(),
                        paths.Select(path => references[path.ReferenceId]).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(),
                        fvg, fvgPresence, timing, failure, attribution);
                }).ToArray())).ToArray());
        }).ToArray();
    }

    internal static NasdaqResearchBracket Bracket(decimal entry, NasdaqResearchSimulationOutcome outcome)
    {
        var direction = outcome.Direction == M5FvgDirection.Bullish ? 1 : -1;
        var risk = (entry - outcome.Stop) * direction;
        var reward = (outcome.Target - entry) * direction;
        return new(entry, risk, reward, risk > 0 && reward > 0 ? reward / risk : null);
    }

    internal static NasdaqResearchPriceExcursion? MeasureExcursion(NasdaqResearchSimulationOutcome outcome,
        DateTimeOffset cutoff, IReadOnlyDictionary<DateTimeOffset, Candle> closed)
    {
        if (outcome.EntryUtc is not { } entry || outcome.EntryPrice is not { } price || entry + Minute > cutoff)
            return null;
        var buy = outcome.Direction == M5FvgDirection.Bullish;
        decimal mfe = 0, mae = 0;
        var end = outcome.ExitEvidenceCloseUtc ?? cutoff;
        var through = entry;
        for (var time = entry; time + Minute <= end && time + Minute <= cutoff; time += Minute)
        {
            if (!closed.TryGetValue(time, out var candle))
                return new(mfe, mfe, mae, mae, through, "ContiguousPrefixBeforeMissingM1");
            if (candle.CloseTimeUtc == outcome.ExitEvidenceCloseUtc)
            {
                Include(candle.Open, candle.Open);
                if (outcome.Reason is "StopAtAdverseOpen" or "TargetAtMarketableOpen")
                    return new(mfe, mfe, mae, mae, time, "ThroughTerminalOpen");
                var lowerMfe = mfe;
                var lowerMae = mae;
                Include(candle.High, candle.Low);
                return new(lowerMfe, mfe, lowerMae, mae, candle.CloseTimeUtc, "TerminalRangeUpperBound");
            }
            Include(candle.High, candle.Low);
            through = candle.CloseTimeUtc;
        }
        return new(mfe, mfe, mae, mae, through, "ObservedThroughCutoff");

        void Include(decimal high, decimal low)
        {
            mfe = Math.Max(mfe, buy ? high - price : price - low);
            mae = Math.Max(mae, buy ? price - low : high - price);
        }
    }

    internal static (FailureClassification? Classification, string Attribution) Attribute(NasdaqResearchSimulationOutcome outcome) =>
        outcome.Reason switch
        {
            "MissingPostEntryMinute" or "WaitingMinuteUnavailable" or "EntryMinuteUnavailable"
                => (FailureClassification.Inconclusive, "MarketDataCoverageLimited"),
            "BothLevelsSameMinuteOrderUnknown" or "SimultaneousSetupCandidates"
                => (FailureClassification.Inconclusive, "InterpretationUnresolved"),
            "NoExitBeforeDatasetCutoff" => (FailureClassification.Inconclusive, "ObservationEndedWithOpenPosition"),
            "TargetTouchedBeforeModeledEntry" or "StopTouchedBeforeModeledEntry" or "ModeledOpenOutsideBracket"
                => (null, "ExecutionModelRejection"),
            _ when outcome.Status == NasdaqResearchTradeStatus.StopLoss
                => (FailureClassification.Inconclusive, "SimulatedStop_CanonicalRuleComplianceNotEvaluated"),
            _ when outcome.Status == NasdaqResearchTradeStatus.Rejected => (null, "ExpectedResearchRejection"),
            _ => (null, "ModeledOutcome")
        };
}
