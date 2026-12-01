using System.Text.Json;
using MoneyWay.Application.Strategies.Nasdaq.ReplayInputs;
using MoneyWay.Application.StrategyDefinitions.Nasdaq;
using MoneyWay.Application.StrategyReplay.Workflow;
using MoneyWay.Domain.MarketData;
using MoneyWay.Domain.Strategies;
using static MoneyWay.Application.Strategies.Nasdaq.MentorSessions.NasdaqReviewStage;

namespace MoneyWay.Application.Strategies.Nasdaq.MentorSessions;

/// <summary>Checks a documentary inventory at a fixed cutoff. Creates no replay input, market state or rule evaluation.</summary>
public sealed class NasdaqStandardReviewPreflight
{
    private sealed record Stage(NasdaqReviewStage Id, string? Rule, string Contract, bool Optional = false,
        string? CandleTimeframe = null);

    private static readonly Stage[] Stages =
    [
        new(Preparation, "NQ-TIME-003", nameof(NasdaqPreparationCompletionObservation)),
        new(H4Context, "NQ-H4-001", nameof(NasdaqHumanH4ContextObservation), CandleTimeframe: "4h"),
        new(StructuralLiquidity, "NQ-LIQ-002", nameof(NasdaqHumanStructuralLiquidityObservation), Optional: true),
        new(LiquidityTake, "NQ-LIQ-003", nameof(NasdaqHumanRelevantLiquidityTakeObservation)),
        new(BranchApplicability, null, nameof(NasdaqHumanBranchApplicabilityObservation)),
        new(M5Trigger, "NQ-M5-001", nameof(NasdaqHumanM5TriggerObservation), CandleTimeframe: "5m"),
        new(ContinuationFvg, "NQ-FVG-001", nameof(NasdaqHumanM5FvgObservation), Optional: true, CandleTimeframe: "5m"),
        new(FvgQuality, "NQ-FVG-002", nameof(NasdaqHumanM5FvgQualityObservation), Optional: true),
        new(M1Pullback, "NQ-M1-001", nameof(NasdaqHumanM1CorrectiveRetracementObservation), CandleTimeframe: "1m"),
        new(M1Realignment, "NQ-M1-002", nameof(NasdaqHumanM1RealignmentObservation), CandleTimeframe: "1m"),
        new(StructuralStopLoss, "NQ-SL-001", nameof(NasdaqHumanStructuralStopLossObservation), CandleTimeframe: "5m"),
        new(TakeProfit, "NQ-TP-001", nameof(NasdaqHumanTakeProfitObservation)),
        new(RiskExposure, "NQ-RISK-001", nameof(NasdaqRiskExposureObservation)),
        new(SessionLifecycle, null, nameof(NasdaqSupervisedSessionEvent), Optional: true),
    ];

