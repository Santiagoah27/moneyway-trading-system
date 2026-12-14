using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.PaperTrading;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Domain.PaperTrading;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqAuthorizedEntryPlan(Guid SessionId, Guid AccountId, DateOnly Date,
    NasdaqProspectiveEntryRequest Policy, NasdaqProspectiveEntryAttempt Terms, NasdaqProspectiveEntryCut EntryCut,
    string DecisionSha256, string FillRiskReviewReference, NasdaqEvidenceFile? Coverage = null);

internal sealed record NasdaqAuthorizedEntryResult(string Status, NasdaqResearchSimulationOutcome? Position = null,
    Guid? AuthorizationId = null, DateTimeOffset? AuthorizedAtUtc = null, string? TermsQuoteSha256 = null,
    string? EntryQuoteSha256 = null, string? FillRiskReviewSha256 = null, string? CoverageSha256 = null)
{
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public bool ExecutionReady => false;
}

internal sealed record NasdaqAuthorizedEntryTerms(string EventId, DateTimeOffset SignalAvailableAtUtc,
    DateTimeOffset AvailableAtUtc, PaperPublishedEntryTerms Bracket, string StopPivotId, string QuoteSha256);

/// <summary>One research attempt at an explicitly proposed cut, using an independently observed matching quote.</summary>
internal sealed class NasdaqAuthorizedProspectiveEntry(IPaperSessionJournal journal, PaperPreEntryRiskGate riskGate)
{
    internal const string Version = "EXP-NQ-AUTHORIZED-PROSPECTIVE-SIMULATED-ENTRY-V1";
    private const string DecisionKey = "authorized-prospective-entry:v1";
    private static readonly PaperAccountScope Scope = new(Version, "1.0.0", PaperEvidenceClass.ConditionalOhlc);
    private sealed record Decision(string PlanSha256, NasdaqAuthorizedEntryResult Result);

    internal static NasdaqAuthorizedEntryTerms? ObserveTerms(NasdaqProspectiveEntryRequest policy, NasdaqProspectiveEntryAttempt terms,
        NasdaqProspectiveEntryCut frontier, int hostBudgetMs,
        Func<NasdaqProspectiveEntryCut, NasdaqProspectiveQuoteBinding?, NasdaqCausalPreparationResult?> replay,
        Func<NasdaqProspectiveQuoteBinding, DateTimeOffset, (Mt5CorrelatedExecutionInput? Input, string Status)> readQuote)
    {
        if (policy.Version != Version || hostBudgetMs < 0 || terms.Entry.AsOfUtc > frontier.AsOfUtc) return null;
        var (trace, _) = NasdaqProspectiveEntry.Observe(policy, terms, frontier, hostBudgetMs, CheckedReplay(replay), readQuote);
        return trace.ModeledPosition is { StopPivotId: { } pivot } position && trace.EvidenceSha256 is { } quote &&
            trace.SignalAvailableByUtc is { } signal && trace.QualificationAvailableByUtc <= terms.Entry.AsOfUtc.AddMilliseconds(-hostBudgetMs)
            ? new(position.RealignmentId, signal, terms.Entry.AsOfUtc, Bracket(position), pivot, quote) : null;
    }

