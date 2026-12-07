using MoneyWay.Application.Strategies.Nasdaq.Liquidity;
using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum NasdaqConditionalLifecycleState
{
    Uninitialized, Prepared, WaitingForLiquidityTake, WaitingForM5Confirmation, WaitingForM1Realignment,
    EligibleForProtectionAndReservationEvaluation, Invalidated, InsufficientEvidence, SessionTerminated
}

/// <summary>A caller-declared projection of the verified sealed October Development packet.</summary>
public sealed record NasdaqConditionalLifecycleOctober(string PacketSha256, int AssumedOffsetHours);

/// <summary>Without an October projection this request is a synthetic fixture.</summary>
public sealed record NasdaqConditionalLifecycleRequest(DateOnly OperatingDate, DateTimeOffset AsOfUtc,
    CandleSeries H1, CandleSeries M5, CandleSeries M1, string SourceProvenance,
    NasdaqConditionalLifecycleOctober? OctoberDevelopment = null);

public sealed record NasdaqConditionalLifecycleTarget(decimal Price, IReadOnlyList<ContextualLiquidityReference> References,
    DateTimeOffset SelectedAtUtc);

public sealed record NasdaqConditionalLifecycleTrigger(string MarketEventId, M5ConfirmationKind Kind, Candle Candle,
    M5FvgFormation? Origin);

public sealed record NasdaqConditionalLifecycleTransition(DateTimeOffset AtUtc, NasdaqConditionalLifecycleState State,
    string Reason, Candle? Candle = null, long? NativeOpen = null, IReadOnlyList<string>? EvidenceIds = null);

public record NasdaqConditionalLifecycleProjection(DateOnly OperatingDate, DateTimeOffset AsOfUtc,
    string Provider, string Instrument, string SourceProvenance, NasdaqConditionalLifecycleOctober? OctoberDevelopment,
    IReadOnlyList<ContextualLiquidityReference> Inventory, ContextualLiquidityObservation? InitiatingTake,
    M5FvgDirection? Direction, NasdaqConditionalLifecycleTarget? ActiveTarget,
    NasdaqConditionalLifecycleTrigger? Trigger, M1CountertrendAttempt? Realignment,
    IReadOnlyList<string> OptionalContinuationFvgIds,
    IReadOnlyList<NasdaqConditionalLifecycleTransition> Transitions)
{
    public virtual string CandidateId => NasdaqConditionalH1LifecycleProjector.CandidateId;
    public virtual string Version => "1.0.0";
    public string StrategyTimeZone => "America/Bogota";
    public string AvailabilityModel => "NominalBarCloseResearchOnly";
    public bool AuthenticatedTemporalAvailability => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public virtual string? SequenceId => InitiatingTake?.Id;
    public string TraceId => FormattableString.Invariant(
        $"{CandidateId}/{Provider}/{Instrument}/{OperatingDate:yyyy-MM-dd}/{OctoberDevelopment?.AssumedOffsetHours}/{AsOfUtc:O}");
    public NasdaqConditionalLifecycleState State => Transitions[^1].State;
    public string Reason => Transitions[^1].Reason;
}

/// <summary>Projects one isolated market sequence over observable closed candles, without execution state.</summary>
public sealed class NasdaqConditionalH1LifecycleProjector
{
    public const string CandidateId = "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V1";
    private const string OctoberPacketSha256 = "6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b";
    private static readonly M5SequenceConfiguration Configuration = new(M5SweepPolicy.StrictAfterSweep,
        M5SequenceWindowPolicy.WindowEventOnly, M5SequenceFvgPolicy.FormationSequenceAfterConfirmation,
        M5FvgProfile.MiddleCloseConfirmation, NasdaqTradingWindowAlignment.Opening, NasdaqTradingWindowAlignment.Closing);
    private const M1RealignmentProfile RealignmentProfile = M1RealignmentProfile.PullbackRangeReclaim;

