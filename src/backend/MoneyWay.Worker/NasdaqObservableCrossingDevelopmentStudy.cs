using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Strategies.Nasdaq.Liquidity;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Worker;

internal static class NasdaqObservableCrossingDevelopmentStudy
{
    internal static object Create(NasdaqRetrospectiveScope scope, NasdaqRetrospectiveDevelopmentCommand.Packet packet,
        string packetSha256, IReadOnlyList<int> clockOffsets, bool causalCrossings = false)
    {
        return new
        {
            Schema = causalCrossings ? "moneyway.nasdaq-causal-liquidity-m5-development.v1"
                : "moneyway.nasdaq-observable-liquidity-crossings-development.v1",
            NasdaqObservableLiquidityCrossingCandidate.CandidateId,
            PacketSha256 = packetSha256,
            scope.DatasetId, packet.Provider, packet.Server, packet.Symbol, packet.Exposure, packet.ClockRepresentation,
            AvailabilityModel = "NominalBarCloseResearchOnly",
            AuthenticatedTemporalAvailability = false,
            CanonicalAdmissionPermitted = false,
            OperationalSignal = false,
            SourceInventory = packet.Frames.Select(frame => new { frame.Timeframe, frame.OriginalSha256, frame.MetadataSha256, Count = frame.Bars.Length }),
            Hypotheses = clockOffsets.Order().Select(CompareOffset).ToArray()
        };

        object CompareOffset(int offset)
        {
            var series = packet.Frames.Where(frame => frame.Timeframe != "H4").ToDictionary(frame => frame.Timeframe,
                frame => NasdaqRetrospectiveDevelopmentCommand.Project(frame, offset, scope), StringComparer.Ordinal);
            return new
            {
                OffsetHours = offset,
                Sessions = scope.Sessions.Order().Select(date => causalCrossings
                    ? NasdaqCausalLiquidityM5Study.Compare(date, series, packetSha256, offset)
                    : CompareSession(date, series, offset)).ToArray()
            };
        }
    }

    private static object CompareSession(DateOnly date, IReadOnlyDictionary<string, CandleSeries> series, int offset)
    {
        var preparation = NasdaqRetrospectiveScope.Preparation(date);
        var windowStart = preparation.AddMinutes(30);
        var cutoff = preparation.AddMinutes(210);
        var h1 = series["H1"];
        var windows = new NasdaqSessionLiquidityCalculator().CalculateExplicitSessions(h1, date, preparation);
        var inventoryComplete = windows.All(window => window.IsComplete);
        var levels = windows.SelectMany(window => new[]
        {
            (Id: window.Session == "Asia" ? "AH" : "LH", Price: window.High, HighSide: true),
            (Id: window.Session == "Asia" ? "AL" : "LL", Price: window.Low, HighSide: false)
        }).ToArray();
        var opening = inventoryComplete ? series["M1"].Candles.FirstOrDefault(bar => bar.OpenTimeUtc == windowStart) : null;
        var report = inventoryComplete ? NasdaqObservableLiquidityCrossingCandidate.Compare(
            h1.ProviderId, h1.Symbol, windowStart, cutoff, cutoff,
            levels.Select(level => new NasdaqLiquidityLevel(level.Id, level.Price!.Value, level.HighSide)).ToArray(),
            series["M1"].Candles.Concat(series["M5"].Candles)
                .Where(bar => bar.OpenTimeUtc >= preparation.AddHours(-6) && bar.CloseTimeUtc <= cutoff)
                .Select(bar => new NasdaqObservedCandle(bar, bar.CloseTimeUtc,
                    FormattableString.Invariant($"{bar.Timeframe}/{bar.OpenTimeUtc.AddHours(offset).ToUnixTimeSeconds()}"))), []) : null;

        return new
        {
            Date = date, WindowStartUtc = windowStart, AsOfUtc = cutoff, InventoryComplete = inventoryComplete,
            H1Coverage = windows.Select(window => new { window.Session, window.CoverageStatus }),
            CompleteWindowCoverage = report?.BaselineEvidence.CompleteWindowCoverage,
            M1M5AggregationMatches = report?.BaselineEvidence.M1M5AggregationMatches,
            References = levels.Select((level, index) => new
            {
                level.Id, level.Price, level.HighSide,
                OpeningRelationship = OpeningSide(opening, level.Price, level.HighSide),
                PriorExceedance = First(report?.Contrasts[index], NasdaqLiquidityPriceRelation.PreWindowExceedance),
                E2 = Point(report?.Contrasts[index].Evidence.FirstE2M5Penetration),
                Crossing = Point(report?.Contrasts[index].FirstDemonstratedCrossing?.Evidence),
                ContinuedIntervals = Count(report?.Contrasts[index], NasdaqLiquidityPriceRelation.ContinuedPenetration),
                AmbiguousIntervals = Count(report?.Contrasts[index], NasdaqLiquidityPriceRelation.IntraminuteOrderUnresolved),
                FirstContinuation = First(report?.Contrasts[index], NasdaqLiquidityPriceRelation.ContinuedPenetration),
                FirstAmbiguous = First(report?.Contrasts[index], NasdaqLiquidityPriceRelation.IntraminuteOrderUnresolved),
                DemonstratedCrossingIntervals = report?.Contrasts[index].DemonstratedCrossingIntervals,
                B = report?.Contrasts[index].RequireCrossing,
                C = report?.Contrasts[index].RequireCrossingAndExcludeObservedPreWindowExceedance
            }).ToArray()
        };
    }

    private static string OpeningSide(Candle? opening, decimal? price, bool high)
    {
        if (opening is null || price is null) return "Unavailable";
        if (opening.Open == price) return "Equal";
        return (opening.Open > price) == high ? "Beyond" : "Opposite";
    }

    private static object? First(NasdaqObservableCrossingContrast? contrast, NasdaqLiquidityPriceRelation relation) =>
        Point(contrast?.Evidence.Observations.FirstOrDefault(row => row.Relation == relation)?.Evidence);

    private static int? Count(NasdaqObservableCrossingContrast? contrast, NasdaqLiquidityPriceRelation relation) =>
        contrast?.Evidence.Observations.Count(row => row.Relation == relation);

    private static object? Point(NasdaqObservedCandle? point) => point is null ? null : new
    {
        point.EvidenceId, point.Candle.OpenTimeUtc, point.Candle.CloseTimeUtc,
        point.Candle.Open, point.Candle.High, point.Candle.Low, point.Candle.Close,
        NominalAvailableAtUtc = point.AvailableAtUtc,
        FirstVerifiedAvailabilityUtc = (DateTimeOffset?)null
    };
}
