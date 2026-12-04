using MoneyWay.Application.Research.Nasdaq;

namespace MoneyWay.Worker;

internal sealed record NasdaqProspectiveExitRequest(string Version, NasdaqProspectiveExitObservation[] Observations,
    NasdaqProspectiveExitAccountingInput? Accounting = null);

internal sealed record NasdaqProspectiveExitObservation(NasdaqProspectiveEntryCut Cut, NasdaqProspectiveQuoteBinding Quote,
    NasdaqEvidenceFile? Coverage = null, DateTimeOffset? CoverageAvailableByUtc = null);

internal sealed record NasdaqProspectiveExitAccountingInput(DateTimeOffset AvailableByUtc, NasdaqEvidenceFile Evidence);

internal sealed record NasdaqProspectiveExitCashEvidence(string EntryId, string ExitEvidenceSha256, DateTimeOffset AvailableByUtc,
    NasdaqDemoConversion? ExitConversion = null, NasdaqDemoFill? EntryFill = null, NasdaqDemoFill? ExitFill = null,
    NasdaqDemoCashFlows? CashFlows = null);

internal sealed record NasdaqProspectiveExecutableRange(string EntryId, string QuoteEvidenceSha256, long ThroughNativeQuoteTimeMs,
    DateTimeOffset FromEntryUtc, DateTimeOffset AvailableByUtc, NasdaqProtectionSource Source, string PriceSide,
    decimal Low, decimal High, string Method, NasdaqEvidenceFile SourceEvidence);

internal sealed record NasdaqExecutableSidePrefixEvidence(NasdaqProtectionSource Source, string PriceSide,
    DateTimeOffset FromEntryUtc, long ThroughNativeQuoteTimeMs, decimal Low, decimal High, int Gaps);

internal sealed record NasdaqProspectiveExitTrace(NasdaqProspectiveEntryCut Cut, string Status, string EvidenceSha256,
    long? NativeQuoteTimeMs = null, DateTimeOffset? EarliestQuoteUtc = null, DateTimeOffset? LatestQuoteUtc = null,
    DateTimeOffset? QualificationAvailableByUtc = null, decimal? ExecutableQuote = null, bool StopObserved = false,
    bool TargetObserved = false, string? CoverageSha256 = null);

internal sealed record NasdaqProspectiveExitResult(string Version, string Status, string? EntryId,
    NasdaqResearchTradeStatus? Outcome, decimal? InitialRiskPoints, decimal? FrozenOhlcGrossR,
    IReadOnlyList<NasdaqProspectiveExitTrace> Observations, DateTimeOffset? ModeledExitAtUtc = null,
    decimal? ModeledExitPrice = null, decimal? ModeledQuoteR = null, NasdaqDemoCostResult? Financial = null)
{
    public bool CanonicalReady => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public bool ExecutionReady => false;
    public bool IndependentDatasetQualified => false;
    public string StandardEvaluation => "NotEvaluated";
    public decimal? VerifiedNetR => Financial?.Outcome.NetR;
}

internal static class NasdaqProspectiveExit
{
    internal const string Version = "EXP-NQ-CAUSAL-PROSPECTIVE-EXIT-V1";
    internal const string CoverageMethod = "ReviewedCompleteExecutableSideEnvelope";