    public NasdaqConditionalLifecycleProjection Project(NasdaqConditionalLifecycleRequest request) =>
        Project(request, groupSameSideTakes: false);

    internal NasdaqConditionalLifecycleProjection Project(NasdaqConditionalLifecycleRequest request, bool groupSameSideTakes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SourceProvenance);
        if (request.AsOfUtc.Offset != TimeSpan.Zero || request.AsOfUtc == default ||
            request.H1.Timeframe != new Timeframe(1, TimeframeUnit.Hour) ||
            request.M5.Timeframe != new Timeframe(5, TimeframeUnit.Minute) ||
            request.M1.Timeframe != new Timeframe(1, TimeframeUnit.Minute) ||
            request.H1.ProviderId != request.M5.ProviderId || request.H1.ProviderId != request.M1.ProviderId ||
            request.H1.Symbol != request.M5.Symbol || request.H1.Symbol != request.M1.Symbol)
            throw new ArgumentException("Explicit UTC cutoff and synchronized H1, M5 and M1 series required.", nameof(request));

        DateTimeOffset Boundary(TimeOnly time) =>
            TimeZoneInfo.ConvertTimeToUtc(request.OperatingDate.ToDateTime(time), NasdaqSupervisedSessionPolicy.Zone);
        var preparation = Boundary(NasdaqTradingWindowAlignment.Preparation);
        var opening = Boundary(Configuration.WindowOpen);
        var end = Boundary(Configuration.WindowClose);
        var transitions = new List<NasdaqConditionalLifecycleTransition>();
        IReadOnlyList<ContextualLiquidityReference> inventory = [];
        ContextualLiquidityObservation? take = null;
        NasdaqConditionalLifecycleTakeGroup? takeGroup = null;
        IReadOnlyList<NasdaqConditionalLifecycleConfirmationBranch> confirmationBranches = [];
        M5FvgDirection? direction = null;
        NasdaqConditionalLifecycleTarget? target = null;
        NasdaqConditionalLifecycleTrigger? trigger = null;
        M1CountertrendAttempt? realignment = null;
        var continuationFvgs = new SortedSet<string>(StringComparer.Ordinal);

        void Record(DateTimeOffset at, NasdaqConditionalLifecycleState state, string reason, Candle? candle = null,
            IReadOnlyList<string>? evidence = null) =>
            transitions.Add(new(at, state, reason, candle,
                candle?.OpenTimeUtc.AddHours(request.OctoberDevelopment?.AssumedOffsetHours ?? 0).ToUnixTimeSeconds(), evidence));

        NasdaqConditionalLifecycleProjection Result()
        {
            var projection = new NasdaqConditionalLifecycleProjection(request.OperatingDate, request.AsOfUtc,
                request.H1.ProviderId.Value, request.H1.Symbol.Value, request.SourceProvenance, request.OctoberDevelopment,
                inventory, take, direction, target, trigger, realignment,
                Array.AsReadOnly(continuationFvgs.ToArray()), transitions.AsReadOnly());
            return groupSameSideTakes ? new NasdaqConditionalLifecycleProjectionV2(projection, takeGroup, confirmationBranches) : projection;
        }

        NasdaqConditionalLifecycleProjection Stop(DateTimeOffset at, string reason, Candle? candle = null,
            IReadOnlyList<string>? evidence = null)
        {
            Record(at, NasdaqConditionalLifecycleState.InsufficientEvidence, reason, candle, evidence);
            return Result();
        }

