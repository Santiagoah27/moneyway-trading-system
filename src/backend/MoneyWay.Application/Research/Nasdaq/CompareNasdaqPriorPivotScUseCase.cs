using MoneyWay.Application.MarketData.StructuralBreaks;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum NasdaqPivotScOutcome
{
    NoEligibleSweep, MissingPreSweepCoverage, NoConfirmedPivot, StalePivot,
    SameSweepCloseUnresolved, MissingPostSweepCoverage, NoBreakByCutoff, Confirmed
}

public sealed record NasdaqPivotScObservation(ContextualScEventSelection Sweep, int LeftBars, int RightBars,
    NasdaqPivotScOutcome Outcome, ContextualStructuralSelection? Reference, IReadOnlyList<Candle> PivotWindow,
    StructuralBodyCloseBreakResult? Comparison, DateTimeOffset? FirstMissingOpenUtc,
    IReadOnlyList<string> CompetingSweepReferenceIds)
{
    public TimeSpan? PivotConfirmationLatency => Reference?.AvailableAtUtc - Reference?.FormationAtUtc;
    public TimeSpan? SweepToComparison => Comparison?.AsOfUtc - Sweep.Event?.AvailableAtUtc;
}

public sealed record NasdaqPivotScPath(string EpisodeId, string ConfigurationId, string FirstOutcome,
    DateTimeOffset? FirstEligibleUtc, IReadOnlyList<string> FirstMarketEventIds, string RealignmentProfile,
    DateTimeOffset? FirstRealignmentUtc, string? MarketRealignmentId);

public sealed record NasdaqPivotScArm(string Id, int? LeftBars, int? RightBars,
    int SelectedSweepEpisodes, int EpisodesWithReference, int EpisodesWithConfirmedSc,
    IReadOnlyList<NasdaqPivotScObservation> Observations, IReadOnlyList<NasdaqPivotScPath> Paths,
    NasdaqPathCounts DownstreamSummary);

