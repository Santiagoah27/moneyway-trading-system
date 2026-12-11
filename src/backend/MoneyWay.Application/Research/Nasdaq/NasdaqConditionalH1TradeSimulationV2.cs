using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqConditionalTradeSimulationV2Result(NasdaqConditionalLifecycleProjectionV2 Lifecycle,
    NasdaqConditionalH1BracketEvaluation? SignalBracket, DateTimeOffset? ReservedAtUtc,
    NasdaqConditionalLifecycleProjectionV2? PreEntryLifecycle, NasdaqResearchSimulationOutcome? Outcome)
{
    public string CandidateId => Lifecycle is NasdaqConditionalLifecycleProjectionV3
        ? NasdaqConditionalH1TradeSimulationV2.LifecycleV3ComparisonId : NasdaqConditionalH1TradeSimulationV2.Id;
    public string Version => "2.0.0";
    public string PriceEvidence => "ModeledOHLC";
    public bool AuthenticatedTemporalAvailability => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public bool ProspectiveExecutionEligible => false;
    public string ProspectiveExecutionBlocker => "ExecutableBidAskAndBrokerFeasibilityUnavailable";
    public decimal? NetR => null;
    public decimal? InitialRiskPoints => Outcome is { EntryPrice: { } entry, Stop: { } stop } ? Math.Abs(entry - stop) : null;
    public decimal? RewardPoints => Outcome is { EntryPrice: { } entry, Target: { } target } ? Math.Abs(target - entry) : null;
}

/// <summary>Composes the first realignment and frozen bracket with the delayed OHLC research contract.</summary>
public sealed class NasdaqConditionalH1TradeSimulationV2
{
    public const string Id = "EXP-NQ-CONDITIONAL-H1-TRADE-SIMULATION-V2";
    public const string LifecycleV3ComparisonId = "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V3-SIMULATION-V2";

    public NasdaqConditionalTradeSimulationV2Result Evaluate(NasdaqConditionalLifecycleRequest request) =>
        Evaluate(request, new NasdaqConditionalH1LifecycleProjectorV2().Project);

    public NasdaqConditionalTradeSimulationV2Result EvaluateWithLifecycleV3(NasdaqConditionalLifecycleRequest request) =>
        Evaluate(request, new NasdaqConditionalH1LifecycleProjectorV3().Project);

    internal static NasdaqConditionalTradeSimulationV2Result EvaluateAdmitted(NasdaqConditionalLifecycleRequest request,
        int offsetHours, bool reviseSweepAnchor)
    {
        if (request.OctoberDevelopment is not null)
            throw new ArgumentException("Use the original October execution path for the October packet.", nameof(request));
        var projector = new NasdaqConditionalH1LifecycleProjector();
        return Evaluate(request, cut => (NasdaqConditionalLifecycleProjectionV2)projector.Project(cut,
            groupSameSideTakes: true, reviseSweepAnchor: reviseSweepAnchor, admittedOffsetSeconds: checked(offsetHours * 3600)));
    }