    internal static NasdaqProspectiveExitResult Evaluate(NasdaqProspectiveExitRequest request, NasdaqProspectiveEntryResult entries,
        NasdaqProspectiveEntryCut frontier, int hostBudgetMs,
        Func<NasdaqProspectiveEntryCut, NasdaqCausalPreparationResult?> clock,
        Func<NasdaqProspectiveQuoteBinding, DateTimeOffset, (Mt5CorrelatedExecutionInput? Input, string Status)> readQuote,
        Func<NasdaqEvidenceFile, NasdaqProspectiveExecutableRange?> readCoverage,
        Func<NasdaqEvidenceFile, NasdaqProspectiveExitCashEvidence?> readAccounting)
    {
        var traces = new List<NasdaqProspectiveExitTrace>();
        var reserved = entries.Attempts.SingleOrDefault(trace => trace.ModeledPosition is not null);
        if (request.Version != Version || reserved?.EntryId is not { } entryId ||
            reserved.ModeledPosition is not { Status: NasdaqResearchTradeStatus.Incomplete, EntryUtc: { } entryAt,
                EntryPrice: > 0, Stop: > 0, Target: > 0 } position ||
            reserved.Protection?.Execution?.Quote?.Source is not { } source || entries.ReservedAtUtc != entryAt)
            return new(Version, "SupportedReservedEntryRequired", reserved?.EntryId, null, null, null, []);

        var buy = position.Direction == M5FvgDirection.Bullish;
        var risk = Math.Abs(position.EntryPrice.Value - position.Stop.Value);
        NasdaqProspectiveExitResult Result(string status, NasdaqResearchTradeStatus outcome) =>
            new(Version, status, entryId, outcome, risk, position.GrossR, traces.ToArray());
        if (!Enum.IsDefined(position.Direction) || (buy
            ? position.Stop >= position.EntryPrice || position.Target <= position.EntryPrice
            : position.Stop <= position.EntryPrice || position.Target >= position.EntryPrice))
            return Result("ReservedBracketInvalid", NasdaqResearchTradeStatus.Unresolved);
        var stopObserved = false;
        var targetObserved = false;
        var observations = request.Observations.Where(item => item.Cut.AsOfUtc <= frontier.AsOfUtc)
            .Distinct().OrderBy(item => item.Cut.AsOfUtc).ThenBy(item => item.Quote.Evidence.Sha256, StringComparer.Ordinal)
            .ThenBy(item => item.Coverage?.Sha256, StringComparer.Ordinal);
        foreach (var group in observations.GroupBy(observation => observation.Cut.AsOfUtc))
        {
            var candidates = group.Select(Assess).ToArray();
            traces.AddRange(candidates.Select(item => item.Trace));
            stopObserved |= candidates.Any(item => item.Trace.StopObserved);
            targetObserved |= candidates.Any(item => item.Trace.TargetObserved);
            if ((stopObserved && targetObserved) || candidates.Any(item => item.Trace.Status == "BothThresholdsWithinCoveredPrefix"))
                return Result("StopTargetOrderingUnresolved", NasdaqResearchTradeStatus.Unresolved);

            var supported = candidates.Where(item => item.Trace.Status == "CoveredExecutableSideCrossing")
                .OrderBy(item => item.Trace.NativeQuoteTimeMs).ToArray();
            if (supported.Length == 0) continue;
            var selected = supported[0];
            if (supported.Skip(1).Any(item => item.Trace.NativeQuoteTimeMs == selected.Trace.NativeQuoteTimeMs &&
                item.Trace.ExecutableQuote != selected.Trace.ExecutableQuote))
                return Result("QuotePriceOrderingUnresolved", NasdaqResearchTradeStatus.Unresolved);
            var trace = selected.Trace;
            var modeled = NasdaqProspectiveQuoteBracket.ModelExit(position, group.Key, trace.ExecutableQuote!.Value, trace.StopObserved);
            var costs = reserved.Accounting is { } opening ? opening with { ExitQuote = selected.Input } : null;
            if (costs is not null && request.Accounting is { } account && account.AvailableByUtc.Offset == TimeSpan.Zero &&
                account.AvailableByUtc <= frontier.AsOfUtc && readAccounting(account.Evidence) is { } cash &&
                cash.EntryId == entryId && cash.ExitEvidenceSha256 == trace.EvidenceSha256 &&
                cash.AvailableByUtc == account.AvailableByUtc && cash.AvailableByUtc >= group.Key &&
                (cash.ExitConversion is null || cash.ExitConversion.Window.AvailableAtUtc <= cash.AvailableByUtc) &&
                (cash.EntryFill is null || cash.EntryFill.Window.AvailableAtUtc <= cash.AvailableByUtc) &&
                (cash.ExitFill is null || cash.ExitFill.Window.AvailableAtUtc <= cash.AvailableByUtc) &&
                (cash.CashFlows is null || cash.CashFlows.Window.AvailableAtUtc <= cash.AvailableByUtc))
                costs = costs with { ExitConversion = cash.ExitConversion, EntryFill = cash.EntryFill,
                    ExitFill = cash.ExitFill, CashFlows = cash.CashFlows };

            return Result("QuoteBasedModeledExit", modeled.Status) with
            {
                ModeledExitAtUtc = group.Key, ModeledExitPrice = modeled.ExitPrice, ModeledQuoteR = modeled.GrossR,
                Financial = NasdaqDemoExecutionCosts.EvaluateProspectiveQuote(modeled, frontier.AsOfUtc, costs)
            };
        }
        return Result(stopObserved || targetObserved ? "CrossingObservedBeforeOrderCanBeProven" : "InsufficientExitEvidenceAtCutoff",
            NasdaqResearchTradeStatus.Incomplete);

        (NasdaqProspectiveExitTrace Trace, Mt5CorrelatedExecutionInput? Input) Assess(NasdaqProspectiveExitObservation observation)
        {
            var cut = observation.Cut;
            var binding = observation.Quote;
            var trace = new NasdaqProspectiveExitTrace(cut, "ExitCutOrPositionMismatch", binding.Evidence.Sha256);
            if (cut.AsOfUtc.Offset != TimeSpan.Zero || cut.AsOfUtc <= entryAt || cut.Boundary.Sequence < reserved.Entry.Boundary.Sequence ||
                cut.Boundary.Sequence > frontier.Boundary.Sequence || binding.RealignmentId != position.RealignmentId)
                return (trace, null);
            var estimate = clock(cut);
            if (estimate is not { Status: "CausalClockAvailable", EstimatedOffsetSeconds: { } offset, EstimatedUncertaintyMs: { } radius } ||
                offset != reserved.ClockOffsetSeconds)
                return (trace with { Status = estimate?.Reason ?? "ExitClockUnavailableOrChanged" }, null);
            var (input, reason) = readQuote(binding, cut.AsOfUtc);
            if (input is null) return (trace with { Status = reason }, null);
            var observed = input.Evidence.At(cut.AsOfUtc, source.Provider, source.Symbol, input.Qualification);
            if (observed.Capture is not { } capture || observed.Input is not { } pair ||
                input.Qualification is not { } qualification || pair.Quote.Source != source)
                return (trace with { Status = observed.Reason }, null);
            if (capture.NativeQuoteTimeMs is <= 0 or > 253402300799999L)
                return (trace with { Status = "NativeQuoteTimestampInvalid" }, null);
            var nominal = DateTimeOffset.FromUnixTimeMilliseconds(capture.NativeQuoteTimeMs).AddSeconds(-offset);
            var earliest = nominal.AddMilliseconds(-(double)radius);
            var latest = nominal.AddMilliseconds((double)radius);
            if (earliest <= entryAt || latest > qualification.ObservationUpperUtc ||
                capture.ReceiptHostUtcCandidate.AddMilliseconds(hostBudgetMs) > qualification.CaptureAvailableByUtc)
                return (trace with { Status = "PostEntryQuoteObservationUnproven" }, null);

            var price = buy ? pair.Quote.Bid : pair.Quote.Ask;
            var contacts = NasdaqProspectiveQuoteBracket.Contacts(position, price, price);
            trace = trace with { Status = "ExecutableQuoteObservedWithUnresolvedCoverage", NativeQuoteTimeMs = capture.NativeQuoteTimeMs,
                EarliestQuoteUtc = earliest, LatestQuoteUtc = latest, QualificationAvailableByUtc = qualification.QualificationAvailableByUtc,
                ExecutableQuote = price, StopObserved = contacts.Stop, TargetObserved = contacts.Target };
            if (observation.Coverage is not { } pin ||
                observation.CoverageAvailableByUtc is not { Offset: var reviewOffset } available || reviewOffset != TimeSpan.Zero ||
                available > cut.AsOfUtc.AddMilliseconds(-hostBudgetMs) ||
                readCoverage(pin) is not { } range || range.EntryId != entryId || range.AvailableByUtc != available ||
                range.QuoteEvidenceSha256 != qualification.EvidenceSha256 || range.ThroughNativeQuoteTimeMs != capture.NativeQuoteTimeMs ||
                range.FromEntryUtc != entryAt || range.FromEntryUtc.Offset != TimeSpan.Zero || range.AvailableByUtc.Offset != TimeSpan.Zero ||
                range.AvailableByUtc < qualification.CaptureAvailableByUtc ||
                range.Source != source || range.PriceSide != (buy ? "Bid" : "Ask") || range.Method != CoverageMethod ||
                range.Low <= 0 || range.Low > price || range.High < price)
                return (trace, null);
            var covered = NasdaqProspectiveQuoteBracket.Contacts(position, range.Low, range.High);
            var status = covered.Stop && covered.Target ? "BothThresholdsWithinCoveredPrefix"
                : contacts.Stop || contacts.Target ? "CoveredExecutableSideCrossing"
                : covered.Stop || covered.Target ? "CrossingPriceUnavailable" : "NoThresholdInCoveredPrefix";
            return (trace with { Status = status, CoverageSha256 = pin.Sha256,
                StopObserved = covered.Stop, TargetObserved = covered.Target }, input);
        }
    }
}
