using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqNativeH4ShadowBar(Mt5NativeTimestamp Open, long ReceiptSequence,
    decimal OpenPrice, decimal High, decimal Low, decimal Close);

public sealed record NasdaqNativeH4ShadowEvent(string Kind, H4PivotKind ReferenceSide, decimal ReferencePrice,
    Mt5NativeTimestamp ReferenceOpen, Mt5NativeTimestamp ObservationOpen, Mt5NativeTimestamp? OriginalBreakoutOpen)
{
    public string Id => FormattableString.Invariant(
        $"{Kind}/{ReferenceSide}/{ReferencePrice:G29}/{ReferenceOpen.Raw}/{ObservationOpen.Raw}/{OriginalBreakoutOpen?.Raw}");
}

public sealed record NasdaqNativeH4ShadowProfile(string Profile, string Status, H4StructureClassification Classification,
    H4CausalContextState ContextState, IReadOnlyList<NasdaqNativeH4ShadowEvent> Events);

/// <summary>Native elapsed-time geometry only. Receipt cuts, rather than bar time, control input visibility.</summary>
public static class NasdaqNativeH4ShadowResearch
{
    public const string CandidateId = "EXP-NQ-H4-NATIVE-SHADOW-V1";
    private const int H4Seconds = 4 * 60 * 60;
    private const int HistorySeconds = 40 * 60 * 60;
    private static readonly Timeframe H4 = new(4, TimeframeUnit.Hour);
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");

    public static IReadOnlyList<NasdaqNativeH4ShadowProfile> Evaluate(
        IReadOnlyList<NasdaqNativeH4ShadowBar> bars, long cutSequence, bool nativeOrderAmbiguous)
    {
        if (cutSequence <= 0 || bars.Any(bar => bar.ReceiptSequence <= 0 || bar.ReceiptSequence > cutSequence))
            throw new ArgumentException("Native research bars must belong to the pinned receipt cut.");
        var profiles = H4PivotProfile.InitialResearchProfiles;
        if (bars.Count == 0)
            return Blocked("NoExactUsableH4Samples");
        var latest = bars.Max(bar => bar.Open.Raw);
        var start = checked(latest + H4Seconds - HistorySeconds);
        var ordered = bars.Where(bar => bar.Open.Raw >= start).OrderBy(bar => bar.Open.Raw).ToArray();
        if (nativeOrderAmbiguous || ordered.Zip(ordered.Skip(1)).Any(pair => pair.Second.Open.Raw - pair.First.Open.Raw < H4Seconds))
            return Blocked("NativeOrderAmbiguous");

        // The existing H4 geometry uses duration and ordering. Translate onto an anonymous elapsed axis
        // anchored at zero for that computation. Never export it or use it for sessions or availability.
        DateTimeOffset Coordinate(long raw) => DateTimeOffset.UnixEpoch.AddSeconds(raw - start);
        var native = ordered.ToDictionary(bar => Coordinate(bar.Open.Raw), bar => bar.Open);
        var series = new CandleSeries(Provider, Symbol, H4, ordered.Select(bar => new Candle(Provider, Symbol, H4,
            Coordinate(bar.Open.Raw), Coordinate(bar.Open.Raw + H4Seconds), bar.OpenPrice, bar.High, bar.Low, bar.Close, null)));
        return profiles.Select(profile =>
        {
            var snapshot = new EvaluateH4CausalContextResearchUseCase().Execute(
                new(series, Coordinate(start), Coordinate(latest + H4Seconds), profile, "MT5NativeElapsedCoordinates"),
                NasdaqH4FakeoutComparison.ReturnHorizon);
            var events = snapshot.ContextEvents.Select(item => new NasdaqNativeH4ShadowEvent(item.Kind.ToString(),
                item.Reference.Kind, item.Reference.Price, native[item.Reference.ExtremeOpenUtc],
                native[item.ObservationCandle.OpenTimeUtc],
                item.OriginalBreakoutOpenUtc is { } open ? native[open] : null));
            var wickfill = NasdaqH4WickfillResearch.Observe(snapshot).Where(item => item.Status == "FullWickReach")
                .Select(item => new NasdaqNativeH4ShadowEvent("WickfillFullRenewal", item.Breakout.Reference.Kind,
                    item.Breakout.Reference.Price, native[item.Breakout.Reference.ExtremeOpenUtc],
                    native[item.Renewal.OpenTimeUtc], native[item.Breakout.ObservationCandle.OpenTimeUtc]));
            return new NasdaqNativeH4ShadowProfile(profile.Id, snapshot.StructureEvidence.ReasonCode,
                snapshot.StructureEvidence.Classification, snapshot.ContextState,
                events.Concat(wickfill).DistinctBy(item => item.Id, StringComparer.Ordinal).ToArray());
        }).ToArray();

        NasdaqNativeH4ShadowProfile[] Blocked(string status) => profiles.Select(profile => new NasdaqNativeH4ShadowProfile(
            profile.Id, status, H4StructureClassification.InsufficientEvidence, H4CausalContextState.Unavailable, [])).ToArray();
    }
}