    internal static NasdaqConditionalTradeSimulationV2Result Evaluate(NasdaqConditionalLifecycleRequest request,
        Func<NasdaqConditionalLifecycleRequest, NasdaqConditionalLifecycleProjectionV2> project,
        NasdaqPreparedH1Inventory? conditionalInventory = null,
        Func<DateTimeOffset, bool>? signalObservable = null,
        Func<DateTimeOffset, DateTimeOffset, string?>? entryEvidenceBlock = null)
    {
        if (request.AsOfUtc.Offset != TimeSpan.Zero || request.AsOfUtc == default)
            throw new ArgumentException("An explicit UTC observation cutoff is required.", nameof(request));

        var opening = Boundary(NasdaqTradingWindowAlignment.Opening);
        var end = Boundary(NasdaqTradingWindowAlignment.Closing);
        var cutoff = request.AsOfUtc < end ? request.AsOfUtc : end;
        var lifecycle = project(request with { AsOfUtc = cutoff });
        // The lifecycle retains its sole first realignment even if a later transition cancels it.
        // Use that timestamp to locate the signal, then replay the signal and pre-entry cuts independently.
        if (lifecycle.Realignment?.ConfirmedAtUtc is not { } signalAt || signalObservable?.Invoke(signalAt) == false)
            return new(lifecycle, null, null, null, null);

        var bracket = NasdaqConditionalH1BracketEligibility.Evaluate(project(request with { AsOfUtc = signalAt }),
            request.H1, request.M5, conditionalInventory);
        if (!bracket.BracketEligible)
            return new(lifecycle, bracket, null, null, null);

        var signal = bracket.Lifecycle;
        var stop = bracket.StopLoss!.Selected!;
        var target = bracket.TakeProfit!;
        var setup = new NasdaqResearchSimulationOutcome(signal.Realignment!.Id, signalAt, signal.Direction!.Value,
            signal.ConfirmationBranches.Count, stop.Price, target.TargetPrice, NasdaqResearchTradeStatus.Rejected, "GeometryPrepared")
        {
            StopPivotId = stop.Id,
            TargetReferenceIds = target.SelectedIds
        };
        var reservation = NasdaqResearchTradeSimulation.SessionReservation([setup], opening, end, cutoff);
        if (reservation.ReservedAtUtc is not { } reservedAt)
            return new(lifecycle, bracket, null, null, setup with { Reason = "SetupOutsideVisibleEntryWindow" });

        var closed = NasdaqResearchTradeSimulation.ReadClosedMinutes(request.M1, cutoff);
        var entryAt = reservedAt + NasdaqResearchTradeSimulation.Minute;
        NasdaqConditionalLifecycleProjectionV2? preEntry = null;
        if (entryAt <= cutoff && entryAt < end)
        {
            if (entryEvidenceBlock?.Invoke(reservedAt, entryAt) is { } receiptBlock)
                return Result(setup with { Status = NasdaqResearchTradeStatus.Unresolved, Reason = receiptBlock });
            preEntry = project(request with { AsOfUtc = entryAt });
            if (closed.ContainsKey(reservedAt))
            {
                if (!SameEligibleLineage(signal, preEntry))
                    return Result(setup with
                    {
                        Status = preEntry.Reason == "MaterialEventsAtSameCut"
                            ? NasdaqResearchTradeStatus.Unresolved : NasdaqResearchTradeStatus.Rejected,
                        Reason = preEntry.State == NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation
                            ? "PreEntryLifecycleIdentityChanged" : $"PreEntryLifecycle/{preEntry.Reason}"
                    });

                var rejection = NasdaqSessionAttemptReservationV2.CheckStop(stop,
                    setup.Direction == M5FvgDirection.Bullish, signalAt, request.M5, entryAt);
                if (rejection is not null)
                    return Result(setup with { Reason = rejection });
            }
        }

        var entry = NasdaqResearchTradeSimulation.EvaluateEntry(setup, end, cutoff, closed, nextBarOpen: false);
        var exitCut = conditionalInventory is null ? cutoff : request.AsOfUtc;
        return Result(entry.EntryUtc.HasValue ? NasdaqResearchTradeSimulation.ResolveOutcome(entry, exitCut,
            exitCut == cutoff ? closed : NasdaqResearchTradeSimulation.ReadClosedMinutes(request.M1, exitCut)) : entry);

        NasdaqConditionalTradeSimulationV2Result Result(NasdaqResearchSimulationOutcome outcome) =>
            new(lifecycle, bracket, reservedAt, preEntry, outcome);

        DateTimeOffset Boundary(TimeOnly time) =>
            TimeZoneInfo.ConvertTimeToUtc(request.OperatingDate.ToDateTime(time), NasdaqSupervisedSessionPolicy.Zone);
    }

    private static bool SameEligibleLineage(NasdaqConditionalLifecycleProjectionV2 signal,
        NasdaqConditionalLifecycleProjectionV2 current) =>
        current.State == NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation &&
        current.SequenceId == signal.SequenceId && current.Direction == signal.Direction &&
        current.Realignment?.Id == signal.Realignment?.Id && current.ActiveTarget is { } target &&
        signal.ActiveTarget is { } original && target.Price == original.Price &&
        target.SelectedAtUtc == original.SelectedAtUtc && target.References.Select(item => item.Id)
            .SequenceEqual(original.References.Select(item => item.Id), StringComparer.Ordinal);
}