public sealed record NasdaqPivotScResearchReport(string SessionId, DateOnly OperatingDate, string Provider, string Symbol,
    DateTimeOffset AsOfUtc, DateTimeOffset RangeStartUtc, DateTimeOffset PreparationUtc, string SourceProvenance,
    M5ResearchDataOrigin Origin, IReadOnlyList<M5SequenceConfiguration> Configurations, IReadOnlyList<NasdaqPivotScArm> Arms)
{
    public const string ResearchId = "EXP-NQ-M5-PRIOR-CONFIRMED-PIVOT-SC-V1";
    public const string ResearchVersion = "1.0.0";
    public string CandidateId => ResearchId;
    public string Version => ResearchVersion;
    public bool AuthenticatedTemporalAvailability => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

public sealed class CompareNasdaqPriorPivotScUseCase
{
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    public NasdaqPivotScResearchReport Execute(string sessionId, CandleSeries h1, CandleSeries m5, CandleSeries m1,
        DateOnly day, DateTimeOffset rangeStartUtc, DateTimeOffset asOfUtc, M5ResearchDataOrigin origin, string provenance)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        if (m5.Timeframe != M5 || m1.Timeframe != M1 || m1.ProviderId != m5.ProviderId || m1.Symbol != m5.Symbol)
            throw new ArgumentException("Exact original M5/M1 timeframes and one provider/instrument are required.");
        var baseline = new CompareContextualSwingScUseCase().Execute(h1, m5, day, rangeStartUtc, asOfUtc, origin, provenance);
        var tracking = baseline.Tracking;
        var closed = m5.Candles.Where(c => c.OpenTimeUtc >= tracking.PreparationUtc && c.OpenTimeUtc >= rangeStartUtc && c.CloseTimeUtc <= asOfUtc
            && c.CloseTimeUtc - c.OpenTimeUtc == Interval && c.OpenTimeUtc.Ticks % Interval.Ticks == 0)
            .ToDictionary(c => c.OpenTimeUtc);
        var configurations = EvaluateNasdaqEndToEndResearchUseCase.SequenceConfigurations()
            .Where(c => c.SweepPolicy == M5SweepPolicy.SameCloseDiagnostic &&
                        c.FormationPolicy == M5SequenceFvgPolicy.FormationAfterConfirmation && c.Profile == M5FvgProfile.GeometryOnly)
            .ToArray();
        var arms = new List<NasdaqPivotScArm> { Run("ContextualV1", null, baseline, []) };
        foreach (var profile in M5StructuralPivotProfile.Initial)
        {
            var observations = baseline.EventSelections.Select(s => Observe(s, profile, tracking, closed)).ToArray();
            var comparisons = observations.Select(o => ToSequenceComparison(o, tracking.CutoffUtc)).ToArray();
            var variant = baseline with { Comparisons = comparisons, OutcomeGroups = [] };
            arms.Add(Run(FormattableString.Invariant($"PriorPivot-{profile.LeftBars}/{profile.RightBars}"), profile, variant, observations));
        }

        return new(sessionId, day, m5.ProviderId.Value, m5.Symbol.Value, asOfUtc, tracking.RangeStartUtc,
            tracking.PreparationUtc, provenance, origin, configurations, arms.AsReadOnly());

        NasdaqPivotScArm Run(string id, M5StructuralPivotProfile? profile, ContextualSwingScReport report,
            IReadOnlyList<NasdaqPivotScObservation> observations)
        {
            var sequence = new EvaluateM5ContextualSequenceUseCase().Execute(sessionId, report, m5, configurations);
            var m1Control = new EvaluateM1RealignmentCandidateUseCase().Execute(sequence, m1, Enum.GetValues<M1RealignmentProfile>());
            var downstream = CompareNasdaqOptionalFvgPathsUseCase.Compare(sequence, m1Control, m1);
            var paths = downstream.Comparisons.Select(row => new NasdaqPivotScPath(row.EpisodeId, row.Configuration.Id,
                row.FirstOutcome.ToString(), row.TriggerAnchored.AnchorUtc,
                row.TriggerAnchored.Triggers.Select(t => t.MarketEventId).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(),
                row.Profile.ToString(), row.TriggerAnchored.FirstRealignmentUtc, row.TriggerAnchored.MarketRealignmentId)).ToArray();
            int CountEpisodes(IEnumerable<ContextualSwingScComparison> comparisons) => comparisons
                .Select(row => (row.EventSelection.LiquidityReference.Id, row.EventSelection.PolicyId)).Distinct().Count();
            return new(id, profile?.LeftBars, profile?.RightBars, report.EventSelections.Count(row => row.Event is not null),
                CountEpisodes(report.Comparisons.Where(row => row.StructuralReference is not null)),
                CountEpisodes(report.Comparisons.Where(row => row.SubsequentSc is not null)), observations, paths, downstream.Summary);
        }
    }

    private static NasdaqPivotScObservation Observe(ContextualScEventSelection selection, M5StructuralPivotProfile profile,
        ContextualLiquidityTrackingResult tracking, IReadOnlyDictionary<DateTimeOffset, Candle> candles)
    {
        ContextualStructuralSelection? reference = null;
        IReadOnlyList<Candle> pivotWindow = [];
        var competing = tracking.CandleGroups.SingleOrDefault(group =>
            group.Candle.OpenTimeUtc == selection.Event?.Candle.OpenTimeUtc)?.PenetratedReferenceIds
            .Where(id => id != selection.LiquidityReference.Id).ToArray() ?? [];
        NasdaqPivotScObservation Result(NasdaqPivotScOutcome outcome, StructuralBodyCloseBreakResult? comparison = null,
            DateTimeOffset? missing = null) =>
            new(selection, profile.LeftBars, profile.RightBars, outcome, reference, pivotWindow, comparison, missing, competing);

        if (selection.Event is not { } sweep) return Result(NasdaqPivotScOutcome.NoEligibleSweep);
        var open = sweep.Candle.OpenTimeUtc;
        var prefix = new List<Candle>();
        for (var expected = tracking.PreparationUtc; expected < open; expected += Interval)
        {
            if (!candles.TryGetValue(expected, out var candle))
                return Result(NasdaqPivotScOutcome.MissingPreSweepCoverage, missing: expected);
            prefix.Add(candle);
        }

        var upper = !selection.LiquidityReference.HighSide;
        var pivot = StrictConfirmedPivots.Find(prefix, profile.LeftBars, profile.RightBars)
            .LastOrDefault(p => upper ? p.High : p.Low);
        if (pivot.Extreme is null) return Result(NasdaqPivotScOutcome.NoConfirmedPivot);

        var pivotIndex = prefix.FindIndex(c => c.OpenTimeUtc == pivot.Extreme.OpenTimeUtc);
        pivotWindow = prefix.Skip(pivotIndex - profile.LeftBars).Take(profile.LeftBars + profile.RightBars + 1).ToArray();
        var price = upper ? pivot.Extreme.High : pivot.Extreme.Low;
        reference = new(price, upper ? "High" : "Low", [pivot.Extreme], pivot.Extreme.CloseTimeUtc, pivot.ConfirmedAtUtc, open);
        var direction = upper ? StructuralBreakDirection.Upper : StructuralBreakDirection.Lower;
        var breaks = new StructuralBodyCloseBreakCalculator();
        foreach (var candle in prefix.Where(c => c.OpenTimeUtc >= pivot.ConfirmedAtUtc))
        {
            var stale = breaks.Evaluate(candle, price, direction);
            if (stale.IsConfirmed) return Result(NasdaqPivotScOutcome.StalePivot, stale);
        }

        var sameClose = breaks.Evaluate(sweep.Candle, price, direction);
        if (sameClose.IsConfirmed) return Result(NasdaqPivotScOutcome.SameSweepCloseUnresolved, sameClose);
        for (var expected = sweep.Candle.CloseTimeUtc; expected + Interval <= tracking.CutoffUtc; expected += Interval)
        {
            if (!candles.TryGetValue(expected, out var candle))
                return Result(NasdaqPivotScOutcome.MissingPostSweepCoverage, missing: expected);
            var result = breaks.Evaluate(candle, price, direction);
            if (result.IsConfirmed) return Result(NasdaqPivotScOutcome.Confirmed, result);
        }
        return Result(NasdaqPivotScOutcome.NoBreakByCutoff);
    }

    private static ContextualSwingScComparison ToSequenceComparison(NasdaqPivotScObservation observation, DateTimeOffset cutoff)
    {
        var sweep = observation.Sweep;
        var id = FormattableString.Invariant($"{sweep.LiquidityReference.Id}/{sweep.PolicyId}/{NasdaqPivotScResearchReport.ResearchId}/{observation.LeftBars}-{observation.RightBars}");
        var missing = observation.FirstMissingOpenUtc is { } gap && gap + Interval <= cutoff ? new[] { gap } : [];
        return new(id, sweep, NasdaqPivotScResearchReport.ResearchId, NasdaqPivotScResearchReport.ResearchVersion,
            FormattableString.Invariant($"{observation.LeftBars}/{observation.RightBars}"), NasdaqPivotScResearchReport.ResearchVersion,
            sweep.LiquidityReference.HighSide ? "DownwardResearchBreak" : "UpwardResearchBreak",
            observation.Outcome.ToString(), "Closed M5 prior-pivot experiment", observation.Reference, null,
            observation.Outcome == NasdaqPivotScOutcome.StalePivot ? observation.Comparison : null,
            observation.Outcome == NasdaqPivotScOutcome.SameSweepCloseUnresolved ? observation.Comparison : null,
            observation.Outcome == NasdaqPivotScOutcome.Confirmed ? observation.Comparison : null, null,
            observation.Outcome == NasdaqPivotScOutcome.MissingPreSweepCoverage ? missing : [],
            observation.Outcome == NasdaqPivotScOutcome.MissingPostSweepCoverage ? missing : []);
    }
}
