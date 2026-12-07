using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Strategies.Nasdaq.Liquidity;
using MoneyWay.Domain.MarketData;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqHypothesisSupport(string Path, string Sha256, DateTimeOffset AvailableByUtc);

internal sealed record NasdaqHypothesisDecisionManifest(string Policy, int Version, string HypothesisId,
    Mt5TemporalSourceIdentity Source, DateOnly Date, DateTimeOffset FromUtc, DateTimeOffset ThroughUtc,
    int NativeMinusUtcSeconds, DateTimeOffset DeclaredUtc, DateTimeOffset SealedUtc, DateTimeOffset AsOfUtc,
    DateTimeOffset EffectivePreparationUtc, NasdaqHypothesisSupport[] Support, string Assumptions,
    string Limitations, string StrategyProfile, int StrategyProfileVersion, string IndependentReviewStatus,
    string HistoricalGridBasis, Mt5ReceiptPrefixBoundary Anchor, Mt5ReceiptPrefixBoundary Boundary);

internal sealed record NasdaqConditionalH1Session(string Session, DateTimeOffset StartUtc, DateTimeOffset EndUtc,
    int CandleCount, decimal? High, decimal? Low, IReadOnlyList<DateTimeOffset> HighOpens, IReadOnlyList<DateTimeOffset> LowOpens);

internal sealed record NasdaqHypothesisDecisionReport(NasdaqHypothesisDecisionManifest Manifest,
    string Status, string Reason, DateTimeOffset NominalPreparationUtc, string? PrefixManifestSha256,
    IReadOnlyList<NasdaqTemporalComparisonRule> Inputs, IReadOnlyList<NasdaqConditionalH1Session> H1Sessions)
{
    public string Schema => "moneyway.nasdaq-hypothesis-decision-report.v1";
    public string AvailabilityBasis => "ObservedReceiptLabelsAndDeclaredArtifactAvailability";
    public H4CausalContextObservation? H4Diagnostic { get; init; }
    public string StrategyEvaluation => "V2NotEvaluated";
    public bool ResearchOnly => true;
    public bool CanonicalReady => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public bool ExecutionReady => false;
    public bool IndependentDatasetQualified => false;
}

internal static class NasdaqHypothesisDecisionAdapter
{
    internal const string Policy = "EXP-NQ-HYPOTHESIS-PROSPECTIVE-DECISION-V1";

