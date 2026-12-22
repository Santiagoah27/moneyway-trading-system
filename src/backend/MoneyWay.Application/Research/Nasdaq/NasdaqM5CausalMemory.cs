using MoneyWay.Application.MarketData.StructuralBreaks;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record M5MemoryReference(string Family, decimal? Price, string[] Owners, DateTimeOffset[] OwnerOpens,
    DateTimeOffset? Formed, DateTimeOffset? Confirmed, DateTimeOffset? Supported,
    DateTimeOffset? Broken, string State);

public sealed record M5MemorySnapshot(DateTimeOffset CrossingStart, DateTimeOffset AnchorOpen,
    DateTimeOffset? LastVerified, DateTimeOffset? Support, string State, M5MemoryReference[] References)
{
    public bool Complete => State == "VerifiedPrefix";
    public bool Reusable => Complete && References.Any(r => r.State == "Live");
}

public sealed record M5IsolatedInversion(string Origin, DateTimeOffset Formation, decimal Low, decimal High,
    DateTimeOffset Inversion, string State, string Reason);

public sealed record M5BranchEvidence(string State, DateTimeOffset At, string[] Anchors,
    M5IsolatedInversion[] Inversions)
{
    public bool Evaluable => State != "MissingCommonEvidence";
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

// Development only. Observations after the requested cut cannot supply an earlier slot.
public static class NasdaqM5CausalMemory
{
    public const string Id = "EXP-NQ-M5-CAUSAL-STRUCTURAL-MEMORY-INDEPENDENT-TRIGGER-V1";
    private static readonly Timeframe Five = new(5, TimeframeUnit.Minute);
    private static readonly Timeframe One = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe Hour = new(1, TimeframeUnit.Hour);
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");

    public sealed record Factor(string Arm, bool Structural, bool Reused, string Sc, string Ifvg,
        string Order, bool Resolved, bool DiagnosticOnly)
    {
        public bool EntryAuthorized => false;
        public bool CanonicalAdmissionPermitted => false;
    }

    // A missing SC prefix is absorbing. Neither a later pivot nor survival of an inversion supplies it.
    public static Factor[] Compare(NasdaqIntegratedReference lane, M5MemorySnapshot memory, M5BranchEvidence independent)
    {
        if (lane.Crossing == null || lane.Crossing.Candle.OpenTimeUtc != memory.CrossingStart ||
            lane.OriginalAnchor?.Candle.OpenTimeUtc != memory.AnchorOpen || !independent.Evaluable)
            throw new ArgumentException("A common verified crossing and closed anchor are required.");
        var active = lane.Replacement;
        var structural = active != null && lane.Progress != "StructuralAvailabilityUnavailable";
        var confirmed = active is { Compatible: true, Claims.Count: > 0 };
        var ordering = confirmed ? NasdaqArbitrationResolution.Resolve(lane, active!.Arbitration.AsOfUtc).Ordering :
            lane.Progress;
        var resolved = ordering is "StructuralChange" or "IFVG";
        if (resolved != lane.DocumentaryReady || structural && !memory.Complete)
            throw new InvalidOperationException("Inconsistent prefix or frozen arbitration.");
        if (confirmed && !active!.Arbitration.Inversions.Select(e => e.ReferenceKey).Order(StringComparer.Ordinal)
            .SequenceEqual(independent.Inversions.Select(z => z.Origin).Order(StringComparer.Ordinal)))
            throw new InvalidOperationException("Independent origin set differs at the admitted cut.");

        if (structural)
        {
            // Compare all six initial families, including stale contexts, before sharing the original lane.
            var snapshot = lane.Persistence!.References;
            var selected = memory.References.Where(r => r.Price != null).ToArray();
            if (snapshot.Count != selected.Length || snapshot.Zip(selected).Any(pair =>
                pair.First.Price != pair.Second.Price || pair.First.AvailableAtUtc != pair.Second.Confirmed ||
                pair.First.FormationAtUtc != pair.Second.Formed ||
                !pair.First.Sources.Select(c => c.OpenTimeUtc).SequenceEqual(pair.Second.OwnerOpens)))
                throw new InvalidOperationException("Structural identity changed; downstream replay required.");
        }

        Factor Assess(string arm, bool remember, bool isolate)
        {
            var context = remember ? memory.Complete && lane.Progress != "OrderingUnresolved" : structural;
            if (context != structural)
                throw new InvalidOperationException("New structural context requires full arbitration and replay.");
            var reused = remember && memory.Reusable && context;
            var sc = !structural ? "Unavailable" : confirmed && active!.Arbitration.StructuralChanges.Count > 0
                ? "Confirmed" : confirmed || lane.Progress == "AwaitingConfirmation" ? "NoSignal" : "Stopped";
            var ifvg = !structural ? "Unavailable" : confirmed && active!.Arbitration.Inversions.Count > 0
                ? "Confirmed" : confirmed || lane.Progress == "AwaitingConfirmation" ? "NoSignal" : "Stopped";
            var order = ordering;
            if (isolate && !structural)
            {
                ifvg = independent.Inversions.Length == 0 ? "NoSignal" : "Documented";
                order = lane.Progress == "OrderingUnresolved" ? "OrderingUnresolved" :
                    independent.State == "InversionWithoutScOrder" ? "IncompleteScPrefix" : independent.State;
            }
            return new(arm, context, reused, sc, ifvg, order, resolved, isolate && !structural);
        }
        return [Assess("A", false, false), Assess("B", true, false),
            Assess("D", false, true), Assess("BD", true, true)];
    }

    public static M5MemorySnapshot Remember(DateOnly day, NasdaqObservedCandle crossing, bool sell,
        IEnumerable<NasdaqObservedCandle> input, string provenance)
    {
        var start = crossing.Candle.OpenTimeUtc;
        var anchor = start.AddMinutes(-(start.Minute % 5));
        var prep = new DateTimeOffset(day.ToDateTime(new TimeOnly(13, 0)), TimeSpan.Zero);
        var bars = input.Where(r => r.Candle.Timeframe == Five && r.Candle.ProviderId == Provider &&
            r.Candle.Symbol == Symbol && r.Candle.OpenTimeUtc >= prep && r.Candle.CloseTimeUtc <= anchor &&
            r.AvailableAtUtc <= anchor.AddMinutes(5)).OrderBy(r => r.Candle.OpenTimeUtc).ToArray();
        if (crossing.Candle.Timeframe != One || crossing.Candle.ProviderId != Provider || crossing.Candle.Symbol != Symbol ||
            start < prep.AddMinutes(30) || start >= prep.AddMinutes(210) || start.Offset != TimeSpan.Zero ||
            start.Ticks % TimeSpan.TicksPerMinute != 0 || bars.Length == 0 ||
            bars.Length * 5 != (anchor - prep).TotalMinutes ||
            bars.Where((r, i) => r.Candle.OpenTimeUtc != prep.AddMinutes(5 * i) ||
                r.Candle.CloseTimeUtc != prep.AddMinutes(5 * (i + 1)) || r.AvailableAtUtc < r.Candle.CloseTimeUtc ||
                r.AvailableAtUtc.Offset != TimeSpan.Zero || string.IsNullOrWhiteSpace(r.EvidenceId)).Any() ||
            bars.DistinctBy(r => r.EvidenceId).Count() != bars.Length)
            return new(start, anchor, null, null, "IncompleteHistory", []);

        var support = bars.Max(r => r.AvailableAtUtc);
        var prefix = bars.TakeWhile(r => r.AvailableAtUtc < start).ToArray();
        var last = prefix.LastOrDefault()?.Candle.CloseTimeUtc;
        var complete = last == anchor;
        var state = complete ? "VerifiedPrefix" : support == start ? "BoundaryEquality" : "LateHistory";
        if (prefix.Length == 0) return new(start, anchor, last, support, state, []);
        var initial = prefix[0];
        var direction = sell ? M5ImpulseDirection.Ascending : M5ImpulseDirection.Descending;
        var detector = new CompareM5SwingHypothesesUseCase().ExecuteInclusive(new("contextual-confirmed-prefix",
            new(Provider, Symbol, Five, prefix.Select(r => r.Candle)), direction, last!.Value,
            new("EXP-NQ-CONTEXT-SWING-CONFIRMED-V1/preparation-anchor", Provider, Symbol, Five,
                prep, initial.AvailableAtUtc, initial.EvidenceId), M5ResearchDataOrigin.RetrospectiveDocumentary, provenance));
        var memory = new List<M5MemoryReference>();
        decimal Price(Candle c) => sell ? c.Low : c.High;
        // An older previous candle or range cannot stand in for the required interval.
        foreach (var family in new[] { CompareContextualSwingScUseCase.Previous, CompareContextualSwingScUseCase.Range })
        {
            if (!complete)
            {
                memory.Add(new(family, null, [], [], null, null, null, null, state));
                continue;
            }
            var candidates = family == CompareContextualSwingScUseCase.Previous ? prefix[^1..] : prefix;
            var price = sell ? candidates.Min(r => Price(r.Candle)) : candidates.Max(r => Price(r.Candle));
            var owners = candidates.Where(r => Price(r.Candle) == price).ToArray();
            memory.Add(new(family, price, owners.Select(r => r.EvidenceId).ToArray(),
                owners.Select(r => r.Candle.OpenTimeUtc).ToArray(),
                owners.Max(r => r.Candle.CloseTimeUtc), anchor, candidates.Max(r => r.AvailableAtUtc), null, "Current"));
        }
        foreach (var result in detector.Results)
        {
            var family = result.Algorithm.AlgorithmId;
            if (result.ConfirmationAtUtc is not { } confirmed || result.ProposedReferencePrice is not { } price)
            {
                memory.Add(new(family, null, [], [], null, null, null, null, result.Status.ToString()));
                continue;
            }
            var owners = prefix.Where(r => result.ReferenceCandles.Any(c => c.OpenTimeUtc == r.Candle.OpenTimeUtc)
                && Price(r.Candle) == price).ToArray();
            var supported = prefix.Where(r => r.Candle.CloseTimeUtc <= confirmed).Max(r => r.AvailableAtUtc);
            var broken = prefix.Where(r => r.Candle.OpenTimeUtc >= confirmed).FirstOrDefault(r =>
                new StructuralBodyCloseBreakCalculator().Evaluate(r.Candle, price,
                    sell ? StructuralBreakDirection.Lower : StructuralBreakDirection.Upper).IsConfirmed);
            memory.Add(new(family, price, owners.Select(r => r.EvidenceId).ToArray(),
                owners.Select(r => r.Candle.OpenTimeUtc).ToArray(),
                owners.Max(r => r.Candle.CloseTimeUtc), confirmed, supported, broken?.Candle.CloseTimeUtc,
                broken != null ? "Stale" : complete ? "Live" : "ValidityUnknown"));
        }
        return new(start, anchor, last, support, state, memory.ToArray());
    }

    // Only the unbound documentary fork follows a hypothetical revision. No revision repairs missing SC history.
    public static M5BranchEvidence Inspect(DateOnly day, string category, NasdaqObservedCandle crossing,
        IEnumerable<NasdaqObservedCandle> observations, DateTimeOffset through, string provenance,
        NasdaqObservedCandle? verifiedActive = null)
    {
        var original = crossing.Candle.OpenTimeUtc.AddMinutes(-(crossing.Candle.OpenTimeUtc.Minute % 5));
        var prep = new DateTimeOffset(day.ToDateTime(new TimeOnly(13, 0)), TimeSpan.Zero);
        var end = prep.AddMinutes(210);
        var active = original;
        var anchors = new List<string>();
        decimal? target = null;
        var rows = observations.Where(r => r.Candle.ProviderId == Provider && r.Candle.Symbol == Symbol &&
            r.Candle.CloseTimeUtc <= r.AvailableAtUtc && r.AvailableAtUtc <= through &&
            r.AvailableAtUtc.Offset == TimeSpan.Zero && !string.IsNullOrWhiteSpace(r.EvidenceId))
            .OrderBy(r => r.Candle.CloseTimeUtc).ToArray();
        var at = original.AddMinutes(5);
        M5BranchEvidence Stop(string reason, M5IsolatedInversion[]? zones = null) =>
            new(reason, at, anchors.ToArray(), zones ?? []);
        if (at > through || at >= end || original < prep.AddMinutes(30) || crossing.Candle.Timeframe != One)
            return Stop("MissingCommonEvidence");
        if (verifiedActive != null)
        {
            if (verifiedActive.Candle.OpenTimeUtc < original || verifiedActive.AvailableAtUtc > through ||
                through >= end || !rows.Contains(verifiedActive)) return Stop("MissingCommonEvidence");
            active = verifiedActive.Candle.OpenTimeUtc;
            at = through;
        }
        while (true)
        {
            var prefix = rows.Where(r => r.AvailableAtUtc <= at).ToArray();
            var common = NasdaqCausalCrossingM5Binding.EvaluatePrepared(day, at, Provider, Symbol, prefix,
                provenance, null, StructuralAvailabilityCut.BeforeCrossing);
            var binding = common.Bindings.Single(b => b.Category == category);
            if (binding.Contrast?.FirstDemonstratedCrossing?.Evidence != crossing ||
                binding.Anchor?.Candle.OpenTimeUtc != original || binding.Reference is not { } level ||
                level.AvailableAtUtc >= crossing.Candle.OpenTimeUtc || binding.FirstSupportingCutUtc > at ||
                prefix.Any(r => r.AvailableAtUtc != r.Candle.CloseTimeUtc)) return Stop("MissingCommonEvidence");
            CandleSeries Series(Timeframe frame) => new(Provider, Symbol, frame,
                prefix.Where(r => r.Candle.Timeframe == frame).Select(r => r.Candle));
            var five = Series(Five);
            var tracking = new TrackContextualLiquidityUseCase().Execute(Series(Hour), five, day,
                prep.AddHours(-6), at, M5ResearchDataOrigin.RetrospectiveDocumentary, provenance);
            var reference = tracking.References.Single(r => r.Reference.Id == level.Id);
            var sweep = reference.Observations.SingleOrDefault(o => o.Candle.OpenTimeUtc == active &&
                o.Relationship.StrictPenetration);
            if (sweep == null) return Stop("MissingCommonEvidence");
            var selection = new ContextualScEventSelection(Id, "1.0.0", level, "Selected",
                "Bound crossing, isolated inversion evidence.", sweep, sweep, null, null, [], reference.ObservationCoverage);
            // Deliberately supply no SC comparison, including when the control has one.
            var result = new EvaluateM5ContextualSequenceUseCase().Execute(provenance,
                new(tracking, [selection], [], []), five, [NasdaqCausalCrossingM5Binding.Configuration]).Results.Single();
            if (result.SweepReason != "Eligible") return Stop("MissingCommonEvidence");
            var events = result.Confirmations.Where(c => c.Event.ConfirmedAtUtc == at && c.DirectionCompatible &&
                    c.WithinWindow && c.Event.Verified && c.Reason is "Eligible" or "SameSweepClose" &&
                    c.Event.OriginZone is { } z && z.InversionUtc == at && z.Formation.FormationUtc <= c.Event.EvidenceCandle.OpenTimeUtc &&
                    z.StateAt(at, true) == "Inverted")
                .Select(c => new M5IsolatedInversion(c.Event.OriginatingObservationId, c.Event.OriginZone!.Formation.FormationUtc,
                    c.Event.OriginZone.Formation.LowerBoundary, c.Event.OriginZone.Formation.UpperBoundary,
                    at, c.StateAtCutoff, c.Reason)).ToArray();
            var bar = prefix.Single(r => r.Candle.Timeframe == Five && r.Candle.CloseTimeUtc == at);
            var first = at == original.AddMinutes(5);
            if (anchors.Count == 0)
                anchors.Add(prefix.Single(r => r.Candle.Timeframe == Five && r.Candle.OpenTimeUtc == active).EvidenceId);
            if (verifiedActive != null)
                return Stop(events.Length == 0 ? "NoInversionAtCut" : "InversionAtCut", events);

            var sell = level.HighSide;
            var minutes = prefix.Where(r => r.Candle.Timeframe == One).ToArray();
            if (first)
            {
                // Same upstream nearest opposite session level as the frozen lifecycle, without fallback.
                var nearest = tracking.References.Select(r => r.Reference).Where(r => r.HighSide != sell &&
                    (sell ? r.Price < bar.Candle.Close : r.Price > bar.Candle.Close))
                    .GroupBy(r => r.Price).MinBy(g => Math.Abs(g.Key - bar.Candle.Close));
                if (nearest != null && !minutes.Any(m => m.Candle.OpenTimeUtc >= nearest.Min(r => r.ObservationFromUtc) &&
                    (sell ? m.Candle.Low <= nearest.Key : m.Candle.High >= nearest.Key))) target = nearest.Key;
            }
            var later = minutes.Where(m => m.Candle.OpenTimeUtc >= bar.Candle.OpenTimeUtc).ToArray();
            var contact = !first && target is { } price &&
                later.Any(m => sell ? m.Candle.Low <= price : m.Candle.High >= price);
            var opposite = !first && tracking.References.Any(r => r.Reference.HighSide != sell && later.Any(m =>
                AnalyzeLondonAsiaInteractionUseCase.ObserveSide(m.Candle, r.Reference.Price, !sell).StrictPenetration));
            var extends = !first && NasdaqConditionalH1LifecycleProjectorV3.Extends(bar.Candle, sweep.Candle, sell);
            if (contact || opposite || extends && events.Length > 0)
                return Stop(events.Length > 0 || extends ? "MaterialEventsAtSameCut" :
                    contact ? "ActiveTargetReached" : "OppositeTakeObserved", events);
            if (events.Length > 0)
                return Stop(NasdaqCausalCrossingM5Binding.CompareInterval(crossing.Candle, at) ==
                    CrossingM5Order.CrossingBeforeConfirmation ? "InversionWithoutScOrder" : "CrossingOrderUnresolved", events);
            if (extends)
            {
                active = bar.Candle.OpenTimeUtc;
                anchors.Add(bar.EvidenceId);
            }
            if (at.AddMinutes(5) >= end || at.AddMinutes(5) > through) return Stop("NoInversion");
            at = at.AddMinutes(5);
        }
    }
}
