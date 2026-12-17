using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqDownstreamCut(long Sequence, DateTimeOffset AsOfUtc, string Provenance,
    string State, IReadOnlyList<NasdaqObservedCandle> Evidence, IReadOnlyList<M5SequenceFvgDiagnostic> Diagnostics,
    M5SequenceZone? Origin, M5SequenceZone? Continuation, M1RealignmentScan? Scan, NasdaqObservedCandle? TargetContact,
    NasdaqObservedCandle? OppositeTake);

public sealed record NasdaqDownstreamBranch(NasdaqConfirmationEvent MarketEvent, M5SequenceConfirmation Trigger,
    IReadOnlyList<NasdaqDownstreamCut> Cuts)
{
    public NasdaqDownstreamCut? FirstComplete => Cuts.FirstOrDefault(c => c.State == "DocumentaryRealignment");
    public string TriggerValidity => Trigger.Kind == M5ConfirmationKind.StructuralChange
        ? "ScInvalidationUndefined" : "OriginZoneDependent";
}

public sealed record NasdaqDownstreamReport(NasdaqIntegratedTrace Upstream, NasdaqIntegratedReference Source,
    IReadOnlyList<NasdaqDownstreamBranch> Branches, string Stop)
{
    public string ConfigurationId => $"{NasdaqIntegratedDownstream.Id}/{Upstream.Configuration.Id}/" +
        $"{NasdaqCausalCrossingM5Binding.Configuration.Id}/FvgAnchored/PullbackRangeReclaim";
    public DateTimeOffset? FirstDocumentaryReadyUtc => Source.DocumentaryReady && Branches.Count == 1
        ? Branches[0].FirstComplete?.AsOfUtc : null;
    public bool GrantsStrategicProgression => false;
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
}

