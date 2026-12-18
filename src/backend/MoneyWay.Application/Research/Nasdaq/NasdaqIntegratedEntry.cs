using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqEntryGeometry(M5FvgDirection Direction, decimal EntryReference, decimal Stop,
    decimal Target, decimal RiskPoints, decimal RewardPoints, decimal RewardToRisk);

public sealed record NasdaqIntegratedEntryReport(NasdaqDownstreamReport Downstream, DateTimeOffset AsOfUtc,
    string State, IReadOnlyList<string> Blockers, NasdaqDownstreamCut? Decision = null,
    NasdaqObservedCandle? Signal = null, M5StructuralStopObservation? Structure = null,
    M5StructuralPivot? ActiveStop = null, StructuralTargetEvaluation? ProposedTarget = null,
    IReadOnlyDictionary<string, string>? TargetContacts = null, NasdaqEntryGeometry? Geometry = null)
{
    public string ConfigurationId => $"{NasdaqIntegratedEntry.Id}/{Downstream.ConfigurationId}/" +
        $"{NasdaqConditionalH1TradeSimulation.StopProfile.Id}/{NasdaqActiveStructuralStop.CandidateId}/NearestConfirmedM5Swing/Untouched";
    public DateTimeOffset? SignalCloseUtc => Signal?.Candle.CloseTimeUtc;
    public DateTimeOffset? EvidenceAvailableUtc => Decision?.AsOfUtc;
    public NasdaqProtectionQuote? ExecutableQuote => null;
    public bool EntryAuthorized => false;
    public bool GrantsStrategicProgression => false;
    public bool CanonicalAdmissionPermitted => false;
}

public static class NasdaqIntegratedEntry
{
    public const string Id = "EXP-NQ-INTEGRATED-CAUSAL-ENTRY-STRUCTURAL-PROTECTION-V1";
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);

    // The caller supplies a bounded downstream replay. Never search later cuts for preferable geometry.
    public static NasdaqIntegratedEntryReport Evaluate(NasdaqDownstreamReport report, DateTimeOffset asOfUtc)
    {
        var day = report.Upstream.Day;
        var end = TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(NasdaqTradingWindowAlignment.Closing),
            NasdaqSupervisedSessionPolicy.Zone);
        if (asOfUtc.Offset != TimeSpan.Zero || report.Upstream.Steps[^1].AsOfUtc > asOfUtc ||
            report.Branches.Any(b => b.Cuts.Any(c => c.AsOfUtc > asOfUtc)))
            throw new ArgumentException("Supply the downstream prefix visible at the requested UTC cutoff.");
        var blockers = report.Source.Blockers.ToList();
        blockers.Add("VersionedTradingWindowCorrectionPending");
        blockers.Add("ExecutableQuoteUnavailable");
        NasdaqIntegratedEntryReport Wait(string reason) => new(report, asOfUtc, reason,
            blockers.Append(reason).Distinct().ToArray());
        if (asOfUtc >= end) return Wait("ExclusiveWindowEnd");
        if (report.Stop != "AsOfUtc") return Wait(report.Stop);
        if (!report.Source.DocumentaryReady || report.Branches.Count != 1) return Wait("TriggerArbitrationUnresolved");
        var branch = report.Branches.Single();
        if (branch.Trigger.Kind == M5ConfirmationKind.StructuralChange) blockers.Add(branch.TriggerValidity);
        if (branch.Cuts.LastOrDefault() is not { } last) return Wait("MissingConfirmationPrefix");
        if (last.State != "DocumentaryRealignment") return Wait(last.State);
        var decision = branch.FirstComplete!;
        if (decision.Scan is not { FirstRealignmentUtc: { } close } scan || decision.Continuation is null ||
            decision.TargetContact is not null || decision.OppositeTake is not null ||
            report.Source.Target is not { Status: "Tracking", Selected: { } objective } ||
            objective.SelectedAtUtc > decision.AsOfUtc || close > decision.AsOfUtc)
            return Wait("IncompleteDocumentarySequence");
        var attempts = scan.Attempts.Where(a => a.WindowEligible && a.ConfirmedAtUtc == close).ToArray();
        if (attempts.Length != 1 || attempts[0].Realignment is not { } signal ||
            attempts[0].StartUtc < decision.Continuation.Formation.FormationUtc ||
            attempts[0].ObservedAtUtc >= close) return Wait("RealignmentOrderUnresolved");

        var rows = branch.Cuts.TakeWhile(c => c.Sequence <= decision.Sequence).SelectMany(c => c.Evidence)
            .Where(r => r.Candle.CloseTimeUtc <= close).ToArray();
        var observed = rows.SingleOrDefault(r => r.Candle.Timeframe == M1 && r.Candle.CloseTimeUtc == close);
        if (observed is null || observed.Candle.Open != signal.Open || observed.Candle.Close != signal.Close ||
            observed.Candle.High != signal.High || observed.Candle.Low != signal.Low ||
            rows.Any(r => r.AvailableAtUtc > decision.AsOfUtc ||
            r.Candle.CloseTimeUtc > r.AvailableAtUtc)) return Wait("EntryEvidenceUnavailable");
        CandleSeries Series(Timeframe frame) => new(signal.ProviderId, signal.Symbol, frame,
            rows.Where(r => r.Candle.Timeframe == frame).OrderBy(r => r.Candle.OpenTimeUtc).Select(r => r.Candle));
        var five = Series(M5);
        var one = Series(M1);
        var direction = branch.Trigger.Direction;
        var stop = new EvaluateM5StructuralStopLossCandidateUseCase().Execute(five, signal, direction,
            NasdaqConditionalH1TradeSimulation.StopProfile, decision.Provenance);
        var pivot = NasdaqActiveStructuralStop.Select(stop, five);
        var target = NasdaqStructuralTakeProfitCandidate.Swings(stop, five, []);
        var contacts = target.Candidates.Where(c => target.SelectedIds.Contains(c.Id)).ToDictionary(c => c.Id,
            c => NasdaqActiveStructuralTarget.ObserveContact(five, one, c.Pivot!.ExtremeCloseUtc, close,
                c.Price!.Value, direction == M5FvgDirection.Bullish));
        var status = stop.SourceGaps.Count > 0 ? "MissingStructuralEvidence" :
            pivot is null || pivot.ConfirmedAtUtc > close ? "ActiveStructuralStopUnavailable" :
            target.TargetPrice is null || contacts.Count == 0 ? "StructuralTargetUnavailable" :
            contacts.Values.Any(s => s == "Unknown") ? "TargetContactUnknown" :
            contacts.Values.Any(s => s != "Untouched") ? "StructuralTargetConsumed" : "DocumentaryGeometry";
        NasdaqEntryGeometry? geometry = null;
        if (status == "DocumentaryGeometry")
        {
            geometry = Measure(direction, stop.CloseReference.Price, pivot!.Price, target.TargetPrice!.Value);
            if (geometry is null) status = "InvalidGeometry";
        }
        if (geometry is null) blockers.Add(status);
        return new(report, asOfUtc, status, blockers.Distinct().ToArray(), decision, observed, stop, pivot,
            target, contacts, geometry);
    }

    internal static NasdaqEntryGeometry? Measure(M5FvgDirection direction, decimal entry, decimal stop, decimal target)
    {
        var sign = direction == M5FvgDirection.Bullish ? 1 : -1;
        var risk = sign * (entry - stop);
        var reward = sign * (target - entry);
        return risk > 0 && reward > 0 ? new(direction, entry, stop, target, risk, reward, reward / risk) : null;
    }
}