        if (request.OctoberDevelopment is { } october)
        {
            if (october.PacketSha256 != OctoberPacketSha256 || request.OperatingDate.Year != 2026 ||
                request.OperatingDate.Month != 10 || request.OperatingDate.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ||
                request.H1.ProviderId.Value != "oanda-global-markets-mt5-demo" || request.H1.Symbol.Value != "US100")
                throw new ArgumentException("The October hypothesis requires the sealed October US100 Development scope.", nameof(request));
            if (october.AssumedOffsetHours is 0 or 2)
                return Stop(request.AsOfUtc, "RequiredH1InventoryUnavailable_NoQuoteClosureWaiver");
            if (october.AssumedOffsetHours != 3)
                throw new ArgumentException("Only the declared October clock hypotheses are supported.", nameof(request));
        }
        if (request.AsOfUtc < preparation)
        {
            Record(request.AsOfUtc, NasdaqConditionalLifecycleState.Uninitialized, "AwaitingPreparation");
            return Result();
        }

        var sessions = new NasdaqSessionLiquidityCalculator().CalculateExplicitSessions(request.H1, request.OperatingDate, preparation);
        if (sessions.Any(session => !session.IsComplete))
            return Stop(preparation, "RequiredH1InventoryUnavailable_NoQuoteClosureWaiver");
        var london = sessions.Single(session => session.Session == "London").StartUtc;
        var through = request.AsOfUtc < end ? request.AsOfUtc : end.AddTicks(-1);
        var minutes = ClosedByOpen(request.M1);
        var fiveMinutes = ClosedByOpen(request.M5);
        var issue = FirstCoverageIssue(london, through, minutes, fiveMinutes);
        if (issue is not null && issue.At <= preparation)
            return Stop(preparation, issue.Reason);
        // Evidence at and after the first uncovered cut cannot establish or replace a sequence.
        var visible = issue is null ? through : issue.At.AddTicks(-1);
        var contextual = new CompareContextualSwingScUseCase().Execute(request.H1, request.M5, request.OperatingDate,
            london, visible, M5ResearchDataOrigin.RetrospectiveDocumentary, request.SourceProvenance);
        var tracking = contextual.Tracking;
        inventory = Array.AsReadOnly(tracking.References.Select(item => item.Reference).ToArray());
        Record(preparation, NasdaqConditionalLifecycleState.Prepared, "CompletePreparation");
        if (visible < opening) return Finish();
        Record(opening, NasdaqConditionalLifecycleState.WaitingForLiquidityTake, "EntryWindowOpened");

        var first = tracking.CandleGroups.FirstOrDefault(group => group.Candle.OpenTimeUtc >= opening &&
            group.Candle.CloseTimeUtc < end && group.PenetratedReferenceIds.Count > 0);
        if (first is null) return Finish();
        var start = first.Candle.CloseTimeUtc;
        var takeReferenceIds = first.PenetratedReferenceIds.ToHashSet(StringComparer.Ordinal);
        if (!groupSameSideTakes && first.PenetratedReferenceIds.Count != 1)
            return Stop(start, "MultipleReferencesAtFirstTake", first.Candle, first.PenetratedReferenceIds);
        if (first.OppositeSidesPenetrated)
            return Stop(start, "OppositeReferencesAtFirstTake", first.Candle, first.PenetratedReferenceIds);
        var selections = contextual.EventSelections.Where(item =>
            item.PolicyId == CompareContextualSwingScUseCase.EventPolicyId("E2") &&
            takeReferenceIds.Contains(item.LiquidityReference.Id)).ToArray();
        take = selections.Length == 1 ? selections[0].Event : null;
        if (selections.Length != takeReferenceIds.Count ||
            selections.Any(item => item.Event?.Candle.OpenTimeUtc != first.Candle.OpenTimeUtc))
            return Stop(start, "DecisiveTakeEvidenceUnavailable", first.Candle, first.PenetratedReferenceIds);
        if (groupSameSideTakes)
            takeGroup = NasdaqConditionalLifecycleTakeGroup.Create(first.Candle,
                selections.Select(item => new NasdaqConditionalLifecycleTakeMember(item.LiquidityReference, item.Event!)));

