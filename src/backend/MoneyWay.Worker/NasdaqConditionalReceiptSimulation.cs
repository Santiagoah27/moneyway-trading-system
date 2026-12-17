using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Strategies.Nasdaq.Liquidity;
using MoneyWay.Domain.MarketData;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqConditionalReceiptSimulationRequest(string Version, DateOnly Date,
    Mt5ReceiptPrefixBoundary Anchor, Mt5ReceiptPrefixBoundary Boundary, DateTimeOffset ObservedThroughHostUtcCandidate,
    NasdaqProspectiveEntryCut Preparation, NasdaqConditionalClosurePolicy Closure);

internal sealed record NasdaqConditionalReceiptSimulationLane(NasdaqProspectiveLifecycleLane Lifecycle,
    NasdaqConditionalTradeSimulationV2Result? Simulation, DateTimeOffset? OutcomeObservedByHostUtcCandidate);

internal sealed record NasdaqConditionalReceiptSimulationReport(DateTimeOffset ObservedThroughHostUtcCandidate,
    NasdaqProspectiveEntryCut Preparation, string? PrefixManifestSha256, string? Blocker,
    NasdaqConditionalClosureTrace? Closure, IReadOnlyList<NasdaqProspectiveDecisionCandle> Evidence,
    IReadOnlyList<NasdaqConditionalReceiptSimulationLane> Lanes)
{
    public string CandidateId => NasdaqConditionalReceiptSimulation.Version;
    public string PriceBasis => "HypotheticalModeledOHLC";
    public bool AuthenticatedTemporalAvailability => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool ExecutionReady => false;
    public bool OperationalSignal => false;
}

internal sealed record NasdaqConditionalReceiptProjection(NasdaqConditionalClosureAdmission Admission,
    IReadOnlyList<CandleSeries> Streams, IReadOnlyDictionary<long, Mt5LocalReceiptLabel> Discoveries,
    DateTimeOffset EntryEnd);

internal static class NasdaqConditionalReceiptSimulation
{
    internal const string Version = "EXP-NQ-END-TO-END-CONDITIONAL-RESEARCH-SIMULATION-V1";
    internal const string View = "conditional-receipt-simulation";

    internal static NasdaqConditionalReceiptSimulationReport Evaluate(NasdaqConditionalReceiptSimulationRequest request,
        Mt5ReceiptCutReport cut, IReadOnlyList<Mt5LocalReceiptLabel> journal, DateOnly date, Mt5ReceiptBatch batch,
        IReadOnlyList<Mt5ExecutionCapture> quotes,
        IReadOnlyDictionary<string, NasdaqConditionalReceiptSimulationLane>? previous = null)
    {
        var report = Project(request, cut, journal, date, batch, quotes, out var projection);
        if (projection is null) return report;
        return report with
        {
            Lanes = Simulate(date, request.ObservedThroughHostUtcCandidate, request.Preparation.AsOfUtc, projection.EntryEnd,
                projection.Admission, projection.Streams, report.Evidence, projection.Discoveries, previous)
        };
    }

