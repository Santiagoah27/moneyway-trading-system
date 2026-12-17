using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum CrossingM5Order
{
    InsufficientCoverage, NoDemonstratedCrossing, OrderingUnresolved, ConfirmationUnavailable,
    CrossingBeforeConfirmation, ConfirmationBeforeCrossing
}

public sealed record CrossingM5Binding(string Category, CrossingM5Order Order,
    NasdaqObservableCrossingContrast? Contrast = null, DateTimeOffset? FirstSupportingCutUtc = null,
    NasdaqObservedCandle? Anchor = null, IReadOnlyList<M5SequenceConfirmation>? Claims = null,
    DateTimeOffset? ConfirmationSupportingCutUtc = null, IReadOnlyList<M5ScEvidence>? StructuralEvidence = null,
    CrossingM5Order? PreviousAnchorOrder = null, DateTimeOffset? PreviousConfirmationUtc = null)
{
    public ContextualLiquidityReference? Reference { get; init; }
    public bool ArbitrationUnresolved => Claims?.Select(c => c.Kind).Distinct().Count() > 1;
    public DateTimeOffset? TriggerFormationUtc => null;
    public DateTimeOffset? FirstVerifiedAvailabilityUtc => null;
    public string Eligibility => "InsufficientSpecification";
    public bool HumanValidationRequired => true;
    public bool GrantsTradeEligibility => false;
}

public sealed record CrossingM5Report(DateOnly Date, DateTimeOffset AsOfUtc, string Provenance,
    IReadOnlyList<CrossingM5Binding> Bindings)
{
    public string CandidateId => NasdaqCausalCrossingM5Binding.CandidateId;
    public string Availability => "Documentary_NotAuthenticated";
    public bool CanonicalAdmissionPermitted => false;
}

public static class NasdaqCausalCrossingM5Binding
{
    public const string CandidateId = "EXP-NQ-CAUSAL-CROSSING-M5-BINDING-V1";
    internal static readonly M5SequenceConfiguration Configuration = new(M5SweepPolicy.StrictAfterSweep,
        M5SequenceWindowPolicy.WindowEventOnly, M5SequenceFvgPolicy.FormationSequenceAfterConfirmation,
        M5FvgProfile.MiddleCloseConfirmation, NasdaqTradingWindowAlignment.Opening, NasdaqTradingWindowAlignment.Closing);

    public static CrossingM5Order CompareInterval(Candle crossing, DateTimeOffset? confirmation) =>
        confirmation is null ? CrossingM5Order.ConfirmationUnavailable :
        crossing.OpenTimeUtc > confirmation ? CrossingM5Order.ConfirmationBeforeCrossing :
        crossing.CloseTimeUtc < confirmation ? CrossingM5Order.CrossingBeforeConfirmation :
        CrossingM5Order.OrderingUnresolved;

    public static CrossingM5Report Evaluate(DateOnly day, DateTimeOffset asOfUtc, MarketDataProviderId provider,
        MarketSymbol symbol, IEnumerable<NasdaqObservedCandle> observations, string provenance) =>
        EvaluatePrepared(day, asOfUtc, provider, symbol, observations, provenance, null);