        var takeId = takeGroup?.Id ?? take!.Id;
        var sell = selections.All(item => item.LiquidityReference.HighSide);
        direction = sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish;
        var nearest = inventory.Where(reference => reference.HighSide != sell &&
            (sell ? reference.Price < first.Candle.Close : reference.Price > first.Candle.Close))
            .GroupBy(reference => reference.Price).MinBy(group => Math.Abs(group.Key - first.Candle.Close));
        if (nearest is null)
            return Stop(start, "FavorableTargetUnavailable", first.Candle, [takeId]);
        var references = Array.AsReadOnly(nearest.OrderBy(reference => reference.Id, StringComparer.Ordinal).ToArray());
        var referenceIds = Array.AsReadOnly(references.Select(reference => reference.Id).ToArray());
        var earliestHistory = references.Min(reference => reference.ObservationFromUtc);
        var pastReach = request.M1.Candles.FirstOrDefault(candle =>
            candle.OpenTimeUtc >= earliestHistory && candle.CloseTimeUtc <= start && Reached(candle, nearest.Key, sell));
        if (pastReach is not null)
            return Stop(start, "TargetReachedBeforeSelection", pastReach, referenceIds);

        var selectedSc = contextual with
        {
            EventSelections = Array.AsReadOnly(selections),
            Comparisons = contextual.Comparisons.Where(item => selections.Contains(item.EventSelection)).ToArray()
        };
        var sequences = new EvaluateM5ContextualSequenceUseCase().Execute(CandidateId, selectedSc, request.M5, [Configuration]).Results;
        var sameCloseClaims = CollectClaims((_, item) => item.Reason == "SameSweepClose" && item.WithinWindow);
        var sameClose = sameCloseClaims.SelectMany(claim => claim.Events)
            .Select(CompareNasdaqOptionalFvgPathsUseCase.MarketTriggerId).Distinct(StringComparer.Ordinal).ToArray();
        if (sameClose.Length > 0)
        {
            if (groupSameSideTakes) confirmationBranches = DescribeClaims(sameCloseClaims);
            return Stop(start, "UnresolvedTakeTriggerOrder", first.Candle, sameClose);
        }

        target = new(nearest.Key, references, start);
        Record(start, NasdaqConditionalLifecycleState.WaitingForM5Confirmation, "DecisiveTakeAndTargetFixed", first.Candle, [takeId, .. referenceIds]);
        var firstAt = sequences.Min(sequence => sequence.FirstEligibleUtc);
        var claims = CollectClaims((sequence, item) => item.Eligible && item.Event.ConfirmedAtUtc == firstAt &&
            sequence.FirstEligibleIds.Contains(item.Event.Id));
        var firstTriggers = claims.SelectMany(claim => claim.Events).DistinctBy(CompareNasdaqOptionalFvgPathsUseCase.MarketTriggerId).ToArray();
        var branches = groupSameSideTakes ? DescribeClaims(claims) : [];
        var equivalent = !groupSameSideTakes || NasdaqConditionalH1LifecycleProjectorV2.EquivalentConfirmations(branches);
        var confirmation = firstTriggers.FirstOrDefault();
        var optionalFvgs = sequences.SelectMany(sequence =>
                sequence.FvgDiagnostics.Where(item => item.Eligible && sequence.FirstEligibleIds.Contains(item.ConfirmationId)))
            .ToLookup(item => item.Zone.Formation.FormationUtc, item => item.Zone.Formation.Id);
        var scan = firstTriggers.Length == 1 && equivalent
            ? EvaluateM1RealignmentCandidateUseCase.Scan(new(request.OperatingDate, confirmation!.ConfirmedAtUtc,
                direction.Value, opening, end), RealignmentProfile, visible,
                request.M1.Candles.Where(candle => candle.CloseTimeUtc <= visible).ToArray())
            : null;
        var groups = tracking.CandleGroups.ToDictionary(group => group.Candle.CloseTimeUtc);