    internal static NasdaqConditionalReceiptSimulationReport Project(NasdaqConditionalReceiptSimulationRequest request,
        Mt5ReceiptCutReport cut, IReadOnlyList<Mt5LocalReceiptLabel> journal, DateOnly date, Mt5ReceiptBatch batch,
        IReadOnlyList<Mt5ExecutionCapture> quotes, out NasdaqConditionalReceiptProjection? projection)
    {
        projection = null;
        var at = request.ObservedThroughHostUtcCandidate;
        var effective = request.Preparation.AsOfUtc;
        NasdaqConditionalClosureTrace? closure = null;
        NasdaqConditionalReceiptSimulationReport Report(string? blocker, NasdaqProspectiveDecisionCandle[]? evidence = null,
            NasdaqConditionalReceiptSimulationLane[]? lanes = null) =>
            new(at, request.Preparation, cut.PrefixManifestSha256, blocker, closure, evidence ?? [], lanes ?? []);

        if (request.Version != Version || request.Date != date || cut.ExpectedSource != Mt5ReceiptCutDiagnostic.SupportedSource ||
            cut.Anchor != request.Anchor || cut.Boundary != request.Boundary || at.Offset != TimeSpan.Zero ||
            at == default || cut.CutLocalReceiptClockLabel != at ||
            NasdaqMt5ReceiptResearch.ScopeBlockers(cut, journal, date).Count != 0 ||
            NasdaqProspectiveShadowResearch.HasProtectedHistory(cut, date))
            return Report("VerifiedDevelopmentReceiptFrontierRequired");
        if (NasdaqConditionalProviderClosure.Declare(request.Closure, date) is not { } declared)
            return Report("InvalidConditionalProviderClosurePolicy");
        closure = declared;
        var provider = new MarketDataProviderId("oanda-global-markets-mt5-demo");
        var symbol = new MarketSymbol("US100");
        var h1 = NasdaqEvidenceCoverage.Timeframes["H1"];
        var sessions = new NasdaqSessionLiquidityCalculator().CalculateExplicitSessions(new(provider, symbol, h1, []), date, at);
        var nominal = sessions[1].EndUtc;
        var opening = nominal.AddMinutes(30);
        var end = nominal.AddHours(3.5);
        var labels = journal.Where(row => row.Sequence > request.Anchor.Sequence && row.Sequence <= cut.Boundary.Sequence).ToArray();
        if (!labels.Select(row => row.Sequence).SequenceEqual(labels.Select(row => row.Sequence).Distinct().Order()) ||
            labels.Zip(labels.Skip(1)).Any(pair => pair.First.ObservedAtHostUtcCandidate > pair.Second.ObservedAtHostUtcCandidate) ||
            labels.Any(row => row.ObservedAtHostUtcCandidate.Offset != TimeSpan.Zero || row.ObservedAtHostUtcCandidate > at))
            return Report("ReceiptDiscoveryOrderInvalid");
        var firstPreparation = labels.FirstOrDefault(row => row.ObservedAtHostUtcCandidate >= nominal);
        if (firstPreparation is null || firstPreparation.ObservedAtHostUtcCandidate != effective || effective >= opening ||
            request.Preparation.Boundary != new Mt5ReceiptPrefixBoundary(firstPreparation.Sequence, firstPreparation.Sha256))
            return Report("ActualPreparationDiscoveryRequired");
        var discoveries = labels.ToDictionary(row => row.Sequence);
        if (NasdaqConditionalProviderClosure.EvidenceBlock(closure, at, 0, cut, discoveries, [], quotes, batch) is { } conflict)
            return Report(conflict);

        var hypothesis = new NasdaqTemporalHypothesis(Version, closure.NativeMinusUtcSeconds,
            sessions[0].StartUtc, at, closure.ProvenanceSha256, closure.CoverageAssumption);
        var windows = new NasdaqTemporalComparisonWindow[]
        {
            new("Preparation", "H1", sessions[0].StartUtc, nominal),
            new("LondonAndLater", "M5", sessions[1].StartUtc, at),
            new("LondonAndLater", "M1", sessions[1].StartUtc, at)
        };
        // Anchor interruptions to observed receipts, not to retrospective frame-wide flags.
        // Old bars already discovered before an interruption remain available at their original cut.
        var interruptionSequences = cut.Notices.Where(notice => notice.Reason is
            "acquisition_interrupted_or_connection_unconfirmed" or "collector_run_changed").Select(notice => notice.Sequence).ToHashSet();
        var interruptions = labels.Zip(labels.Skip(1)).Where(pair => interruptionSequences.Contains(pair.Second.Sequence) &&
            pair.Second.ObservedAtHostUtcCandidate > effective).Select(pair =>
                (Previous: pair.First.ObservedAtHostUtcCandidate, Observed: pair.Second.ObservedAtHostUtcCandidate)).ToArray();
        var evidence = new List<NasdaqProspectiveDecisionCandle>();
        var streams = new List<CandleSeries>();
        foreach (var rule in NasdaqTemporalInterpretationComparator.Project(hypothesis, cut, windows, at).Rules)
        {
            var frame = NasdaqEvidenceCoverage.Timeframes[rule.Window.Timeframe];
            var bound = frame == h1 ? effective : at;
            var candles = new List<Candle>();
            foreach (var bar in rule.Members.Where(item => item.ObservedByHostUtcCandidate <= bound))
            {
                if (!discoveries.TryGetValue(bar.Receipt.Sequence, out var label) ||
                    label.Sha256 != bar.Receipt.RecordSha256 || label.ObservedAtHostUtcCandidate != bar.ObservedByHostUtcCandidate)
                    return Report("ReceiptDiscoveryBindingInvalid");
                if (!bar.ClosedAndVisible || bar.Values.ExactOhlc() is not { } prices ||
                    bar.Receipt.ProbeSha256 is null || frame == h1 && bar.ModeledClose > nominal) continue;
                if (frame != h1 && interruptions.Any(gap => bar.ObservedByHostUtcCandidate >= gap.Observed &&
                    bar.ModeledOpen < gap.Observed && bar.ModeledClose > gap.Previous)) continue;
                if (candles.Count > 0 && candles[^1].CloseTimeUtc > bar.ModeledOpen)
                    return Report("OverlappingModeledBars");
                candles.Add(new(provider, symbol, frame, bar.ModeledOpen, bar.ModeledClose,
                    prices.Open, prices.High, prices.Low, prices.Close, null));
                evidence.Add(new(rule.Window.Timeframe, bar.NativeOpen, bar.ModeledClose, bar.ModeledOpen, bar.ModeledClose,
                    label.ObservedAtHostUtcCandidate, label.Sequence, label.Sha256, bar.Receipt.ProbeSha256));
            }
            streams.Add(new(provider, symbol, frame, candles));
        }
        var hours = streams.Single(stream => stream.Timeframe == h1);
        var inventory = NasdaqConditionalProviderClosure.Inventory(closure, hours, date, effective, nominal, new HashSet<DateTimeOffset>());
        closure = closure with { Slots = inventory.Inventory.Slots };
        if (inventory.Inventory.Sessions.Any(session => !session.IsComplete))
            return Report("ConditionalClosureRequiredH1InventoryUnavailable", evidence.ToArray());
        projection = new(inventory, streams, discoveries, end);
        return Report(null, evidence.ToArray());
    }