    // The command verifies the manifest and evidence bytes. A digest proves integrity, not when a file existed.
    internal static NasdaqHypothesisDecisionReport Evaluate(NasdaqHypothesisDecisionManifest manifest,
        Mt5ReceiptCutReport cut, IReadOnlyList<Mt5LocalReceiptLabel> journal, DateOnly date)
    {
        var h1 = NasdaqEvidenceCoverage.Timeframes["H1"];
        var provider = new MarketDataProviderId("oanda-global-markets-mt5-demo");
        var symbol = new MarketSymbol("US100");
        var calculator = new NasdaqSessionLiquidityCalculator();
        var windows = calculator.CalculateExplicitSessions(new(provider, symbol, h1, []), date, manifest.AsOfUtc.ToUniversalTime());
        var nominal = windows.Single(session => session.Session == "London").EndUtc;
        var h4Start = nominal.AddHours(-40);
        var effective = manifest.EffectivePreparationUtc;
        NasdaqHypothesisDecisionReport Block(string reason, IReadOnlyList<NasdaqTemporalComparisonRule>? inputs = null) =>
            new(manifest, "Abstained", reason, nominal, cut.PrefixManifestSha256, inputs ?? [], []);

        if (manifest.Policy != Policy || manifest.Version != 1 ||
            manifest.StrategyProfile != NasdaqClosureAwareInventory.ProfileId || manifest.StrategyProfileVersion != 2 ||
            manifest.IndependentReviewStatus != "Pending" || string.IsNullOrWhiteSpace(manifest.HypothesisId) ||
            string.IsNullOrWhiteSpace(manifest.Assumptions) || string.IsNullOrWhiteSpace(manifest.Limitations))
            return Block("UnsupportedResearchManifest");
        if (manifest.Source != Mt5ReceiptCutDiagnostic.SupportedSource || cut.ExpectedSource != manifest.Source ||
            manifest.Date != date || cut.Anchor != manifest.Anchor || cut.Boundary != manifest.Boundary ||
            manifest.NativeMinusUtcSeconds is < -50400 or > 50400 ||
            !Utc(manifest.FromUtc) || !Utc(manifest.ThroughUtc) || manifest.FromUtc > h4Start ||
            manifest.ThroughUtc < manifest.AsOfUtc)
            return Block("HypothesisOutsideDeclaredScope");
        if (NasdaqTradingWindowAlignment.Evaluate(effective, effective) is not
            { PreparationPhase: NasdaqPreparationClockPhase.PreparationPhase, PreparationUtc: { } scheduled } ||
            scheduled != nominal || !Utc(manifest.AsOfUtc) || effective > manifest.AsOfUtc)
            return Block("NominalPreparationUnavailable");
        if (!Utc(manifest.DeclaredUtc) || !Utc(manifest.SealedUtc) || manifest.DeclaredUtc > manifest.SealedUtc ||
            manifest.SealedUtc > effective || manifest.Support is not { Length: >= 1 and <= 16 } ||
            manifest.Support.Any(item => item is null || !Utc(item.AvailableByUtc) || item.AvailableByUtc > manifest.SealedUtc))
            return Block("HypothesisOrSupportNotAvailableByPreparation");
        if (manifest.HistoricalGridBasis != "AssumedConstantOffsetForDeclaredInterval")
            return Block("HistoricalGridMissingOrTransitionUnresolved");
        if (cut.Anchor is null || cut.Boundary.Sequence <= cut.Anchor.Sequence || cut.PrefixManifestSha256 is null ||
            cut.CutLocalReceiptClockLabel is not { Offset.Ticks: 0 } frontier || frontier > manifest.AsOfUtc ||
            NasdaqMt5ReceiptResearch.ScopeBlockers(cut, journal, date).Count != 0 ||
            NasdaqProspectiveShadowResearch.HasProtectedHistory(cut, date))
            return Block("VerifiedDevelopmentPrefixRequired");

        // Reuse the comparator's exact slot and first historical receipt checks at the preparation cut.
        var discovery = journal.Where(row => row.Sequence > cut.Anchor.Sequence && row.Sequence <= cut.Boundary.Sequence)
            .ToLookup(row => (row.Sequence, row.Sha256, row.ObservedAtHostUtcCandidate));
        if (cut.Samples.Any(sample => sample.Timeframe is "H1" or "H4" &&
            sample.LocalReceiptClockLabel is { } label && label <= effective &&
            discovery[(sample.FirstUsableHistorical.Receipt.Sequence, sample.FirstUsableHistorical.Receipt.RecordSha256, label)].Count() != 1))
            return Block("PreparationObservationBindingInvalid");

        var hypothesis = new NasdaqTemporalHypothesis(manifest.HypothesisId, manifest.NativeMinusUtcSeconds,
            manifest.FromUtc, manifest.ThroughUtc, manifest.Support[0].Sha256, manifest.Assumptions);
        var projected = NasdaqTemporalInterpretationComparator.Project(hypothesis, cut,
            [.. windows.Select(window => new NasdaqTemporalComparisonWindow(window.Session, "H1",
                window.StartUtc, window.EndUtc)), new("H4Preparation", "H4", h4Start, nominal)],
            effective < frontier ? effective : frontier);
        if (cut.Samples.Any(sample => sample.Timeframe is "H1" or "H4" &&
            sample.LocalReceiptClockLabel is { } label && label <= effective &&
            projected.Rules.Any(rule => CrossesWindow(sample, rule.Window))))
            return Block("PreparationCandleMembershipAmbiguous", projected.Rules);

        var h1Rules = projected.Rules.Where(rule => rule.Window.Timeframe == "H1").ToArray();
        if (h1Rules.Any(rule => !rule.Complete))
            return Block("H1StrictCoverageUnresolved_NoClosureQualification", projected.Rules);

        var sessions = calculator.CalculateExplicitSessions(Series(h1, h1Rules), date, effective)
            .Select(session => new NasdaqConditionalH1Session(session.Session, session.StartUtc, session.EndUtc,
                session.SourceCandles.Count, session.High, session.Low, session.HighCandles.Select(bar => bar.OpenTimeUtc).ToArray(),
                session.LowCandles.Select(bar => bar.OpenTimeUtc).ToArray())).ToArray();
        var h4 = projected.Rules.Single(rule => rule.Window.Timeframe == "H4");
        var diagnostic = h4.Complete ? new EvaluateH4CausalContextResearchUseCase().Execute(
            new(Series(NasdaqEvidenceCoverage.Timeframes["H4"], [h4]), h4Start, nominal,
                H4PivotProfile.InitialResearchProfiles[0], Policy), EvaluateNasdaqEndToEndResearchUseCase.H4ContextHorizons[0]) : null;
        return new(manifest, "ConditionalH1InventoryEvaluated",
            diagnostic is null ? "H4WarmupIncomplete_V2NotEvaluated" : "V2RequiresQualifiedScheduleGridAndLiveReplay",
            nominal, cut.PrefixManifestSha256, projected.Rules, sessions) { H4Diagnostic = diagnostic };

        bool CrossesWindow(Mt5ReceiptCutSample sample, NasdaqTemporalComparisonWindow window)
        {
            if (sample.Timeframe != window.Timeframe) return false;
            var start = window.FromUtc.ToUnixTimeSeconds() + hypothesis.OffsetSeconds;
            var end = window.ToUtc.ToUnixTimeSeconds() + hypothesis.OffsetSeconds;
            var period = (long)NasdaqEvidenceCoverage.Duration(NasdaqEvidenceCoverage.Timeframes[window.Timeframe]).TotalSeconds;
            var open = sample.OpenTimeNative.Raw;
            return open > start - period && open < end && (open - start) % period != 0;
        }

        CandleSeries Series(Timeframe frame, IReadOnlyList<NasdaqTemporalComparisonRule> rules) =>
            new(provider, symbol, frame, rules.SelectMany(rule => rule.Members).Select(bar =>
            {
                var price = bar.Values.ExactOhlc()!.Value;
                return new Candle(provider, symbol, frame, bar.ModeledOpen, bar.ModeledClose,
                    price.Open, price.High, price.Low, price.Close, null);
            }).OrderBy(bar => bar.OpenTimeUtc));
    }

    private static bool Utc(DateTimeOffset value) => value != default && value.Offset == TimeSpan.Zero;
}