    internal async Task<NasdaqAuthorizedEntryResult> EvaluateAsync(NasdaqAuthorizedEntryPlan plan, NasdaqProspectiveEntryCut frontier,
        IReadOnlyList<NasdaqProspectiveEntryAttempt> entryObservations, ValidatedMt5ReceiptPrefix? entryPrefix,
        IReadOnlyList<Mt5LocalReceiptLabel> discoveries, int hostBudgetMs,
        Func<NasdaqProspectiveEntryCut, NasdaqProspectiveQuoteBinding?, NasdaqCausalPreparationResult?> replay,
        Func<NasdaqProspectiveQuoteBinding, DateTimeOffset, (Mt5CorrelatedExecutionInput? Input, string Status)> readQuote,
        Func<NasdaqEvidenceFile, NasdaqProspectiveExecutableRange?> readCoverage,
        CancellationToken token)
    {
        var cut = plan.EntryCut;
        var termsCut = plan.Terms.Entry;
        if (plan.Policy.Version != Version || plan.SessionId == Guid.Empty || plan.AccountId == Guid.Empty ||
            !Utc(frontier.AsOfUtc) || !Utc(cut.AsOfUtc) || !Utc(termsCut.AsOfUtc) ||
            !Utc(plan.Terms.Decision.AsOfUtc) || !Utc(plan.Policy.DeclaredAtUtc) || hostBudgetMs < 0 ||
            !NasdaqConditionalDemoPublication.IsSha256(plan.Policy.PolicyBasis.Sha256) ||
            plan.Policy.DeclaredAtUtc >= plan.Terms.Decision.AsOfUtc || plan.Terms.Decision.AsOfUtc >= termsCut.AsOfUtc ||
            termsCut.AsOfUtc >= cut.AsOfUtc || !InsideWindow(plan.Date, cut.AsOfUtc) ||
            !InsideWindow(plan.Date, plan.Terms.Decision.AsOfUtc))
            return new("ProspectiveEntryPlanInvalid");
        if (frontier.AsOfUtc < cut.AsOfUtc)
            return new("AwaitingProposedEntryCut");
        if (cut.Boundary.Sequence > frontier.Boundary.Sequence ||
            (cut.Boundary.Sequence == frontier.Boundary.Sequence && cut.Boundary != frontier.Boundary))
            return new("EntryCutDoesNotBelongToFrontier");

        var planSha = Hash(JsonSerializer.Serialize(plan));
        if (await journal.ReadAsync(plan.SessionId, DecisionKey, token) is { } existing)
            return Recover(existing, plan.AccountId, planSha);
        if (await journal.ReadAsync(plan.SessionId, SupervisedPaperSession.BindingKey, token) is not { } binding || binding.AccountId != plan.AccountId)
            return new("PaperSessionBindingMissing");

        var checkedReplay = CheckedReplay(replay);
        var result = await Assess();
        var row = new PaperSessionJournalEntry(plan.SessionId, DecisionKey, plan.AccountId,
            JsonSerializer.Serialize(new Decision(planSha, result)));
        if (row.PinJson.Length > 4096) return new("EntryDecisionExceedsJournalBound");
        if (await journal.AppendAsync(row, token) != PaperSessionJournalWrite.Recorded)
        {
            var durable = await journal.ReadAsync(plan.SessionId, DecisionKey, token);
            return durable is null ? new("EntryDecisionUnavailable") : Recover(durable, plan.AccountId, planSha);
        }
        return result;

        async Task<NasdaqAuthorizedEntryResult> Assess()
        {
            if (!Continuous(entryPrefix, plan.Terms.Decision, termsCut, cut, discoveries, hostBudgetMs))
                return new("EntryReceiptContinuityUnavailable");
            var visible = entryObservations.Where(observation => observation.Entry.AsOfUtc == cut.AsOfUtc &&
                observation.Quote.Qualification.QualificationAvailableByUtc <= cut.AsOfUtc.AddMilliseconds(-hostBudgetMs))
                .Distinct().Take(2).ToArray();
            if (visible.Length == 0) return new("SubsequentQuoteUnavailable");
            if (visible.Length > 1 || visible[0].Entry != cut || visible[0].Decision != plan.Terms.Decision ||
                visible[0].Quote.RealignmentId != plan.Terms.Quote.RealignmentId)
                return new("SubsequentQuoteConflict");

            var (terms, _) = NasdaqProspectiveEntry.Observe(plan.Policy, plan.Terms, termsCut, hostBudgetMs, checkedReplay, readQuote);
            if (terms.ModeledPosition is not { } proposed)
                return new(terms.Status);
            if (terms.QualificationAvailableByUtc > termsCut.AsOfUtc.AddMilliseconds(-hostBudgetMs))
                return new("ExecutionQualificationNotYetObservable");
            var (fill, quote) = NasdaqProspectiveEntry.Observe(plan.Policy, visible[0], cut, hostBudgetMs, checkedReplay, readQuote);
            if (fill.ModeledPosition is not { } position || quote?.Qualification is not { } qualification)
                return new(fill.Status);
            if (terms.EvidenceSha256 is not { } termsSha || fill.EvidenceSha256 is not { } fillSha || termsSha == fillSha ||
                terms.QuoteEarliestUtc is not { } termsEarliest || fill.QuoteEarliestUtc is not { } fillEarliest ||
                qualification.NativeQuoteTimeMs <= plan.Terms.Quote.Qualification.NativeQuoteTimeMs ||
                fillEarliest <= termsEarliest || terms.ClockOffsetSeconds != fill.ClockOffsetSeconds ||
                terms.Protection?.Execution?.Specification is not { } termsSpec ||
                fill.Protection?.Execution?.Specification is not { } fillSpec ||
                termsSpec.Source != fillSpec.Source || termsSpec.TickSize != fillSpec.TickSize ||
                termsSpec.PointSize != fillSpec.PointSize || termsSpec.StopsLevelPoints != fillSpec.StopsLevelPoints ||
                proposed.StopPivotId is not { } stopPivot || proposed.StopPivotId != position.StopPivotId ||
                proposed.Stop != position.Stop || proposed.Target != position.Target || proposed.Direction != position.Direction ||
                !proposed.TargetReferenceIds.SequenceEqual(position.TargetReferenceIds))
                return new("SubsequentQuoteOrBracketChanged");
            if (proposed.EntryPrice != position.EntryPrice)
                return new("QuotedPriceDiffersFromAuthorizedTerms");

            var proof = await riskGate.VerifyProspectiveEntryAsync(new(plan.SessionId, plan.AccountId, Scope, fillSpec.Source.Symbol.Value,
                plan.Policy.PolicyBasis.Sha256, position.RealignmentId, cut.AsOfUtc, Bracket(position), termsSha, termsCut.AsOfUtc, fillSha,
                stopPivot, qualification.QualificationAvailableByUtc, plan.DecisionSha256, plan.FillRiskReviewReference), token);
            if (proof is null) return new("PriorRiskOrFillReviewUnavailable");
            var capture = quote.Evidence.At(cut.AsOfUtc, fillSpec.Source.Provider, fillSpec.Source.Symbol, qualification).Capture;
            if (capture is null || proof.AuthorizedAtUtc < termsCut.AsOfUtc || proof.AuthorizedAtUtc >= fillEarliest ||
                capture.RequestHostUtcCandidate.AddMilliseconds(-hostBudgetMs) <= proof.AuthorizedAtUtc)
                return new("QuoteNotProvenAfterRiskAuthorization");
            var source = fillSpec.Source;
            var buy = position.Direction == M5FvgDirection.Bullish;
            var executable = buy ? capture.Bid : capture.Ask;
            if (plan.Coverage is not { } pin || fill.DecisionId is null || readCoverage(pin) is not { } range ||
                range.EntryId != fill.DecisionId || range.QuoteEvidenceSha256 != fillSha ||
                range.FromEntryUtc != plan.Terms.Decision.AsOfUtc || range.ThroughNativeQuoteTimeMs != capture.NativeQuoteTimeMs ||
                range.Source != source || range.PriceSide != (buy ? "Bid" : "Ask") ||
                range.Method != NasdaqProspectiveExit.CoverageMethod || !Utc(range.AvailableByUtc) ||
                range.AvailableByUtc < qualification.CaptureAvailableByUtc ||
                range.AvailableByUtc > cut.AsOfUtc.AddMilliseconds(-hostBudgetMs) ||
                range.Low <= 0 || range.Low > executable || range.High < executable)
                return new("PreEntryExecutablePathUnavailable");
            var contacts = NasdaqProspectiveQuoteBracket.Contacts(position, range.Low, range.High);
            if (contacts.Stop || contacts.Target) return new("BracketTouchedBeforeModeledEntry");
            return new("AuthorizedQuoteBasedModeledEntry", position, proof.AuthorizationId, proof.AuthorizedAtUtc,
                termsSha, fillSha, proof.ReviewSha256, pin.Sha256);
        }

    }

