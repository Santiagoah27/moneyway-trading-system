using MoneyWay.Application.MarketData.Replay;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum NasdaqStructuralProtectionStatus { Valid, Invalidated, InvalidGeometry, EvidenceUnavailable }
public enum NasdaqProtectionFeasibilityStatus { NotAssessed, EvidenceUnavailable, Infeasible, FeasibleUnderObservedConstraints }

/// <summary>A provenance-backed interval supplied by the research caller for a quote or specification snapshot.</summary>
public sealed record NasdaqProtectionEvidenceWindow(DateTimeOffset ObservedAtUtc, DateTimeOffset AvailableAtUtc,
    DateTimeOffset ValidUntilUtc, string EvidenceId)
{
    internal bool IsUsableAt(DateTimeOffset asOfUtc) =>
        !string.IsNullOrWhiteSpace(EvidenceId) && ObservedAtUtc.Offset == TimeSpan.Zero &&
        AvailableAtUtc.Offset == TimeSpan.Zero && ValidUntilUtc.Offset == TimeSpan.Zero &&
        ObservedAtUtc <= AvailableAtUtc && AvailableAtUtc <= asOfUtc && asOfUtc < ValidUntilUtc;
}

public sealed record NasdaqProtectionSource(MarketDataProviderId Provider, MarketSymbol Symbol, string Server);

/// <summary>Bid and Ask from the same source snapshot. Neither price denotes an observed fill.</summary>
public sealed record NasdaqProtectionQuote(NasdaqProtectionSource Source, decimal Bid, decimal Ask,
    NasdaqProtectionEvidenceWindow Window);

public sealed record NasdaqProtectionSpecification(NasdaqProtectionSource Source, decimal TickSize,
    decimal PointSize, int StopsLevelPoints, NasdaqProtectionEvidenceWindow Window);

public sealed record NasdaqStructuralProtectionAssessment(NasdaqStructuralProtectionStatus Status, string Reason,
    M5StructuralStopObservation? Reference = null, M5StructuralPivot? Selected = null,
    Candle? InvalidatingClose = null, decimal? ModeledRiskPoints = null);

public sealed record NasdaqProtectionFeasibilityAssessment(NasdaqProtectionFeasibilityStatus Status, string Reason,
    decimal? QuotedEntry = null, decimal? StopTriggerSide = null, decimal? RequiredStopDistance = null,
    decimal? DistanceFromTriggerSide = null, decimal? QuotedRiskPoints = null,
    NasdaqProtectionQuote? Quote = null, NasdaqProtectionSpecification? Specification = null);

