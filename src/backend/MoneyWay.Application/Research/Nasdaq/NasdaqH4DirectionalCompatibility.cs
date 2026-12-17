using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum H4Compatibility
{
    DirectionSupported, DirectionContradicted, DirectionIndeterminate, ConflictingEvidence,
    InsufficientCoverage, InsufficientSpecification
}

public enum H4ClockBasis { DecemberReceiptPlusTwo, DevelopmentNominalPlusThree }
public enum H4DiagnosticHistory { NativeShadow, LatestClosedPreparation, ContinuousEpisode }

public sealed record NasdaqH4Source(long NativeOpen, NasdaqObservedCandle Observation);
public sealed record NasdaqH4DirectionProbe(H4ResearchDirection Direction, DateTimeOffset AvailableAtUtc, string EvidenceId)
{
    public static NasdaqH4DirectionProbe? FromConfirmation(CrossingM5Binding binding)
    {
        if (binding is not { Order: CrossingM5Order.CrossingBeforeConfirmation, Reference: { } level,
                ConfirmationSupportingCutUtc: { } at, Claims: { Count: > 0 } claims }) return null;
        var expected = level.HighSide ? M5FvgDirection.Bearish : M5FvgDirection.Bullish;
        if (claims.Any(c => !c.Verified || c.Direction != expected || c.ConfirmedAtUtc > at)) return null;
        return new(level.HighSide ? H4ResearchDirection.Sell : H4ResearchDirection.Buy, at,
            string.Join("|", claims.Select(c => c.Id)));
    }
}

public sealed record NasdaqH4DirectionProfile(H4CausalContextObservation Evidence,
    NasdaqPersistentH4Decision Persistent, NasdaqH4WickfillAssessment Wickfill,
    NasdaqH4ScenarioAssessment Retained, IReadOnlyList<NasdaqH4WickfillContextSequence> RenewalHistory,
    IReadOnlyList<NasdaqH4FakeoutContextCandidate> ReturnHistory)
{
    public IEnumerable<H4ResearchDirection> Directions =>
        new[] { Evidence.ConfirmedStructureDirection, Evidence.ContextAlignedDirection, Persistent.Direction,
            Wickfill.Scenario.Decision.Direction, Retained.Decision.Direction }.OfType<H4ResearchDirection>().Distinct();
}

public sealed record NasdaqH4DirectionReport(DateTimeOffset AsOfUtc, H4ClockBasis Clock, H4DiagnosticHistory History, string Provenance,
    DateTimeOffset ExpectedCloseUtc, int RequiredBars, IReadOnlyList<NasdaqH4Source> Sources,
    IReadOnlyList<NasdaqH4DirectionProfile> Profiles, NasdaqH4DirectionProbe? Probe, string? Blocker)
{
    public string CandidateId => "EXP-NQ-CAUSAL-H4-DIRECTIONAL-COMPATIBILITY-V1";
    public DateTimeOffset? AvailableByUtc => Sources.Count == 0 ? null : Sources.Max(r => r.Observation.AvailableAtUtc);
    public bool ExactCloseAvailable => Blocker is null && ExpectedCloseUtc == AsOfUtc;
    public H4ResearchDirection[] Directions => Profiles.SelectMany(p => p.Directions).Distinct().ToArray();
    public H4Compatibility Compatibility => Blocker is not null ? H4Compatibility.InsufficientCoverage :
        NasdaqH4DirectionalCompatibility.Compare(Directions, Probe?.Direction);
    public H4Compatibility StrategicEligibility => H4Compatibility.InsufficientSpecification;
    public bool HumanValidationRequired => true;
    public bool GrantsStrategicProgression => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool AuthenticatedAvailability => false;
}

public static class NasdaqH4DirectionalCompatibility
{
    private static readonly Timeframe H4 = new(4, TimeframeUnit.Hour);
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");

    internal static H4Compatibility Compare(IEnumerable<H4ResearchDirection> directions, H4ResearchDirection? probe)
    {
        var distinct = directions.Distinct().ToArray();
        if (distinct.Length > 1) return H4Compatibility.ConflictingEvidence;
        if (distinct.Length == 0) return H4Compatibility.DirectionIndeterminate;
        if (probe is null) return H4Compatibility.InsufficientSpecification;
        return distinct[0] == probe ? H4Compatibility.DirectionSupported : H4Compatibility.DirectionContradicted;
    }

    // The native shadow uses ten closed slots. Latest-closed preparation keeps only full
    // slots inside the original forty-hour preparation interval, even on an off-grid clock.
    public static NasdaqH4DirectionReport Evaluate(DateTimeOffset asOfUtc, H4ClockBasis clock,
        IEnumerable<NasdaqH4Source> input, string provenance, NasdaqH4DirectionProbe? probe = null,
        bool preparationWindow = false) =>
        EvaluateCore(asOfUtc, clock, input, provenance, probe, preparationWindow, null);

