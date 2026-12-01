using System.Text.Json;
using MoneyWay.Application.Strategies.Nasdaq.ReplayInputs;

namespace MoneyWay.Application.Strategies.Nasdaq.MentorSessions;

public enum NasdaqReviewStage
{
    Preparation, H4Context, StructuralLiquidity, LiquidityTake, BranchApplicability,
    M5Trigger, ContinuationFvg, FvgQuality, M1Pullback, M1Realignment,
    StructuralStopLoss, TakeProfit, RiskExposure, SessionLifecycle
}

public enum NasdaqReviewDisposition
{
    Reviewed, Unresolved, Conflict, UnavailableMarketData, CleanAbsence
}

public enum NasdaqReviewRecordKind { Original, RetrospectiveAnnotation, Correction }

public sealed record NasdaqStandardReviewScope(
    string StrategyId, string StrategyVersion, string ProviderId, string Symbol, DateOnly TradingDay);

public sealed record NasdaqStandardReviewSource(string Id, string ProviderId, string Symbol,
    string Reference, DateTimeOffset RecordedAtUtc, string? Sha256 = null);

public sealed record NasdaqStandardReviewCandle(string SourceId, string Timeframe,
    string? NativeOpen = null, string? NativeClockDomain = null,
    DateTimeOffset? OpenTimeUtc = null, DateTimeOffset? CloseTimeUtc = null);

public sealed record NasdaqReviewPreparationReceipt(Guid RecordId, int Revision, string RevisionHash,
    DateTimeOffset ReceivedAtUtc, DateTimeOffset RegisteredAtUtc);

public sealed record NasdaqReviewDiagnosticLink(NasdaqCanonicalDiagnosticReference Reference, DateTimeOffset RecordedAtUtc);

public sealed record NasdaqStandardReviewRecord(string Id, NasdaqReviewStage Stage,
    NasdaqReviewRecordKind Kind, NasdaqReviewDisposition Disposition, string Reviewer,
    DateTimeOffset AnnotatedAtUtc, string[] SourceIds)
{
    public DateTimeOffset? OriginalObservedAtUtc { get; init; }
    public DateTimeOffset? EffectiveAtUtc { get; init; }
    public string? OriginalTime { get; init; }
    public string? OriginalClockDomain { get; init; }
    public string? SupersedesId { get; init; }
    public string? Reason { get; init; }
    public string[] DependsOn { get; init; } = [];
    public NasdaqStandardReviewCandle[] Candles { get; init; } = [];
    public NasdaqProspectivePreparationDraft? Preparation { get; init; }
    public NasdaqReviewPreparationReceipt? PreparationReceipt { get; init; }
    public NasdaqHumanH4PermittedDirection? Direction { get; init; }
    public NasdaqHumanH4ContextKind? H4Context { get; init; }
    public NasdaqStrategyPath? ReviewedPath { get; init; }
    public NasdaqHumanM5FvgQualityDecision? FvgQuality { get; init; }
    public NasdaqHumanM5TakeTriggerOrder? SameCandleOrder { get; init; }
    public bool? PullbackBeforeRealignmentAtSameClose { get; init; }
    public JsonElement? Details { get; init; }
}

public sealed record NasdaqStandardReviewRequest(string PackageId, NasdaqStandardReviewScope Scope,
    NasdaqStrategyPath? Path, DateTimeOffset AsOfUtc, NasdaqStandardReviewSource[] Sources,
    NasdaqStandardReviewRecord[] Records)
{
    public NasdaqReviewDiagnosticLink? DiagnosticLink { get; init; }
}

public sealed record NasdaqReviewDependency(NasdaqReviewStage Stage, string? RuleId, string Contract,
    string Status, IReadOnlyList<string> RecordIds, string? BlockingStage = null);

public sealed record NasdaqStandardReviewPackage(string PackageId, NasdaqStandardReviewScope Scope, NasdaqStrategyPath Path,
    DateTimeOffset AsOfUtc, DateTimeOffset PreparationStartUtc, DateTimeOffset TradingStartUtc, DateTimeOffset TradingEndUtc,
    IReadOnlyList<NasdaqStandardReviewSource> Sources, IReadOnlyList<NasdaqStandardReviewRecord> Records,
    NasdaqReviewDiagnosticLink? DiagnosticLink,
    IReadOnlyList<NasdaqCanonicalRuleDependency> Workflow,
    IReadOnlyList<NasdaqReviewDependency> Dependencies, NasdaqReviewDependency? FirstUnmetDependency)
{
    public string Schema => "moneyway.nasdaq-standard-review-package.v1";
    public string TimeZone => "America/Bogota";
    public string TemporalAdmission => "PendingTemporalAdmission";
    public bool SourceBytesVerified => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public bool BrokerExecutionPermitted => false;
    public string? StrategyVerdict => null;
}