public sealed record NasdaqExecutableStructuralProtectionResult(DateTimeOffset AsOfUtc,
    NasdaqStructuralProtectionAssessment Structure, NasdaqProtectionFeasibilityAssessment Execution)
{
    public string CandidateId => NasdaqExecutableStructuralProtection.CandidateId;
    public bool IndependentDatasetQualified => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

/// <summary>Opt-in research assessment. It does not create a fill, reserve a session attempt or produce a canonical verdict.</summary>
public static class NasdaqExecutableStructuralProtection
{
    public const string CandidateId = "EXP-NQ-EXECUTABLE-STRUCTURAL-PROTECTION-V1";
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);
    private static readonly TimeSpan FiveMinutes = TimeSpan.FromMinutes(5);
    private static readonly NasdaqProtectionSource Source = new(new("oanda-global-markets-mt5-demo"), new("US100"), "OANDA_Global-Demo-1");

    public static NasdaqExecutableStructuralProtectionResult Evaluate(CanonicalMultiTimeframeReplayFrame signalFrame,
        DateTimeOffset signalCloseUtc, M5FvgDirection direction, M5StructuralPivotProfile profile, string provenance,
        decimal modeledEntry, NasdaqProtectionQuote? quote = null, NasdaqProtectionSpecification? specification = null,
        CanonicalMultiTimeframeReplayFrame? assessmentFrame = null, Mt5CorrelatedExecutionInput? correlatedExecution = null)
    {
        ArgumentNullException.ThrowIfNull(signalFrame);
        if (correlatedExecution is not null && (quote is not null || specification is not null))
            throw new ArgumentException("Use one execution evidence source per assessment.", nameof(correlatedExecution));
        assessmentFrame ??= signalFrame;
        var structure = AssessStructure(signalFrame, assessmentFrame, signalCloseUtc, direction, profile, provenance, modeledEntry);
        if (structure.Status != NasdaqStructuralProtectionStatus.Valid)
            return new(assessmentFrame.AsOfUtc, structure, new(NasdaqProtectionFeasibilityStatus.NotAssessed, "StructuralProtectionUnavailable"));
        var buy = direction == M5FvgDirection.Bullish;
        var stop = structure.Selected!.Price;
        var execution = correlatedExecution is null
            ? AssessExecution(assessmentFrame.AsOfUtc, buy, stop, modeledEntry, quote, specification)
            : correlatedExecution.Assess(assessmentFrame.AsOfUtc, assessmentFrame.ProviderId, assessmentFrame.Symbol, buy, stop, modeledEntry);
        return new(assessmentFrame.AsOfUtc, structure, execution);
    }

    private static NasdaqStructuralProtectionAssessment AssessStructure(CanonicalMultiTimeframeReplayFrame signalFrame,
        CanonicalMultiTimeframeReplayFrame assessmentFrame, DateTimeOffset signalCloseUtc, M5FvgDirection direction,
        M5StructuralPivotProfile profile, string provenance, decimal modeledEntry)
    {
        if (signalFrame.ProviderId != Source.Provider || signalFrame.Symbol != Source.Symbol ||
            assessmentFrame.ProviderId != Source.Provider || assessmentFrame.Symbol != Source.Symbol)
            return new(NasdaqStructuralProtectionStatus.EvidenceUnavailable, "UnsupportedReplayIdentity");
        if (signalFrame.AsOfUtc != signalCloseUtc || assessmentFrame.AsOfUtc < signalCloseUtc)
            return new(NasdaqStructuralProtectionStatus.EvidenceUnavailable, "SignalVisibilityBoundaryUnavailable");
        if (!signalFrame.FramesByTimeframe.TryGetValue(M1, out var m1) ||
            m1.AvailableCandles.SingleOrDefault(c => c.CloseTimeUtc == signalCloseUtc) is not { } signal ||
            !signalFrame.FramesByTimeframe.TryGetValue(M5, out var m5) ||
            !assessmentFrame.FramesByTimeframe.TryGetValue(M5, out var assessmentM5))
            return new(NasdaqStructuralProtectionStatus.EvidenceUnavailable, "SignalOrM5CoverageUnavailable");

        var series = new CandleSeries(signalFrame.ProviderId, signalFrame.Symbol, M5, m5.AvailableCandles);
        var reference = new EvaluateM5StructuralStopLossCandidateUseCase().Execute(series, signal, direction, profile, provenance);
        var buy = direction == M5FvgDirection.Bullish;
        var selected = NasdaqActiveStructuralStop.Select(reference, series);
        if (selected is null)
        {
            var baseline = reference.Selected?.Pivot;
            var breach = baseline is null ? null : NasdaqActiveStructuralStop.FirstAdverseClose(
                m5.AvailableCandles, baseline, buy);
            if (breach is not null)
                return new(NasdaqStructuralProtectionStatus.Invalidated, "FrozenPivotBreachedWithoutEligibleReplacement", reference,
                    InvalidatingClose: breach);
            return reference.Outcome == M5StructuralStopOutcome.ReferenceNotProtective
                ? new(NasdaqStructuralProtectionStatus.InvalidGeometry, reference.ReasonCode, reference)
                : new(NasdaqStructuralProtectionStatus.EvidenceUnavailable, "ActiveProtectiveStopUnavailable", reference);
        }

        var postSignal = assessmentM5.AvailableCandles.Where(c => c.CloseTimeUtc > signalCloseUtc).ToArray();
        var adverseClose = NasdaqActiveStructuralStop.FirstAdverseClose(postSignal, selected, buy);
        if (adverseClose is not null)
            return new(NasdaqStructuralProtectionStatus.Invalidated, "SelectedPivotBreachedBeforeAssessment",
                reference, selected, adverseClose);

        // Selection is anchored at the signal. Later closed M5 candles may invalidate it, never replace it.
        if (!HasContinuousStopCoverage(m5.AvailableCandles[^1].CloseTimeUtc, assessmentFrame.AsOfUtc, postSignal))
            return new(NasdaqStructuralProtectionStatus.EvidenceUnavailable, "PostSignalM5CoverageGap", reference, selected);

        if (modeledEntry <= 0m || selected.Price <= 0m || (buy ? modeledEntry <= selected.Price : modeledEntry >= selected.Price))
            return new(NasdaqStructuralProtectionStatus.InvalidGeometry, "ModeledEntryNotOnProtectiveSide", reference, selected);
        return new(NasdaqStructuralProtectionStatus.Valid, "ActiveStructuralProtection", reference,
            selected, ModeledRiskPoints: Math.Abs(modeledEntry - selected.Price));
    }

    internal static bool HasContinuousStopCoverage(DateTimeOffset priorClose, DateTimeOffset asOfUtc, IEnumerable<Candle> subsequent)
    {
        foreach (var candle in subsequent)
        {
            if (candle.OpenTimeUtc != priorClose || candle.CloseTimeUtc - candle.OpenTimeUtc != FiveMinutes)
                return false;
            priorClose = candle.CloseTimeUtc;
        }
        return asOfUtc - priorClose < FiveMinutes;
    }

    internal static NasdaqProtectionFeasibilityAssessment AssessExecution(DateTimeOffset asOfUtc, bool buy,
        decimal stop, decimal modeledEntry, NasdaqProtectionQuote? quote, NasdaqProtectionSpecification? specification)
    {
        if (quote is null || specification is null)
            return new(NasdaqProtectionFeasibilityStatus.EvidenceUnavailable, "QuoteOrSpecificationMissing");
        if (quote.Source != Source || specification.Source != Source)
            return new(NasdaqProtectionFeasibilityStatus.EvidenceUnavailable, "ExecutionSourceMismatch");
        if (quote.Window?.IsUsableAt(asOfUtc) != true || specification.Window?.IsUsableAt(asOfUtc) != true)
            return new(NasdaqProtectionFeasibilityStatus.EvidenceUnavailable, "ExecutionEvidenceOutsideObservableValidity");
        if (quote.Bid <= 0m || quote.Ask < quote.Bid || specification.TickSize <= 0m || specification.PointSize <= 0m ||
            specification.StopsLevelPoints < 0 || specification.PointSize > decimal.MaxValue / Math.Max(1, specification.StopsLevelPoints))
            return new(NasdaqProtectionFeasibilityStatus.EvidenceUnavailable, "MalformedQuoteOrSpecification");
        if (quote.Bid % specification.TickSize != 0m || quote.Ask % specification.TickSize != 0m)
            return new(NasdaqProtectionFeasibilityStatus.EvidenceUnavailable, "QuoteOffTickGrid");

        var entry = buy ? quote.Ask : quote.Bid;
        var triggerSide = buy ? quote.Bid : quote.Ask;
        var required = specification.StopsLevelPoints * specification.PointSize;
        var distance = buy ? triggerSide - stop : stop - triggerSide;
        var risk = buy ? entry - stop : stop - entry;
        if (modeledEntry % specification.TickSize != 0m || stop % specification.TickSize != 0m)
            return Result(NasdaqProtectionFeasibilityStatus.Infeasible, "ModeledEntryOrStopOffTickGrid");
        if (distance <= 0m)
            return Result(NasdaqProtectionFeasibilityStatus.Infeasible, "StopAtOrBeyondTriggerQuote");
        if (distance < required)
            return Result(NasdaqProtectionFeasibilityStatus.Infeasible, "MinimumStopDistanceNotMet");
        return Result(NasdaqProtectionFeasibilityStatus.FeasibleUnderObservedConstraints, "ProtectionMeetsObservedQuoteAndGrid");

        NasdaqProtectionFeasibilityAssessment Result(NasdaqProtectionFeasibilityStatus status, string reason) =>
            new(status, reason, entry, triggerSide, required, distance, risk, quote, specification);
    }
}