    internal static NasdaqH4DirectionReport EvaluateCore(DateTimeOffset asOfUtc, H4ClockBasis clock,
        IEnumerable<NasdaqH4Source> input, string provenance, NasdaqH4DirectionProbe? probe,
        bool preparationWindow, DateTimeOffset? episodeStart)
    {
        if (asOfUtc.Offset != TimeSpan.Zero || !Enum.IsDefined(clock) || string.IsNullOrWhiteSpace(provenance))
            throw new ArgumentException("An explicit UTC cutoff, clock and provenance are required.");
        var offset = clock == H4ClockBasis.DecemberReceiptPlusTwo ? 2 : 3;
        var native = asOfUtc.AddHours(offset);
        var end = DateTimeOffset.FromUnixTimeSeconds(native.ToUnixTimeSeconds() / 14400 * 14400).AddHours(-offset);
        var history = preparationWindow ? H4DiagnosticHistory.LatestClosedPreparation :
            episodeStart.HasValue ? H4DiagnosticHistory.ContinuousEpisode : H4DiagnosticHistory.NativeShadow;
        var required = preparationWindow && end != asOfUtc ? 9 : 10;
        var start = end.AddHours(-4 * required);
        if (episodeStart is { } earlier && earlier < start)
        {
            start = earlier;
            required = (int)((end - start).Ticks / TimeSpan.FromHours(4).Ticks);
        }
        var visible = input.Where(r => r.Observation.AvailableAtUtc <= asOfUtc &&
                r.Observation.Candle.CloseTimeUtc <= asOfUtc && r.Observation.Candle.CloseTimeUtc > start)
            .OrderBy(r => r.NativeOpen).ToArray();
        var candidate = probe is not null && probe.AvailableAtUtc <= asOfUtc && probe.AvailableAtUtc.Offset == TimeSpan.Zero &&
            Enum.IsDefined(probe.Direction) && !string.IsNullOrWhiteSpace(probe.EvidenceId) ? probe : null;
        NasdaqH4DirectionReport Result(string? blocker, NasdaqH4DirectionProfile[] profiles) =>
            new(asOfUtc, clock, history, provenance, end, required, visible, profiles, candidate, blocker);

        foreach (var source in visible)
        {
            var row = source.Observation;
            var c = row.Candle;
            if (c.ProviderId != Provider || c.Symbol != Symbol || c.Timeframe != H4 ||
                row.AvailableAtUtc.Offset != TimeSpan.Zero || row.AvailableAtUtc < c.CloseTimeUtc ||
                string.IsNullOrWhiteSpace(row.EvidenceId)) return Result("InvalidH4Source", []);
            if (source.NativeOpen % 14400 != 0 || c.OpenTimeUtc.AddHours(offset).ToUnixTimeSeconds() != source.NativeOpen
                || c.OpenTimeUtc.Ticks % TimeSpan.TicksPerSecond != 0
                || c.CloseTimeUtc != c.OpenTimeUtc.AddHours(4)) return Result("InvalidNativeH4Boundary", []);
        }
        if (visible.Length != required || visible.Where((r, i) =>
                r.Observation.Candle.OpenTimeUtc != start.AddHours(4 * i)).Any())
            return Result("MissingH4Slots", []);

        var series = new CandleSeries(Provider, Symbol, H4, visible.Select(r => r.Observation.Candle));
        var profiles = H4PivotProfile.InitialResearchProfiles.Select(profile =>
        {
            var request = new H4MarketStructureRequest(series, start, end, profile, provenance);
            var evaluator = new EvaluateH4CausalContextResearchUseCase();
            var evidence = evaluator.Execute(request, NasdaqH4FakeoutComparison.ReturnHorizon);
            var persistent = CompareNasdaqH4LiquidityUseCase.AssessPreparation(
                evaluator.Execute(request, EvaluateNasdaqEndToEndResearchUseCase.H4ContextHorizons[0]));
            var wick = NasdaqH4WickfillResearch.Assess(evidence, NasdaqH4ScenarioResearch.AssessFakeout(evidence));
            var renewal = NasdaqH4WickfillContextResearch.Assess(evidence, wick);
            var retained = NasdaqH4FakeoutContextResearch.Assess(evidence, renewal.Scenario);
            return new NasdaqH4DirectionProfile(evidence, persistent, wick, retained.Scenario,
                renewal.Sequences, retained.Candidates);
        }).ToArray();
        return Result(null, profiles);
    }
}