public static class NasdaqIntegratedDownstream
{
    public const string Id = "EXP-NQ-INTEGRATED-CAUSAL-DOWNSTREAM-FVG-M1-V1";
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);

    public static NasdaqDownstreamReport Run(NasdaqIntegratedTrace upstream, string category,
        IEnumerable<NasdaqIntegratedPrefix> prefixes, DateTimeOffset throughUtc)
    {
        var start = upstream.Steps.Last();
        var source = start.References.Single(r => r.Category == category);
        var config = NasdaqCausalCrossingM5Binding.Configuration;
        DateTimeOffset Boundary(TimeOnly time) => TimeZoneInfo.ConvertTimeToUtc(
            upstream.Day.ToDateTime(time), NasdaqSupervisedSessionPolicy.Zone);
        var opening = Boundary(config.WindowOpen);
        var end = Boundary(config.WindowClose);
        var branches = new List<NasdaqDownstreamBranch>();
        NasdaqDownstreamReport Finish(string reason) => new(upstream, source, branches.AsReadOnly(), reason);
        if (throughUtc.Offset != TimeSpan.Zero || throughUtc < start.AsOfUtc || upstream.Stop != "AsOfUtc" ||
            source.Replacement is not { Compatible: true } active || source.CandidateId is null ||
            source.Progress is not ("DownstreamDocumentaryReady" or "TriggerArbitrationUnresolved") ||
            active.Claims.Count == 0 || active.Claims.Any(c => c.ConfirmedAtUtc != source.EvaluatedM5?.Candle.CloseTimeUtc))
            return Finish("ConfirmationUnavailable");

        var paths = new List<(M5SequenceConfirmation Trigger, List<NasdaqDownstreamCut> Cuts)>();
        foreach (var marketEvent in active.Arbitration.StructuralChanges.Concat(active.Arbitration.Inversions))
        {
            var trigger = active.Claims.First(c => c.Id == marketEvent.Assertions[0].Evidence.ConfirmationId);
            var cuts = new List<NasdaqDownstreamCut>();
            paths.Add((trigger, cuts));
            branches.Add(new(marketEvent, trigger, cuts.AsReadOnly()));
        }
        if (paths.Count == 0) return Finish("ConfirmationUnavailable");
        var previous = new Dictionary<(Timeframe, DateTimeOffset), NasdaqObservedCandle>();
        var sequence = start.Sequence - 1;
        var at = start.AsOfUtc.AddTicks(-1);
        var anchor = active.Anchor.Candle;
        foreach (var prefix in prefixes)
        {
            if (prefix.AsOfUtc > throughUtc || prefix.AsOfUtc >= end) break;
            if (prefix.Day != upstream.Day || prefix.Coverage != upstream.Configuration.Coverage ||
                prefix.AsOfUtc.Offset != TimeSpan.Zero || prefix.AsOfUtc <= at || prefix.Sequence <= sequence ||
                string.IsNullOrWhiteSpace(prefix.Provenance) ||
                (previous.Count == 0 && (prefix.Sequence != start.Sequence || prefix.AsOfUtc != start.AsOfUtc ||
                    prefix.Provenance != start.Provenance)))
                return Finish("InconsistentPrefix");
            if (prefix.Blocker is not null) return Finish(prefix.Blocker);
            if ((prefix.Coverage == NasdaqIntegratedCoverage.ConditionalReceipt) != (prefix.Inventory is not null))
                return Finish("CoveragePolicyMismatch");
            at = prefix.AsOfUtc;
            sequence = prefix.Sequence;
            var rows = prefix.Rows.Where(r => r.Candle.ProviderId == anchor.ProviderId && r.Candle.Symbol == anchor.Symbol &&
                (r.Candle.Timeframe == M1 || r.Candle.Timeframe == M5) && r.Candle.CloseTimeUtc <= r.AvailableAtUtc &&
                r.AvailableAtUtc <= at && r.AvailableAtUtc.Offset == TimeSpan.Zero && !string.IsNullOrWhiteSpace(r.EvidenceId))
                .OrderBy(r => r.Candle.CloseTimeUtc).ThenBy(r => r.EvidenceId, StringComparer.Ordinal).ToArray();
            var current = new Dictionary<(Timeframe, DateTimeOffset), NasdaqObservedCandle>();
            foreach (var row in rows)
                if (!current.TryAdd((row.Candle.Timeframe, row.Candle.CloseTimeUtc), row)) return Finish("DuplicateEvidence");
            if (previous.Any(pair => !current.TryGetValue(pair.Key, out var row) || !Same(row, pair.Value)) ||
                !rows.Any(r => Same(r, active.Anchor)) || !rows.Any(r => Same(r, source.EvaluatedM5!)) ||
                !rows.Any(r => Same(r, source.Crossing!)))
                return Finish("ChangedEvidence");
            var confirmed = source.EvaluatedM5!.Candle.CloseTimeUtc;
            for (var close = confirmed.AddMinutes(1); close <= at; close = close.AddMinutes(1))
            {
                if (!current.ContainsKey((M1, close))) return Finish("RequiredM1CoverageUnavailable");
                if (close.Minute % 5 == 0 && !current.ContainsKey((M5, close))) return Finish("RequiredM5CoverageUnavailable");
            }
            var added = rows.Where(r => !previous.ContainsKey((r.Candle.Timeframe, r.Candle.CloseTimeUtc))).ToArray();
            previous = current;
            var five = new CandleSeries(anchor.ProviderId, anchor.Symbol, M5,
                rows.Where(r => r.Candle.Timeframe == M5).Select(r => r.Candle));
            var zones = new EvaluateM5FvgCandidateUseCase().Execute(new(five, five.Candles[0].OpenTimeUtc, at,
                config.Profile, prefix.Provenance)).Zones.Select(z => new M5SequenceZone(z.Formation, z.InversionUtc,
                    z.InvalidationUtc, z.Observations.FirstOrDefault(o => o.Event == M5FvgEvent.InsufficientEvidence)?.ObservedAtUtc)).ToArray();
            var minutes = rows.Where(r => r.Candle.Timeframe == M1 && r.Candle.OpenTimeUtc >= confirmed).ToArray();
            foreach (var (trigger, cuts) in paths)
                cuts.Add(Assess(prefix, trigger, source.Target?.Selected, start.References, zones, minutes, added, opening, end));
        }
        return Finish(previous.Count == 0 ? "MissingConfirmationPrefix" : throughUtc >= end ? "ExclusiveWindowEnd" : "AsOfUtc");
    }

    private static bool Same(NasdaqObservedCandle a, NasdaqObservedCandle b) =>
        a.EvidenceId == b.EvidenceId && a.AvailableAtUtc == b.AvailableAtUtc &&
        a.Candle.OpenTimeUtc == b.Candle.OpenTimeUtc && a.Candle.Open == b.Candle.Open &&
        a.Candle.High == b.Candle.High && a.Candle.Low == b.Candle.Low &&
        a.Candle.Close == b.Candle.Close && a.Candle.Volume == b.Candle.Volume;

    internal static NasdaqDownstreamCut Assess(NasdaqIntegratedPrefix prefix, M5SequenceConfirmation trigger,
        NasdaqConditionalLifecycleTarget? target, IReadOnlyList<NasdaqIntegratedReference> references,
        IReadOnlyList<M5SequenceZone> zones,
        NasdaqObservedCandle[] minutes, NasdaqObservedCandle[] added, DateTimeOffset opening, DateTimeOffset end)
    {
        var at = prefix.AsOfUtc;
        var origin = trigger.OriginZone is null ? null : zones.SingleOrDefault(z => z.Formation.Id == trigger.OriginZone.Formation.Id);
        var current = trigger with { OriginZone = origin };
        var diagnostics = zones.Where(z => z == origin || z.Formation.FormationUtc >= trigger.ConfirmedAtUtc)
            .Select(z => EvaluateM5ContextualSequenceUseCase.AssessContinuation(current, z,
                NasdaqCausalCrossingM5Binding.Configuration, at, z.Formation.FormationUtc < end, z.EvidenceLimitedAtUtc <= z.Formation.FormationUtc))
            .ToArray();
        var continuation = diagnostics.FirstOrDefault(d => d.Eligible)?.Zone;
        var contact = target is null ? null : minutes.FirstOrDefault(m => trigger.Direction == M5FvgDirection.Bearish
            ? m.Candle.Low <= target.Price : m.Candle.High >= target.Price);
        var sell = trigger.Direction == M5FvgDirection.Bearish;
        var opposite = minutes.FirstOrDefault(m => references.Any(r => r.Price is { } price &&
            (r.Category is "AH" or "LH") != sell &&
            AnalyzeLondonAsiaInteractionUseCase.ObserveSide(m.Candle, price, !sell).StrictPenetration));
        M1RealignmentScan? scan = null;
        NasdaqDownstreamCut Cut(string state) => new(prefix.Sequence, at, prefix.Provenance, state, added,
            diagnostics, origin, continuation, scan, contact, opposite);
        if (trigger.Kind == M5ConfirmationKind.IFVG && (origin is null || origin.InversionUtc != trigger.ConfirmedAtUtc))
            return Cut("OriginEvidenceUnavailable");
        var cancellation = new[] { contact?.Candle.CloseTimeUtc, opposite?.Candle.CloseTimeUtc, origin?.InvalidationUtc }.Min();
        if (cancellation is not null)
        {
            if (continuation is not null && continuation.Formation.FormationUtc < cancellation)
            {
                scan = Scan(cancellation.Value);
                if (scan.FirstRealignmentUtc == cancellation) return Cut("MaterialEventsAtSameCut");
            }
            return Cut(contact?.Candle.CloseTimeUtc == cancellation ? "ActiveTargetReached" :
                opposite?.Candle.CloseTimeUtc == cancellation ? "OppositeTakeObserved" : "TriggerContextInvalidated");
        }
        if (origin?.EvidenceLimitedAtUtc <= at || continuation?.EvidenceLimitedAtUtc <= at) return Cut("InsufficientEvidence");
        if (continuation is null) return Cut("WaitingForContinuationFvg");
        if (continuation.InversionUtc <= at) return Cut("ContinuationInverted");
        scan = Scan(at);
        if (scan.SourceGaps.Count > 0) return Cut("RequiredM1CoverageUnavailable");
        if (scan.Attempts.Count == 0) return Cut("WaitingForPullback");
        if (scan.FirstRealignmentUtc is null) return Cut("WaitingForRealignment");
        return Cut(target is null ? "TargetNotEstablished" : "DocumentaryRealignment");

        M1RealignmentScan Scan(DateTimeOffset cutoff) => EvaluateM1RealignmentCandidateUseCase.Scan(
            new(prefix.Day, continuation!.Formation.FormationUtc, trigger.Direction, opening, end),
            M1RealignmentProfile.PullbackRangeReclaim, cutoff, minutes.Select(m => m.Candle).ToArray());
    }
}