        for (var at = start.AddMinutes(1); at <= visible; at = at.AddMinutes(1))
        {
            var minute = minutes[at.AddMinutes(-1)];
            groups.TryGetValue(at, out var group);
            var waitingForTrigger = trigger is null;
            fiveMinutes.TryGetValue(at.AddMinutes(-5), out var sweep);
            var extends = waitingForTrigger && sweep?.CloseTimeUtc == at &&
                (sell ? sweep.High > first.Candle.High : sweep.Low < first.Candle.Low);
            if (waitingForTrigger && group is not null && group.PenetratedReferenceIds.Any(id =>
                !takeReferenceIds.Contains(id) && inventory.Any(reference => reference.Id == id && reference.HighSide == sell)))
                extends = true;

            var confirms = confirmation?.ConfirmedAtUtc == at;
            if (confirms && groupSameSideTakes) confirmationBranches = branches;
            var reclaims = scan?.FirstRealignmentUtc == at;
            var pullsBack = scan?.Attempts.FirstOrDefault(item => item.ObservedAtUtc == at);
            var opposite = inventory.Where(reference => reference.HighSide != sell &&
                    AnalyzeLondonAsiaInteractionUseCase.ObserveSide(minute, reference.Price, reference.HighSide).StrictPenetration)
                .Select(reference => reference.Id).ToArray();
            var reach = Reached(minute, target.Price, sell);
            var invalidates = trigger is not null && confirmation!.OriginZone?.InvalidationUtc == at;
            var cancels = opposite.Length > 0 || reach || invalidates;
            if (cancels || extends && confirms)
            {
                var evidence = new List<string>(opposite);
                if (reach) evidence.AddRange(referenceIds);
                if (invalidates) evidence.Add(trigger!.MarketEventId);
                if (confirms || reclaims || extends)
                {
                    if (confirms) evidence.AddRange(firstTriggers.Select(CompareNasdaqOptionalFvgPathsUseCase.MarketTriggerId));
                    if (reclaims) evidence.AddRange(scan!.FirstRealignmentIds);
                    if (extends) evidence.AddRange(group?.PenetratedReferenceIds ?? [takeId]);
                    return Stop(at, "MaterialEventsAtSameCut", minute,
                        Array.AsReadOnly(evidence.Distinct(StringComparer.Ordinal).ToArray()));
                }
                Record(at, NasdaqConditionalLifecycleState.Invalidated,
                    reach ? "ActiveTargetReached" : opposite.Length > 0 ? "OppositeTakeObserved" : "TriggerContextInvalidated",
                    minute, Array.AsReadOnly(evidence.Distinct(StringComparer.Ordinal).ToArray()));
                return Result();
            }
            if (extends)
                return Stop(at, "UnresolvedSameSideAnchorReplacement", sweep, group?.PenetratedReferenceIds);
            if (trigger is not null && confirmation!.OriginZone?.EvidenceLimitedAtUtc == at)
                return Stop(at, "TriggerSourceEvidenceUnavailable", minute, [trigger.MarketEventId]);
            if (confirmation is not null && confirms)
            {
                if (!equivalent)
                    return Stop(at, "ConflictingGroupedConfirmationPaths", confirmation.EvidenceCandle,
                        Array.AsReadOnly(branches.SelectMany(branch =>
                            branch.Confirmations.Select(item => item.ConfirmationId).Prepend(branch.ObservationId)).ToArray()));
                if (firstTriggers.Length != 1)
                    return Stop(at, "AmbiguousFirstTrigger", confirmation.EvidenceCandle,
                        Array.AsReadOnly(firstTriggers.Select(CompareNasdaqOptionalFvgPathsUseCase.MarketTriggerId).ToArray()));
                trigger = new(CompareNasdaqOptionalFvgPathsUseCase.MarketTriggerId(confirmation), confirmation.Kind, confirmation.EvidenceCandle,
                    confirmation.OriginZone?.Formation);
                Record(at, NasdaqConditionalLifecycleState.WaitingForM1Realignment,
                    "UniqueM5TriggerObserved", trigger.Candle, [trigger.MarketEventId]);
            }
            if (realignment is null && pullsBack is not null)
                Record(at, NasdaqConditionalLifecycleState.WaitingForM1Realignment, "PullbackObserved", minute, [pullsBack.Id]);
            if (trigger is not null && realignment is null && !reclaims)
                continuationFvgs.UnionWith(optionalFvgs[at]);
            if (reclaims)
            {
                realignment = scan!.Attempts.Single(item => scan.FirstRealignmentIds.Contains(item.Id));
                Record(at, NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation,
                    "FirstEligibleRealignmentObserved", minute, [realignment.Id, trigger!.MarketEventId]);
            }
            if (group?.PenetratedReferenceIds.Any(takeReferenceIds.Contains) == true)
                Record(at, transitions[^1].State, "CompatibleSameSideRepeat", group.Candle, group.PenetratedReferenceIds);
        }
        return Finish();