    internal static NasdaqConditionalReceiptSimulationLane[] Simulate(DateOnly date, DateTimeOffset frontier, DateTimeOffset effective,
        DateTimeOffset entryEnd, NasdaqConditionalClosureAdmission closure, IReadOnlyList<CandleSeries> streams,
        IReadOnlyList<NasdaqProspectiveDecisionCandle> evidence, IReadOnlyDictionary<long, Mt5LocalReceiptLabel> discoveries,
        IReadOnlyDictionary<string, NasdaqConditionalReceiptSimulationLane>? previous = null)
    {
        var decisionCut = frontier < entryEnd ? frontier : entryEnd;
        var decisionEvidence = evidence.Where(item => item.AvailableBy <= decisionCut).ToArray();
        var usable = decisionEvidence.Select(item => (item.Timeframe, item.NominalClose)).ToHashSet();
        var decisionStreams = streams.Select(stream =>
        {
            var frame = NasdaqEvidenceCoverage.Timeframes.Single(pair => pair.Value == stream.Timeframe).Key;
            return new CandleSeries(stream.ProviderId, stream.Symbol, stream.Timeframe,
                stream.Candles.Where(candle => usable.Contains((frame, candle.CloseTimeUtc))));
        }).ToArray();
        var reviewed = NasdaqProspectiveLifecycleResearch.Evaluate(decisionCut, date, effective,
            closure.Trace.ProvenanceSha256, closure.Trace.NativeMinusUtcSeconds, 0, decisionStreams, decisionEvidence, discoveries, closure);
        var minutes = evidence.Where(item => item.Timeframe == "M1").ToDictionary(item => item.NominalClose);
        return reviewed.Lanes.Select(EvaluateLane).ToArray();

        NasdaqConditionalReceiptSimulationLane EvaluateLane(NasdaqProspectiveLifecycleLane lane)
        {
            var prior = previous?.GetValueOrDefault(lane.CandidateId);
            if (prior?.Simulation is { ReservedAtUtc: not null, Outcome: { } carried } reserved)
            {
                if (carried.Status != NasdaqResearchTradeStatus.Incomplete)
                    return prior with { Lifecycle = lane };
                if (carried.EntryUtc.HasValue)
                {
                    var closed = NasdaqResearchTradeSimulation.ReadClosedMinutes(Frame("M1", streams), frontier);
                    var outcome = NasdaqResearchTradeSimulation.ResolveOutcome(carried, frontier, closed);
                    return new(lane, reserved with { Outcome = outcome }, ObservedBy(outcome, prior.OutcomeObservedByHostUtcCandidate ?? frontier));
                }
            }
            var signal = lane.Steps.SingleOrDefault(step => step.NominalTransition.Reason == "FirstEligibleRealignmentObserved");
            if (signal is null || lane.NominalProjection is null)
                return prior is null ? new(lane, null, null) : prior with { Lifecycle = lane };
            var request = new NasdaqConditionalLifecycleRequest(date, frontier,
                Frame("H1", decisionStreams), Frame("M5", decisionStreams), Frame("M1", streams), lane.NominalProjection.SourceProvenance);
            var result = NasdaqConditionalH1TradeSimulationV2.Evaluate(request,
                input => (NasdaqConditionalLifecycleProjectionV2)new NasdaqConditionalH1LifecycleProjector().Project(
                    input with { M1 = Frame("M1", decisionStreams) }, true,
                    lane.CandidateId == NasdaqConditionalH1LifecycleProjectorV3.CandidateId,
                    closure.Trace.NativeMinusUtcSeconds, closure.Inventory),
                closure.Inventory, time => time == signal.NominalTransition.AtUtc, EntryBlock);
            if (prior?.Simulation is { ReservedAtUtc: not null } previousAttempt &&
                (previousAttempt.ReservedAtUtc != result.ReservedAtUtc ||
                 previousAttempt.Outcome?.RealignmentId != result.Outcome?.RealignmentId))
                return prior with { Lifecycle = lane };
            return new(lane, result, ObservedBy(result.Outcome, signal.PrefixAvailableByUtc));

            string? EntryBlock(DateTimeOffset _, DateTimeOffset entryAt)
            {
                if (signal.PrefixAvailableByUtc >= entryAt)
                    return "SignalReceiptNotObservableBeforeModeledEntry";
                if (decisionEvidence.Any(bar => bar.NominalClose < entryAt && bar.AvailableBy >= entryAt))
                    return "PreEntryPrefixNotObservableBeforeModeledEntry";
                if (minutes.TryGetValue(entryAt.AddMinutes(1), out var entryEvidence) && entryEvidence.AvailableBy <= frontier &&
                    decisionEvidence.Any(bar => bar.NominalClose <= entryAt && bar.AvailableBy >= entryEvidence.AvailableBy))
                    return "PreEntryPrefixRecoveredAfterEntryObservation";
                return null;
            }
        }

        DateTimeOffset? ObservedBy(NasdaqResearchSimulationOutcome? outcome, DateTimeOffset earliest) =>
            outcome?.EntryUtc is { } entry && (outcome.ExitEvidenceCloseUtc ?? outcome.EntryEvidenceCloseUtc) is { } last &&
            outcome.Status != NasdaqResearchTradeStatus.Incomplete
                ? minutes.Values.Where(bar => bar.NominalClose > entry && bar.NominalClose <= last)
                    .Select(bar => bar.AvailableBy).Append(earliest).Max()
                : outcome is null ? null : frontier;

        static CandleSeries Frame(string name, IReadOnlyList<CandleSeries> source) =>
            source.Single(series => series.Timeframe == NasdaqEvidenceCoverage.Timeframes[name]);
    }
}
