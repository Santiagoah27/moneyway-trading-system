using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

// Research E only. Project the frozen signal and protection predicates without a session objective.
// Shared paths stay documentary. Only originally unique candidates may reach the session reservation.
public static class NasdaqObjectiveControl
{
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);

    public static NasdaqIntegratedEntryReport Evaluate(NasdaqDownstreamReport report, DateTimeOffset asOfUtc)
    {
        var day = report.Upstream.Day;
        var end = TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(NasdaqTradingWindowAlignment.Closing),
            NasdaqSupervisedSessionPolicy.Zone);
        if (asOfUtc.Offset != TimeSpan.Zero || report.Upstream.Steps[^1].AsOfUtc > asOfUtc ||
            report.Branches.Any(b => b.Cuts.Any(c => c.AsOfUtc > asOfUtc)))
            throw new ArgumentException("Supply the downstream prefix visible at the requested UTC cutoff.");
        var blockers = report.Source.Blockers.Append("DiagnosticObjectiveOnly").ToList();
        blockers.Add("VersionedTradingWindowCorrectionPending");
        blockers.Add("ExecutableQuoteUnavailable");
        NasdaqIntegratedEntryReport Wait(string reason) => new(report, asOfUtc, reason,
            blockers.Append(reason).Distinct().ToArray());
        if (asOfUtc >= end) return Wait("ExclusiveWindowEnd");
        if (report.Stop != "AsOfUtc") return Wait(report.Stop);
        if (report.Source.Target?.Selected != null || report.Branches.Count != 1) return Wait("InvalidControl");
        var branch = report.Branches.Single();
        if (branch.Trigger.Kind == M5ConfirmationKind.StructuralChange) blockers.Add(branch.TriggerValidity);
        if (branch.Cuts.LastOrDefault() is not { } last) return Wait("MissingConfirmationPrefix");
        if (last.State != "TargetNotEstablished") return Wait(last.State);
        var decision = last;
        if (decision.Scan is not { FirstRealignmentUtc: { } close } scan || decision.Continuation is null ||
            decision.TargetContact is not null || decision.OppositeTake is not null ||
            close > decision.AsOfUtc)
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
            geometry = NasdaqIntegratedEntry.Measure(direction, stop.CloseReference.Price, pivot!.Price, target.TargetPrice!.Value);
            if (geometry is null) status = "InvalidGeometry";
        }
        if (geometry is null) blockers.Add(status);
        return new(report, asOfUtc, status, blockers.Distinct().ToArray(), decision, observed, stop, pivot,
            target, contacts, geometry);
    }

}
