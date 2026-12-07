using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Strategies.Nasdaq.Liquidity;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Worker;

internal sealed record NasdaqConditionalBar(long NativeOpen, Candle Candle);
internal sealed record NasdaqConditionalWindow(string Rule, int Required, NasdaqConditionalBar[] Bars,
    DateTimeOffset[] Missing, bool Complete);
internal sealed record NasdaqConditionalH4(DateTimeOffset? LastCloseUtc, TimeSpan? Age, NasdaqPersistentH4Decision? Decision);
internal sealed record NasdaqConditionalH1Observation(int OffsetHours, string Result, string? Blocker,
    NasdaqConditionalWindow[] H1, NasdaqConditionalWindow M5, NasdaqConditionalWindow M1,
    IReadOnlyList<NasdaqLiquidityInventoryDecision> References, IReadOnlyList<NasdaqLiquidityResearchProgress> Paths,
    IReadOnlyList<NasdaqDownstreamPath> Evidence, NasdaqConditionalH4 H4)
{
    internal IReadOnlyDictionary<string, NasdaqDownstreamGeometry> Geometry { get; init; } =
        new Dictionary<string, NasdaqDownstreamGeometry>();
}
internal sealed record NasdaqConditionalAgreement(string Status, string? FirstDivergence, bool Abstained);
internal sealed record NasdaqConditionalH1Cut(DateOnly Date, DateTimeOffset AsOfUtc, NasdaqConditionalAgreement Agreement,
    NasdaqConditionalH1Observation[] Observations);

internal static class NasdaqConditionalH1Decision
{
    internal const string Id = "EXP-NQ-CONDITIONAL-H1-DECISION-V1";
    internal const string OctoberPacket = "6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b";

    internal static NasdaqConditionalH1Observation Evaluate(DateOnly date, DateTimeOffset cutoff, int offset,
        IReadOnlyList<CandleSeries> sources)
    {
        var preparation = NasdaqRetrospectiveScope.Preparation(date);
        if (cutoff.Offset != TimeSpan.Zero || cutoff < preparation || cutoff > preparation.AddMinutes(210))
            throw new ArgumentException("A conditional decision requires a bounded retrospective UTC cut.");
        var hourly = sources.Single(source => source.Timeframe == NasdaqEvidenceCoverage.Timeframes["H1"]);
        var sessions = new NasdaqSessionLiquidityCalculator().CalculateExplicitSessions(hourly, date, preparation);
        var h1 = sessions.Select(session => Window(session.Session, "H1", session.StartUtc, session.EndUtc)).ToArray();
        var london = sessions.Single(session => session.Session == "London").StartUtc;
        var m5 = Window("LondonThroughCut", "M5", london, cutoff);
        var m1 = Window("LondonThroughCut", "M1", london, cutoff);
        var h4Start = preparation.AddHours(-40);
        var lastH4 = sources.Single(source => source.Timeframe == NasdaqEvidenceCoverage.Timeframes["H4"]).Candles
            .LastOrDefault(bar => bar.OpenTimeUtc >= h4Start && bar.CloseTimeUtc <= preparation)?.CloseTimeUtc;
        var h4 = new NasdaqConditionalH4(lastH4, preparation - lastH4, null);
        if (sessions.Any(session => !session.IsComplete) || h1.Any(window => !window.Complete))
            return Block("RequiredH1InventoryUnavailable_NoQuoteClosureWaiver");
        if (!m5.Complete || !m1.Complete)
            return Block("RequiredLowerTimeframeCoverageUnavailable");

        var prefix = sources.Select(source =>
        {
            var frame = source.Timeframe;
            var start = frame == hourly.Timeframe ? sessions[0].StartUtc :
                frame == NasdaqEvidenceCoverage.Timeframes["H4"] ? h4Start : london;
            var end = frame == hourly.Timeframe || frame == NasdaqEvidenceCoverage.Timeframes["H4"] ? preparation : cutoff;
            return new CandleSeries(source.ProviderId, source.Symbol, frame,
                source.Candles.Where(bar => bar.OpenTimeUtc >= start && bar.CloseTimeUtc <= end));
        }).ToArray();

        var replay = new CompareNasdaqH4LiquidityUseCase().ComparePreparation(
            new(Id, date, cutoff, prefix, h4Start, "NominalBarCloseResearchOnly"));
        var control = replay.Baseline.Arms.Single(arm => arm.Id == "CompleteH1Inventory");
        var latest = replay.LatestClosedArms.Single(arm => arm.Id == H4PivotProfile.InitialResearchProfiles[0].Id);
        var episodeIds = control.Paths.Select(path => path.EpisodeId).ToHashSet(StringComparer.Ordinal);
        return new(offset, control.Realignments > 0 ? "RealignmentObserved" : "NoEligibleRealignment", null, h1, m5, m1,
            control.Inventory, control.Paths, replay.Baseline.DocumentaryPaths.Where(path => episodeIds.Contains(path.EpisodeId)).ToArray(),
            h4 with { Decision = latest.H4 }) { Geometry = replay.Baseline.GeometryByMarketRealignmentId };

        NasdaqConditionalH1Observation Block(string reason) =>
            new(offset, "NotEvaluated", reason, h1, m5, m1, [], [], [], h4);

        NasdaqConditionalWindow Window(string rule, string frame, DateTimeOffset from, DateTimeOffset through)
        {
            var timeframe = NasdaqEvidenceCoverage.Timeframes[frame];
            var period = NasdaqEvidenceCoverage.Duration(timeframe);
            var count = (int)((through - from).Ticks / period.Ticks);
            var expected = Enumerable.Range(0, count).Select(i => from.AddTicks(i * period.Ticks)).ToHashSet();
            var candles = sources.Single(source => source.Timeframe == timeframe).Candles
                .Where(bar => bar.OpenTimeUtc < through && bar.CloseTimeUtc > from && bar.CloseTimeUtc <= through)
                .Select(bar => new NasdaqConditionalBar(bar.OpenTimeUtc.AddHours(offset).ToUnixTimeSeconds(), bar)).ToArray();
            var missing = expected.Except(candles.Select(bar => bar.Candle.OpenTimeUtc)).Order().ToArray();
            return new(rule, count, candles, missing, missing.Length == 0 && candles.Length == count &&
                candles.All(bar => expected.Contains(bar.Candle.OpenTimeUtc) && bar.Candle.CloseTimeUtc - bar.Candle.OpenTimeUtc == period));
        }
    }