    private static PaperPublishedEntryTerms Bracket(NasdaqResearchSimulationOutcome position) =>
        new(position.Direction.ToString(), position.EntryPrice!.Value, position.Stop!.Value, position.Target!.Value);

    private static Func<NasdaqProspectiveEntryCut, NasdaqProspectiveQuoteBinding?, NasdaqCausalPreparationResult?> CheckedReplay(
        Func<NasdaqProspectiveEntryCut, NasdaqProspectiveQuoteBinding?, NasdaqCausalPreparationResult?> replay) =>
        (requested, quote) =>
            replay(requested, quote) is { DecisionUtc: var asOf, DecisionConsumer: { } decision } candidate &&
            asOf == requested.AsOfUtc && decision.AsOfUtc == asOf && decision.Boundary == requested.Boundary &&
            decision.Status == "ResearchDecisionEvaluated" ? candidate : null;

    private static bool Continuous(ValidatedMt5ReceiptPrefix? prefix, NasdaqProspectiveEntryCut signal,
        NasdaqProspectiveEntryCut terms, NasdaqProspectiveEntryCut entry, IReadOnlyList<Mt5LocalReceiptLabel> discoveries, int hostBudgetMs)
    {
        if (prefix?.Boundary != entry.Boundary || signal.Boundary.Sequence > terms.Boundary.Sequence ||
            terms.Boundary.Sequence > entry.Boundary.Sequence) return false;
        var records = prefix.Records.Where(row => row.Observation!.Metadata.Sequence >= signal.Boundary.Sequence).ToArray();
        if (records.Length == 0 || records[0].ActualSha256 != signal.Boundary.RecordSha256 ||
            records[0].Observation!.Metadata.Sequence != signal.Boundary.Sequence ||
            records.Any(row => !row.CompleteNativeSampleObserved ||
                row.Observation!.Metadata.RunId != records[0].Observation!.Metadata.RunId))
            return false;
        var labels = discoveries.Where(label => label.Sequence >= signal.Boundary.Sequence && label.Sequence <= entry.Boundary.Sequence)
            .Distinct().OrderBy(label => label.Sequence).ToArray();
        if (labels.Length != records.Length || labels.Zip(labels.Skip(1)).Any(pair =>
            pair.First.ObservedAtHostUtcCandidate > pair.Second.ObservedAtHostUtcCandidate)) return false;
        for (var index = 0; index < labels.Length; index++)
        {
            var label = labels[index];
            var record = records[index].Observation!;
            var availableBy = label.Sequence == signal.Boundary.Sequence ? signal.AsOfUtc :
                label.Sequence <= terms.Boundary.Sequence ? terms.AsOfUtc : entry.AsOfUtc;
            if (label.Sequence != record.Metadata.Sequence || label.Sha256 != record.RecordSha256 ||
                !Utc(label.ObservedAtHostUtcCandidate) || label.ObservedAtHostUtcCandidate > availableBy.AddMilliseconds(-hostBudgetMs) ||
                (label.Sequence == terms.Boundary.Sequence && label.Sha256 != terms.Boundary.RecordSha256))
                return false;
        }
        return labels.Any(label => label.Sequence == terms.Boundary.Sequence);
    }

    private static NasdaqAuthorizedEntryResult Recover(PaperSessionJournalEntry row, Guid accountId, string planSha) =>
        row.AccountId == accountId && JsonSerializer.Deserialize<Decision>(row.PinJson) is { } decision &&
        decision.PlanSha256 == planSha ? decision.Result : new("EntryDecisionConflict");

    private static bool InsideWindow(DateOnly date, DateTimeOffset utc)
    {
        var local = TimeZoneInfo.ConvertTime(utc, NasdaqSupervisedSessionPolicy.Zone);
        var time = TimeOnly.FromDateTime(local.DateTime);
        return DateOnly.FromDateTime(local.DateTime) == date &&
            time >= NasdaqTradingWindowAlignment.Opening && time < NasdaqTradingWindowAlignment.Closing;
    }

    private static bool Utc(DateTimeOffset value) => value != default && value.Offset == TimeSpan.Zero;
    private static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