    internal static CrossingM5Report EvaluatePrepared(DateOnly day, DateTimeOffset asOfUtc, MarketDataProviderId provider,
        MarketSymbol symbol, IEnumerable<NasdaqObservedCandle> observations, string provenance,
        NasdaqPreparedH1Inventory? prepared, StructuralAvailabilityCut freeze = StructuralAvailabilityCut.AnchorOpen,
        Action<string, ContextualSwingScReport, M5SequenceResult>? inspect = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provenance);
        DateTimeOffset Boundary(TimeOnly time) => TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(time), NasdaqSupervisedSessionPolicy.Zone);
        var preparation = Boundary(NasdaqTradingWindowAlignment.Preparation);
        var opening = Boundary(Configuration.WindowOpen);
        var end = Boundary(Configuration.WindowClose);
        var london = preparation.AddHours(-6);
        if (asOfUtc.Offset != TimeSpan.Zero || asOfUtc < opening || asOfUtc > end)
            throw new ArgumentException("Expected a UTC research cutoff between opening and the coverage boundary.");

        var h1 = new Timeframe(1, TimeframeUnit.Hour);
        var m1 = new Timeframe(1, TimeframeUnit.Minute);
        var m5 = new Timeframe(5, TimeframeUnit.Minute);
        var visible = observations.Where(r => r.Candle.ProviderId == provider && r.Candle.Symbol == symbol &&
            r.AvailableAtUtc.Offset == TimeSpan.Zero && r.AvailableAtUtc <= asOfUtc && r.AvailableAtUtc >= r.Candle.CloseTimeUtc &&
            !string.IsNullOrWhiteSpace(r.EvidenceId) && (r.Candle.Timeframe == h1
                ? r.Candle.OpenTimeUtc >= preparation.AddHours(-15) && r.Candle.CloseTimeUtc <= preparation
                : r.Candle.OpenTimeUtc >= london && (r.Candle.Timeframe == m1 || r.Candle.Timeframe == m5)))
            .OrderBy(r => r.Candle.OpenTimeUtc).ToArray();
        bool Continuous(Timeframe frame, int minutes, DateTimeOffset start, DateTimeOffset through)
        {
            var rows = visible.Where(r => r.Candle.Timeframe == frame).ToArray();
            return rows.Length == (int)(through - start).TotalMinutes / minutes &&
                rows.Select((r, i) => r.Candle.OpenTimeUtc == start.AddMinutes(i * minutes) &&
                    r.Candle.CloseTimeUtc == start.AddMinutes((i + 1) * minutes)).All(valid => valid);
        }
        CrossingM5Report Missing() => new(day, asOfUtc, provenance, new[] { "AH", "AL", "LH", "LL" }
            .Select(id => new CrossingM5Binding(id, CrossingM5Order.InsufficientCoverage)).ToArray());
        if (!Continuous(m1, 1, london, asOfUtc) || !Continuous(m5, 5, london, asOfUtc)) return Missing();
        if (prepared is null)
        {
            if (!Continuous(h1, 60, preparation.AddHours(-15), preparation) ||
                visible.Any(r => r.Candle.Timeframe == h1 && r.AvailableAtUtc >
                    (r.Candle.CloseTimeUtc <= london ? london : preparation))) return Missing();
        }
        else if (prepared.Slots.Count != 15 || prepared.Slots[0].Status != "OmittedClosure" ||
            prepared.Slots.Skip(1).Any(slot => slot.Status != "Eligible") ||
            prepared.Sessions.Any(session => session.ResearchCoveragePolicy != NasdaqPreparedH1Inventory.ConditionalClosureId) ||
            visible.Count(r => r.Candle.Timeframe == h1) != 14 ||
            visible.Any(r => r.Candle.Timeframe == h1 && r.AvailableAtUtc > prepared.EffectiveAsOfUtc))
            return Missing();

        CandleSeries Series(Timeframe frame) => new(provider, symbol, frame,
            visible.Where(r => r.Candle.Timeframe == frame).Select(r => r.Candle));
        var five = Series(m5);
        var tracking = new TrackContextualLiquidityUseCase().ExecutePrepared(Series(h1), five, day, london, asOfUtc,
            M5ResearchDataOrigin.RetrospectiveDocumentary, provenance, null, prepared);
        if (tracking.References.Count != 4) return Missing();
        var levels = tracking.References.Select(r => new NasdaqLiquidityLevel(r.Reference.Category,
            r.Reference.Price, r.Reference.HighSide)).ToArray();
        var b = NasdaqObservableLiquidityCrossingCandidate.Compare(provider, symbol, opening, end, asOfUtc, levels, visible, []);
        if (!b.BaselineEvidence.M1M5AggregationMatches) return Missing();

        DateTimeOffset Supported(DateTimeOffset through) =>
            visible.Where(r => r.Candle.CloseTimeUtc <= through).Max(r => r.AvailableAtUtc);

        CrossingM5Binding Bind(NasdaqObservableCrossingContrast contrast)
        {
            var id = contrast.Evidence.Level.Id;
            if (contrast.FirstDemonstratedCrossing is not { } crossing)
                return new(id, contrast.RequireCrossing == NasdaqObservableCrossingStatus.UnresolvedOrder
                    ? CrossingM5Order.OrderingUnresolved : CrossingM5Order.NoDemonstratedCrossing, contrast);
            var interval = crossing.Evidence.Candle;
            var cut = Supported(interval.CloseTimeUtc);
            var anchor = visible.SingleOrDefault(r => r.Candle.Timeframe == m5 &&
                r.Candle.OpenTimeUtc <= interval.OpenTimeUtc && r.Candle.CloseTimeUtc >= interval.CloseTimeUtc);
            if (anchor is null || anchor.Candle.CloseTimeUtc >= end || cut >= end)
                return new(id, CrossingM5Order.ConfirmationUnavailable, contrast, cut, anchor);

            var reference = tracking.References.Single(r => r.Reference.Category == id);
            M5SequenceResult? Context(Candle bar, string policy)
            {
                // The E2 comparison always retains the original nominal opening contract.
                var mode = policy == CandidateId ? freeze : StructuralAvailabilityCut.AnchorOpen;
                var dependencies = visible.Where(r => r.Candle.Timeframe == m5 && r.Candle.CloseTimeUtc <= bar.OpenTimeUtc);
                if (mode == StructuralAvailabilityCut.AnchorOpen && dependencies.Any(r => r.AvailableAtUtc > bar.OpenTimeUtc))
                    return null;
                if (mode == StructuralAvailabilityCut.BeforeCrossing &&
                    (reference.Reference.AvailableAtUtc >= interval.OpenTimeUtc ||
                     dependencies.Any(r => r.AvailableAtUtc >= interval.OpenTimeUtc))) return null;
                var ev = reference.Observations.SingleOrDefault(o => o.Candle.OpenTimeUtc == bar.OpenTimeUtc &&
                    o.Relationship.StrictPenetration);
                if (ev is null) return null;
                var selection = new ContextualScEventSelection(policy, "1.0.0", reference.Reference, "Selected",
                    "Documentary closed anchor only.", ev, ev, null, null, [], reference.ObservationCoverage);
                var sc = CompareContextualSwingScUseCase.EvaluateSelections(tracking, five, [selection]);
                var sequence = new EvaluateM5ContextualSequenceUseCase().Execute(provenance, sc, five, [Configuration]).Results.Single();
                if (policy == CandidateId) inspect?.Invoke(id, sc, sequence);
                return sequence;
            }
            M5SequenceConfirmation[] First(M5SequenceResult? result) => result?.Confirmations
                .Where(c => c.DirectionCompatible && c.WithinWindow && c.Event.Verified &&
                    c.Reason is "Eligible" or "SameSweepClose" && Supported(c.Event.ConfirmedAtUtc) < end)
                .Select(c => c.Event).GroupBy(c => c.ConfirmedAtUtc).OrderBy(g => g.Key).FirstOrDefault()?.ToArray() ?? [];

            var context = Context(anchor.Candle, CandidateId);
            if (context is null) return new(id, CrossingM5Order.InsufficientCoverage, contrast, cut, anchor);
            var claims = First(context);
            var close = claims.FirstOrDefault()?.ConfirmedAtUtc;
            if (freeze == StructuralAvailabilityCut.Confirmation)
            {
                var evaluation = visible.Last(r => r.Candle.Timeframe == m5 &&
                    (close is null || r.Candle.CloseTimeUtc == close));
                if (visible.Any(r => r.Candle.Timeframe == m5 && r.Candle.CloseTimeUtc <= anchor.Candle.OpenTimeUtc &&
                    r.AvailableAtUtc > evaluation.AvailableAtUtc))
                    return new(id, CrossingM5Order.InsufficientCoverage, contrast, cut, anchor);
            }
            DateTimeOffset? previous = null;
            if (contrast.Evidence.FirstE2M5Penetration is { } e2 && e2.Candle.OpenTimeUtc != anchor.Candle.OpenTimeUtc)
                previous = First(Context(e2.Candle, CompareContextualSwingScUseCase.EventPolicyId("E2")))
                    .FirstOrDefault()?.ConfirmedAtUtc;
            return new(id, CompareInterval(interval, close), contrast, cut, anchor, claims,
                close is null ? null : Supported(close.Value), context.ScEvidence,
                previous is null ? null : CompareInterval(interval, previous), previous);
        }
        return new(day, asOfUtc, provenance, b.Contrasts.Select(contrast => Bind(contrast) with
        {
            Reference = tracking.References.Single(r => r.Reference.Category == contrast.Evidence.Level.Id).Reference
        }).ToArray());
    }
}