        Dictionary<DateTimeOffset, Candle> ClosedByOpen(CandleSeries series) => series.Candles
            .Where(candle => candle.CloseTimeUtc <= through).ToDictionary(candle => candle.OpenTimeUtc);

        (ContextualScEventSelection Selection, M5SequenceConfirmation[] Events)[] CollectClaims(
            Func<M5SequenceResult, M5ConfirmationDiagnostic, bool> include) =>
            sequences.Select(sequence => (sequence.Episode.Selection,
                sequence.Confirmations.Where(item => include(sequence, item)).Select(item => item.Event).ToArray())).ToArray();

        NasdaqConditionalLifecycleProjection Finish()
        {
            if (issue is not null) return Stop(issue.At, issue.Reason);
            if (request.AsOfUtc >= end)
                Record(end, NasdaqConditionalLifecycleState.SessionTerminated, "ExclusiveWindowEnd");
            return Result();
        }
    }

    private static IReadOnlyList<NasdaqConditionalLifecycleConfirmationBranch> DescribeClaims(
        IEnumerable<(ContextualScEventSelection Selection, M5SequenceConfirmation[] Events)> claims) =>
        Array.AsReadOnly(claims.Select(claim =>
            new NasdaqConditionalLifecycleConfirmationBranch(claim.Selection.LiquidityReference.Id, claim.Selection.Event!.Id,
                Array.AsReadOnly(claim.Events.Select(NasdaqConditionalLifecycleConfirmationEvidence.From).ToArray()))).ToArray());

    private static bool Reached(Candle candle, decimal level, bool sell) => sell ? candle.Low <= level : candle.High >= level;

    private sealed record CoverageIssue(DateTimeOffset At, string Reason);

    private static CoverageIssue? FirstCoverageIssue(DateTimeOffset london, DateTimeOffset through,
        IReadOnlyDictionary<DateTimeOffset, Candle> minutes, IReadOnlyDictionary<DateTimeOffset, Candle> fiveMinutes)
    {
        for (var at = london.AddMinutes(1); at <= through; at = at.AddMinutes(1))
        {
            if (!minutes.TryGetValue(at.AddMinutes(-1), out var minute) || minute.CloseTimeUtc != at)
                return new(at, "RequiredM1CoverageUnavailable");
            if ((at - london).TotalMinutes % 5 != 0) continue;
            if (!fiveMinutes.TryGetValue(at.AddMinutes(-5), out var m5) || m5.CloseTimeUtc != at)
                return new(at, "RequiredM5CoverageUnavailable");
            var rows = Enumerable.Range(1, 5).Select(offset => minutes[at.AddMinutes(-offset)]).ToArray();
            if (m5.Open != rows[^1].Open || m5.Close != minute.Close ||
                m5.High != rows.Max(row => row.High) || m5.Low != rows.Min(row => row.Low))
                return new(at, "InconsistentM1M5Ohlc");
        }
        return null;
    }
}