    public NasdaqStandardReviewPackage Export(NasdaqStandardReviewRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var scope = request.Scope ?? throw new ArgumentException("Exact session scope required.");
        var definition = MoneyWayNasdaqStrategyDefinition.Instance;
        if (scope.StrategyId != definition.StrategyId.Value || scope.StrategyVersion != definition.Version.Value
            || request.Path != NasdaqStrategyPath.Standard)
            throw new ArgumentException("Explicit Standard path and published Nasdaq strategy version required.");
        Text(request.PackageId);
        Text(scope.ProviderId);
        Text(scope.Symbol);
        var identity = new NasdaqDemoSessionIdentity(definition.StrategyId, definition.Version,
            new MarketDataProviderId(scope.ProviderId), new MarketSymbol(scope.Symbol), scope.TradingDay);
        Utc(request.AsOfUtc);
        var zone = NasdaqSupervisedSessionPolicy.Zone;
        var day = scope.TradingDay.ToDateTime(TimeOnly.MinValue);
        var dayStart = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(day, zone));
        var window = new NasdaqTradingWindowFact(dayStart, zone);
        var preparationStart = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(day.AddHours(8), zone));
        var sessionKey = NasdaqSupervisedSessionPolicy.SessionKey(identity);
        if (request.AsOfUtc < dayStart) throw new ArgumentException("The cutoff precedes the Bogotá operating day.");

        var sources = Prefix(request.Sources, source => source.RecordedAtUtc, source => source.Id, request.AsOfUtc);
        var records = Prefix(request.Records, record => record.AnnotatedAtUtc, record => record.Id, request.AsOfUtc);
        var sourceById = sources.ToDictionary(source => source.Id, StringComparer.Ordinal);
        var recordById = records.ToDictionary(record => record.Id, StringComparer.Ordinal);
        foreach (var source in sources)
        {
            if (source.ProviderId != scope.ProviderId || source.Symbol != scope.Symbol)
                throw new ArgumentException("Source provider and original instrument must match the exact session.");
            NasdaqSupervisedExecutionEvidenceDraft.Reference(source.Reference);
            if (source.Sha256 is { } hash && (hash.Length != 64 || !hash.All(char.IsAsciiHexDigit)))
                throw new ArgumentException("Source SHA256 must be a 64-digit hexadecimal digest.");
        }
        var superseded = new HashSet<string>(StringComparer.Ordinal);
        foreach (var record in records)
        {
            ValidateRecord(record, identity, sessionKey);
            if (record.Kind != NasdaqReviewRecordKind.Correction) continue;
            if (record.SupersedesId is not { } priorId || !recordById.TryGetValue(priorId, out var prior)
                || prior.Stage != record.Stage || prior.AnnotatedAtUtc >= record.AnnotatedAtUtc
                || !superseded.Add(priorId))
                throw new ArgumentException("A correction must reference one unsuperseded, earlier record of the same stage.");
        }

        var diagnostic = request.DiagnosticLink is { } link && link.RecordedAtUtc <= request.AsOfUtc ? link : null;
        if (diagnostic is not null)
        {
            Utc(diagnostic.RecordedAtUtc);
            var reference = diagnostic.Reference ?? throw new ArgumentException("Exact diagnostic reference required.");
            reference.Validate();
            if (reference.SessionKey != sessionKey || reference.AsOfUtc > diagnostic.RecordedAtUtc
                || NasdaqSupervisedSessionPolicy.TradingDay(reference.AsOfUtc) != scope.TradingDay)
                throw new ArgumentException("Diagnostic reference must match this session key and Bogotá day.");
        }

        var workflow = MoneyWayReplayWorkflowDefinitions.GetAll().Single(entry =>
            entry.StrategyId == identity.StrategyId && entry.StrategyVersion == identity.StrategyVersion);
        var results = new Dictionary<NasdaqReviewStage, NasdaqReviewDependency>();
        var active = records.Where(row => !superseded.Contains(row.Id)).ToLookup(row => row.Stage);
        foreach (var stage in Stages)
        {
            var candidates = active[stage.Id].ToArray();
            // Later notes remain in the exported history even when an original review is present.
            var originalReviews = candidates.Where(row => row.Kind != NasdaqReviewRecordKind.RetrospectiveAnnotation).ToArray();
            var selected = originalReviews.Length > 0 ? originalReviews : candidates;
            var predecessors = Predecessors(stage, workflow).Distinct().ToList();
            if (stage.Id == LiquidityTake && selected.Any(row => row.DependsOn.Any(id =>
                recordById.TryGetValue(id, out var linked) && linked.Stage == StructuralLiquidity)))
                predecessors.Add(StructuralLiquidity);
            var blocked = predecessors.Where(id => !IsDocumented(results[id])).Select(id => (NasdaqReviewStage?)id).FirstOrDefault();
            if (stage.Id == M1Pullback && blocked is null)
                blocked = new[] { ContinuationFvg, FvgQuality }.Where(id => IsUnsafeSelectedFvg(results[id]))
                    .Select(id => (NasdaqReviewStage?)id).FirstOrDefault();
            var status = selected.Length == 0
                ? stage.Optional ? "OptionalEvidenceNotSelected" : "MissingEvidence"
                : Assess(stage, selected);
            // A quality review with no corresponding selected FVG is independently actionable.
            if (stage.Id == FvgQuality && selected.Length > 0 && blocked == ContinuationFvg
                && !IsUnsafeSelectedFvg(results[ContinuationFvg]))
            {
                blocked = null;
                status = "MissingDependencyLink";
            }
            results.Add(stage.Id, new(stage.Id, stage.Rule, stage.Contract, status, selected.Select(row => row.Id).ToArray(), blocked?.ToString()));

            string Assess(Stage descriptor, NasdaqStandardReviewRecord[] candidates)
            {
                if (candidates.Any(row => row.Disposition == NasdaqReviewDisposition.Conflict)
                    || (descriptor.Id != SessionLifecycle && candidates.Skip(1).Any(row => !SameReview(candidates[0], row))))
                    return "ConflictingEvidence";
                foreach (var row in candidates)
                {
                    var own = AssessRecord(descriptor, row, sourceById, recordById, preparationStart, window);
                    if (own is not ("Documented" or "CleanAbsence")) return own;
                    if (row.DependsOn.Any(superseded.Contains))
                        return "SupersededDependencyLink";
                    if (predecessors.Any(id => IsDocumented(results[id]) && !row.DependsOn.Any(results[id].RecordIds.Contains)))
                        return "MissingDependencyLink";
                }
                return candidates[0].Disposition == NasdaqReviewDisposition.CleanAbsence ? "CleanAbsence" : "Documented";
            }
        }

        var dependencies = results.Values.ToArray();
        var firstUnmet = dependencies.FirstOrDefault(item =>
            !IsDocumented(item) && item.Stage != SessionLifecycle
            && (item.Stage != StructuralLiquidity || results[LiquidityTake].BlockingStage == nameof(StructuralLiquidity))
            && item.Status is not ("OptionalEvidenceNotSelected" or "CleanAbsence")
            && item.BlockingStage is null);

        return new(request.PackageId, scope, NasdaqStrategyPath.Standard, request.AsOfUtc, preparationStart,
            window.StartUtc, window.EndUtc, sources, records, diagnostic,
            workflow.RulePrerequisites.Select(item => new NasdaqCanonicalRuleDependency(item.DownstreamRuleId.Value,
                item.PrerequisiteRuleIds.Select(rule => rule.Value).ToArray(), item.AlternativePrerequisiteRuleId?.Value,
                item.RequiresLatestPrerequisitePass)).ToArray(), dependencies, firstUnmet);
    }

    private static IEnumerable<NasdaqReviewStage> Predecessors(Stage stage, StrategyReplayWorkflowDefinition workflow)
    {
        if (stage.Rule is not null)
        {
            foreach (var rule in workflow.GetPrerequisiteRuleIds(new RuleId(stage.Rule)))
            {
                // TIME facts and the derived eligibility fact only exist in replay.
                var owner = rule.Value == "NQ-M1-003" ? M1Realignment
                    : Stages.SingleOrDefault(item => item.Rule == rule.Value)?.Id;
                if (owner is { } reviewStage) yield return reviewStage;
            }
        }
        // These dependencies are enforced by the respective evaluators/selectors.
        if (stage.Id == BranchApplicability) yield return LiquidityTake;
        if (stage.Id == M5Trigger) yield return BranchApplicability;
        if (stage.Id == RiskExposure) yield return StructuralStopLoss;
    }

    private static string AssessRecord(Stage stage, NasdaqStandardReviewRecord record,
        IReadOnlyDictionary<string, NasdaqStandardReviewSource> sources,
        IReadOnlyDictionary<string, NasdaqStandardReviewRecord> records, DateTimeOffset preparationStart,
        NasdaqTradingWindowFact window)
    {
        if (record.Disposition == NasdaqReviewDisposition.UnavailableMarketData) return "UnavailableMarketData";
        if (record.Disposition == NasdaqReviewDisposition.Unresolved) return "UnresolvedHumanReview";
        var original = record;
        while (original.SupersedesId is { } priorId) original = records[priorId];
        if (original.Kind == NasdaqReviewRecordKind.RetrospectiveAnnotation) return "RetrospectiveAnnotation";
        if (stage.Id == Preparation && (record.AnnotatedAtUtc < preparationStart || record.AnnotatedAtUtc >= window.StartUtc
            || record.OriginalObservedAtUtc is { } completed && (completed < preparationStart || completed >= window.StartUtc)))
            return "PreparationOutsideWindow";
        if (stage.Id == H4Context && (original.AnnotatedAtUtc < preparationStart || original.AnnotatedAtUtc >= window.StartUtc
            || original.OriginalObservedAtUtc is { } reviewed && (reviewed < preparationStart || reviewed >= window.StartUtc)))
            return "InitialH4ReviewOutsidePreparationWindow";
        if (record.SourceIds.Length == 0 || record.SourceIds.Any(id => !sources.TryGetValue(id, out var source)
            || source.RecordedAtUtc > record.AnnotatedAtUtc))
            return "MissingSourceEvidence";
        if (record.DependsOn.Any(id => !records.TryGetValue(id, out var prior)
            || prior.AnnotatedAtUtc > record.AnnotatedAtUtc || prior.Stage >= record.Stage))
            return "MissingDependencyLink";
        if (record.Disposition == NasdaqReviewDisposition.CleanAbsence) return "CleanAbsence";
        if (record.OriginalObservedAtUtc is null) return "OriginalObservationTimeUnresolved";
        if (stage.Id == BranchApplicability && record.ReviewedPath != NasdaqStrategyPath.Standard) return "InvalidBranchApplicability";
        if (stage.Id == Preparation && (record.Preparation is not { } draft
            || NasdaqProspectivePreparationProjection.MissingDocumentaryInputs(draft,
                record.SourceIds.Any(id => sources[id].Sha256 is not null)).Count != 0))
            return "UnresolvedHumanReview";
        if (stage.Id == H4Context && (record.Direction is null or NasdaqHumanH4PermittedDirection.Unresolved
            || record.H4Context is null or NasdaqHumanH4ContextKind.Unresolved))
            return "UnresolvedHumanReview";
        if (stage.CandleTimeframe is { } timeframe && !record.Candles.Any(candle => candle.Timeframe == timeframe))
            return "MissingSourceEvidence";
        if (stage.Id is not (Preparation or BranchApplicability or FvgQuality)
            && (record.Details is not { } details || !details.EnumerateObject().Any()))
            return "MissingReviewDetails";
        if (stage.Id is LiquidityTake or M5Trigger or M1Pullback or M1Realignment)
        {
            if (record.EffectiveAtUtc is not { } effective) return "EffectiveTimeUnresolved";
            if (!window.Contains(effective)) return "OutsidePublishedTradingWindow";
        }

        var chronology = CheckMarketOrder(record, records);
        if (chronology is not null) return chronology;

        if (stage.Id == FvgQuality)
            return record.FvgQuality switch
            {
                NasdaqHumanM5FvgQualityDecision.Approved => "Documented",
                NasdaqHumanM5FvgQualityDecision.Rejected => "SelectedFvgRejected",
                _ => "UnresolvedHumanReview",
            };
        return "Documented";
    }

    private static string? CheckMarketOrder(NasdaqStandardReviewRecord row,
        IReadOnlyDictionary<string, NasdaqStandardReviewRecord> records)
    {
        var predecessor = row.Stage switch
        {
            M5Trigger => LiquidityTake,
            ContinuationFvg or M1Pullback => M5Trigger,
            M1Realignment => M1Pullback,
            _ => (NasdaqReviewStage?)null,
        };
        if (predecessor is null || row.EffectiveAtUtc is not { } effective) return null;
        foreach (var prior in row.DependsOn.Select(id => records[id]).Where(record => record.Stage == predecessor))
        {
            if (prior.EffectiveAtUtc > effective) return "DependencyChronologyConflict";
            if (prior.EffectiveAtUtc == effective && (row.Stage == M5Trigger
                    && row.SameCandleOrder != NasdaqHumanM5TakeTriggerOrder.TakeBeforeTriggerConfirmation
                || row.Stage == M1Realignment && row.PullbackBeforeRealignmentAtSameClose != true))
                return "SameCloseOrderUnresolved";
        }
        return null;
    }

    private static bool IsDocumented(NasdaqReviewDependency dependency) =>
        dependency.Status == "Documented" && dependency.BlockingStage is null;

    private static bool IsUnsafeSelectedFvg(NasdaqReviewDependency dependency) =>
        dependency.RecordIds.Count > 0 && !IsDocumented(dependency) && dependency.Status != "CleanAbsence";

    private static bool SameReview(NasdaqStandardReviewRecord x, NasdaqStandardReviewRecord y) =>
        x.Disposition == y.Disposition && x.EffectiveAtUtc == y.EffectiveAtUtc && x.Direction == y.Direction
        && x.H4Context == y.H4Context && x.ReviewedPath == y.ReviewedPath && x.FvgQuality == y.FvgQuality
        && x.SameCandleOrder == y.SameCandleOrder && x.PullbackBeforeRealignmentAtSameClose == y.PullbackBeforeRealignmentAtSameClose
        && x.Candles.ToHashSet().SetEquals(y.Candles) && x.DependsOn.ToHashSet().SetEquals(y.DependsOn)
        && (x.Details is { } left && y.Details is { } right ? JsonElement.DeepEquals(left, right) : x.Details is null && y.Details is null)
        && (x.Preparation is null || y.Preparation is null
            ? x.Preparation is null && y.Preparation is null
            : JsonElement.DeepEquals(JsonSerializer.SerializeToElement(x.Preparation), JsonSerializer.SerializeToElement(y.Preparation)));

    private static void ValidateRecord(NasdaqStandardReviewRecord record, NasdaqDemoSessionIdentity identity, string sessionKey)
    {
        Text(record.Reviewer);
        if (!Enum.IsDefined(record.Stage) || !Enum.IsDefined(record.Kind) || !Enum.IsDefined(record.Disposition))
            throw new ArgumentException("Unknown review stage, kind or disposition.");
        if (record.SourceIds is null || record.DependsOn is null || record.Candles is null
            || record.SourceIds.Length > 32 || record.DependsOn.Length > 32 || record.Candles.Length > 64)
            throw new ArgumentException("Bounded source, dependency and candle references are required.");
        foreach (var id in record.SourceIds.Concat(record.DependsOn)) Text(id);
        if (record.DependsOn.Contains(record.Id, StringComparer.Ordinal))
            throw new ArgumentException("A record cannot depend on itself.");
        if (record.OriginalObservedAtUtc is { } original) Utc(original);
        if (record.EffectiveAtUtc is { } effective) Utc(effective);
        if (record.OriginalObservedAtUtc > record.AnnotatedAtUtc || record.EffectiveAtUtc > record.AnnotatedAtUtc
            || record.EffectiveAtUtc > record.OriginalObservedAtUtc)
            throw new ArgumentException("Claimed timing must preserve effective, original observation and annotation order.");
        if ((record.OriginalTime is null) != (record.OriginalClockDomain is null))
            throw new ArgumentException("A native observation label requires its original clock domain.");
        if (record.OriginalTime is { } nativeTime) Text(nativeTime);
        if (record.OriginalClockDomain is { } nativeClock) Text(nativeClock);
        if (record.Kind != NasdaqReviewRecordKind.Original) Text(record.Reason);
        if (record.Kind != NasdaqReviewRecordKind.Correction && record.SupersedesId is not null)
            throw new ArgumentException("Only a correction can supersede an observation.");
        if (record.Disposition == NasdaqReviewDisposition.CleanAbsence && record.Stage != ContinuationFvg)
            throw new ArgumentException("Clean absence is supported only for optional continuation FVG.");
        if (record.Preparation is { } prep)
        {
            if (record.Stage != Preparation || prep.SessionKey != sessionKey)
                throw new ArgumentException("Preparation evidence must belong to the exact review session.");
            prep.Validate(identity);
        }
        if (record.PreparationReceipt is { } receipt)
        {
            Utc(receipt.ReceivedAtUtc);
            Utc(receipt.RegisteredAtUtc);
            if (record.Preparation is null || receipt.RecordId == Guid.Empty || receipt.Revision < 1
                || receipt.RevisionHash is not { Length: 64 } hash || !hash.All(char.IsAsciiHexDigit)
                || receipt.RegisteredAtUtc < receipt.ReceivedAtUtc || receipt.RegisteredAtUtc > record.AnnotatedAtUtc)
                throw new ArgumentException("The preparation receipt must preserve the exact revision and original receipt chronology.");
        }
        if (record.Details is { ValueKind: not JsonValueKind.Object })
            throw new ArgumentException("Review details must be a documentary JSON object.");

        foreach (var candle in record.Candles)
        {
            if (candle is null || !record.SourceIds.Contains(candle.SourceId, StringComparer.Ordinal)
                || candle.Timeframe is not ("4h" or "1h" or "5m" or "1m"))
                throw new ArgumentException("Candle references must identify a source and its original timeframe.");
            if (candle.OpenTimeUtc is { } open) Utc(open);
            if (candle.CloseTimeUtc is { } close) Utc(close);
            if ((candle.NativeOpen is null) != (candle.NativeClockDomain is null)
                || (candle.OpenTimeUtc is null) != (candle.CloseTimeUtc is null)
                || candle.NativeOpen is null && candle.OpenTimeUtc is null
                || candle.CloseTimeUtc <= candle.OpenTimeUtc || candle.CloseTimeUtc > record.AnnotatedAtUtc)
                throw new ArgumentException("Retain native candle identity/clock or a valid supplied UTC interval at the review cutoff.");
            if (candle.NativeOpen is { } nativeOpen) Text(nativeOpen);
            if (candle.NativeClockDomain is { } clock) Text(clock);
        }
    }

    private static T[] Prefix<T>(T[]? items, Func<T, DateTimeOffset> time, Func<T, string> id, DateTimeOffset cutoff) where T : class
    {
        if (items is null || items.Length > 1024 || items.Any(item => item is null))
            throw new ArgumentException("A bounded explicit source and record inventory is required.");
        var prefix = items.Where(item => time(item) <= cutoff).OrderBy(time).ThenBy(id, StringComparer.Ordinal).ToArray();
        foreach (var item in prefix)
        {
            Utc(time(item));
            Text(id(item));
        }
        if (prefix.Select(id).Distinct(StringComparer.Ordinal).Count() != prefix.Length)
            throw new ArgumentException("Visible source and record identifiers must be unique within each inventory.");
        return prefix;
    }

    private static void Utc(DateTimeOffset time)
    {
        if (time == default || time.Offset != TimeSpan.Zero) throw new ArgumentException("An explicit UTC timestamp is required.");
    }

    private static void Text(string? value) => NasdaqProspectivePreparationDraft.Text(value, required: true);
}