    internal static NasdaqConditionalAgreement Compare(IReadOnlyList<NasdaqConditionalH1Observation> observations)
    {
        if (observations.Count == 0 || observations.Select(arm => arm.OffsetHours).Distinct().Count() != observations.Count)
            throw new ArgumentException("One observation per distinct declared offset is required.");
        var first = observations[0];
        var others = observations.Skip(1).ToArray();
        // Compare ordered content rather than counts or reference equality of list instances.
        bool Differs<T>(Func<NasdaqConditionalH1Observation, T> select) =>
            others.Any(other => JsonSerializer.Serialize(select(first)) != JsonSerializer.Serialize(select(other)));

        var divergence = Differs(arm => arm.H1) ? "H1SessionMembershipOrCoverage"
            : Differs(arm => arm.References) ? "H1LiquidityReferences"
            : Differs(arm => arm.M5) ? "M5ClosedInputs"
            : Differs(arm => arm.M1) ? "M1ClosedInputs"
            : Differs(arm => arm.Paths.Select(path => new { path.TakeId, path.TakeAtUtc }).ToArray()) ? "LiquidityTake"
            : Differs(arm => arm.Paths.Select(path => new { path.TriggerMarketEventIds, path.TriggerAtUtc }).ToArray()) ? "M5Trigger"
            : Differs(arm => arm.Paths) || Differs(arm => arm.Evidence) ? "DownstreamIdentityOrderOrRuleOutcome"
            : Differs(arm => arm.Result) ? "Decision" : null;
        if (observations.Any(arm => arm.Blocker is not null))
            return new("InsufficientEvidence", divergence, true);
        if (divergence is not null)
            return new("Divergent", divergence, true);
        return new(observations.Count == 1 ? "Conditional" : "Invariant", null,
            observations.All(arm => arm.Result != "RealignmentObserved"));
    }
}
