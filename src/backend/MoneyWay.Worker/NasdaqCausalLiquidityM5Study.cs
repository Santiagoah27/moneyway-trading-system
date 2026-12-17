using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Strategies.Nasdaq.Liquidity;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Worker;

internal static class NasdaqCausalLiquidityM5Study
{
    private static readonly M5SequenceConfiguration Configuration = new(M5SweepPolicy.StrictAfterSweep,
        M5SequenceWindowPolicy.WindowEventOnly, M5SequenceFvgPolicy.FormationSequenceAfterConfirmation,
        M5FvgProfile.MiddleCloseConfirmation, NasdaqTradingWindowAlignment.Opening, NasdaqTradingWindowAlignment.Closing);

    internal static object Compare(DateOnly date, IReadOnlyDictionary<string, CandleSeries> series, string packetSha256, int offset)
    {
        var preparation = NasdaqRetrospectiveScope.Preparation(date);
        var london = preparation.AddHours(-6);
        var opening = preparation.AddMinutes(30);
        var deadline = preparation.AddMinutes(210);
        var h1 = Slice(series["H1"], preparation.AddHours(-15), preparation);
        var m1 = Slice(series["M1"], london, deadline);
        var m5 = Slice(series["M5"], london, deadline);
        var windows = new NasdaqSessionLiquidityCalculator().CalculateExplicitSessions(h1, date, preparation);
        bool inventoryComplete = windows.All(window => window.IsComplete);
        var provenance = FormattableString.Invariant($"{packetSha256}/causal-crossing-m5/offset-{offset}");
        var request = new NasdaqConditionalLifecycleRequest(date, deadline, h1, m5, m1, provenance);
        var v2 = new NasdaqConditionalH1LifecycleProjectorV2().Project(request);
        var v3 = new NasdaqConditionalH1LifecycleProjectorV3().Project(request);
        var profiles = windows.SelectMany(window =>
        {
            var prefix = window.Session == "Asia" ? "A" : "L";
            return new[] { (Id: prefix + "H", Price: window.High, High: true), (Id: prefix + "L", Price: window.Low, High: false) };
        }).ToArray();
        bool londonContinuous = m1.Candles.Count(bar => bar.CloseTimeUtc <= opening) == (opening - london).TotalMinutes &&
            m5.Candles.Count(bar => bar.CloseTimeUtc <= opening) == (opening - london).TotalMinutes / 5;
        var a = new NasdaqObservedCandle?[profiles.Length];
        var b = new NasdaqLiquidityObservation?[profiles.Length];
        var triggers = new M5SequenceConfirmation[]?[profiles.Length];
        var triggerCuts = new DateTimeOffset?[profiles.Length];
        var scStatuses = new string[]?[profiles.Length];
        NasdaqObservableLiquidityCrossingReport? report = null;
        if (inventoryComplete && londonContinuous)
        {
            var levels = profiles.Select(level => new NasdaqLiquidityLevel(level.Id, level.Price!.Value, level.High)).ToArray();
            var observations = m1.Candles.Concat(m5.Candles).Select(bar => new NasdaqObservedCandle(bar, bar.CloseTimeUtc,
                FormattableString.Invariant($"{bar.Timeframe}/{bar.OpenTimeUtc.AddHours(offset).ToUnixTimeSeconds()}"))).ToArray();
            for (var cut = opening.AddMinutes(1); cut <= deadline; cut = cut.AddMinutes(1))
            {
                report = NasdaqObservableLiquidityCrossingCandidate.Compare(m1.ProviderId, m1.Symbol,
                    opening, deadline, cut, levels, observations, []);
                if (!report.BaselineEvidence.M1M5AggregationMatches) continue;
                for (var i = 0; i < profiles.Length; i++)
                {
                    a[i] ??= report.Contrasts[i].Evidence.FirstE2M5Penetration;
                    b[i] ??= report.Contrasts[i].FirstDemonstratedCrossing;
                }
                if (cut >= deadline || cut.Minute % 5 != 0 ||
                    !Enumerable.Range(0, profiles.Length).Any(i => a[i] is not null && triggers[i] is null)) continue;

                var contextual = new CompareContextualSwingScUseCase().Execute(h1, m5, date, london, cut,
                    M5ResearchDataOrigin.RetrospectiveDocumentary, provenance);
                var selections = contextual.EventSelections.Where(item => item.PolicyId == CompareContextualSwingScUseCase.EventPolicyId("E2")
                    && item.Event is not null).ToArray();
                var filtered = contextual with
                {
                    EventSelections = selections,
                    Comparisons = contextual.Comparisons.Where(item => selections.Contains(item.EventSelection)).ToArray()
                };
                var sequences = new EvaluateM5ContextualSequenceUseCase().Execute(provenance, filtered, m5, [Configuration]);
                foreach (var result in sequences.Results)
                {
                    var selection = result.Episode.Selection;
                    var index = Array.FindIndex(profiles, profile => profile.Id == selection.LiquidityReference.Category);
                    if (index < 0 || a[index] is not { } take || triggers[index] is not null) continue;
                    if (selection.Event!.Candle.OpenTimeUtc != take.Candle.OpenTimeUtc)
                        throw new ArgumentException("The contextual and paired E2 anchors disagree.");
                    scStatuses[index] = result.ScEvidence.Select(row => row.Status).Distinct(StringComparer.Ordinal).ToArray();
                    var verified = result.Confirmations.Where(row => row.DirectionCompatible && row.WithinWindow && row.Event.Verified &&
                        row.Event.ConfirmedAtUtc >= take.Candle.CloseTimeUtc && row.Event.ConfirmedAtUtc <= cut).ToArray();
                    if (verified.Length == 0) continue;
                    var first = verified.Min(row => row.Event.ConfirmedAtUtc);
                    triggers[index] = verified.Where(row => row.Event.ConfirmedAtUtc == first).Select(row => row.Event).ToArray();
                    triggerCuts[index] = cut;
                }
            }
        }
        var comparable = report?.BaselineEvidence.M1M5AggregationMatches == true;
        return new
        {
            Date = date, AsOfUtc = deadline, InventoryComplete = inventoryComplete, LondonContinuous = londonContinuous,
            Comparable = comparable,
            V2 = new { v2.State, v2.Reason }, V3 = new { v3.State, v3.Reason },
            References = profiles.Select((level, i) =>
            {
                var trigger = triggers[i]?.FirstOrDefault();
                var sameAnchor = a[i] is { } take && b[i] is { } cross &&
                    cross.Evidence.Candle.OpenTimeUtc >= take.Candle.OpenTimeUtc &&
                    cross.Evidence.Candle.CloseTimeUtc <= take.Candle.CloseTimeUtc;
                var potential = comparable && sameAnchor && trigger is not null &&
                    trigger.ConfirmedAtUtc == a[i]!.Candle.CloseTimeUtc &&
                    b[i]!.Evidence.Candle.CloseTimeUtc < trigger.ConfirmedAtUtc;
                var evidence = report?.Contrasts[i].Evidence;
                return new
                {
                    level.Id, level.Price, level.High,
                    Prior = evidence?.Observations.Any(row => row.Relation == NasdaqLiquidityPriceRelation.PreWindowExceedance),
                    Continued = evidence?.Observations.Count(row => row.Relation == NasdaqLiquidityPriceRelation.ContinuedPenetration),
                    Ambiguous = evidence?.Observations.Count(row => row.Relation == NasdaqLiquidityPriceRelation.IntraminuteOrderUnresolved),
                    EarlierAmbiguity = report?.Contrasts[i].UnresolvedOrderBeforeFirstDemonstratedCrossing,
                    A = Point(a[i]), B = Point(b[i]?.Evidence),
                    Trigger = trigger?.ConfirmedAtUtc, TriggerOpen = trigger?.EvidenceCandle.OpenTimeUtc,
                    TriggerFirstSupportingCutUtc = triggerCuts[i],
                    TriggerClaims = triggers[i]?.Select(row => new { row.Id, row.Kind, ReferencePrice = row.FrozenStructuralReference?.Price }),
                    ScStatuses = scStatuses[i],
                    AOrder = !comparable ? "InsufficientCoverage" : a[i] is null ? "NoE2Penetration" :
                        trigger is null ? "NoApplicableTrigger" : trigger.ConfirmedAtUtc == a[i]!.Candle.CloseTimeUtc
                            ? "SameM5Unresolved" : "E2IntervalBeforeConfirmation",
                    BOrder = CompareCrossing(comparable, b[i]?.Evidence.Candle, trigger?.EvidenceCandle,
                        report?.Contrasts[i].RequireCrossing == NasdaqObservableCrossingStatus.UnresolvedOrder),
                    DifferentAnchor = a[i] is not null && b[i] is not null && !sameAnchor,
                    PotentialOrderingRelief = potential,
                    FrozenV2OrderingAffected = potential && v2.Reason == "UnresolvedTakeTriggerOrder" &&
                        v2.InitiatingTakeGroup?.Members.Any(member => member.Reference.Category == level.Id) == true,
                    FrozenV3OrderingAffected = potential && v3.Reason == "UnresolvedTakeTriggerOrder" &&
                        v3.InitiatingTakeGroup?.Members.Any(member => member.Reference.Category == level.Id) == true,
                    Eligibility = "InsufficientSpecification",
                    FirstVerifiedAvailabilityUtc = (DateTimeOffset?)null
                };
            }).ToArray()
        };
    }

    internal static string CompareCrossing(bool comparable, Candle? crossing, Candle? confirmation, bool ambiguous)
    {
        if (!comparable) return "InsufficientCoverage";
        if (crossing is null) return ambiguous ? "UnresolvedCrossing" : "NoDemonstratedCrossing";
        if (confirmation is null) return "NoApplicableTrigger";
        if (crossing.OpenTimeUtc > confirmation.CloseTimeUtc) return "ConfirmationBeforeCrossing";
        if (crossing.CloseTimeUtc >= confirmation.CloseTimeUtc) return "UnresolvedOrder";
        return crossing.OpenTimeUtc >= confirmation.OpenTimeUtc ? "SameM5CrossingBeforeConfirmation" : "CrossingBeforeConfirmation";
    }

    private static CandleSeries Slice(CandleSeries series, DateTimeOffset start, DateTimeOffset end) =>
        new(series.ProviderId, series.Symbol, series.Timeframe,
            series.Candles.Where(bar => bar.OpenTimeUtc >= start && bar.CloseTimeUtc <= end));

    private static object? Point(NasdaqObservedCandle? row) => row is null ? null : new
    {
        row.EvidenceId, row.Candle.OpenTimeUtc, row.Candle.CloseTimeUtc,
        row.Candle.Open, row.Candle.High, row.Candle.Low, row.Candle.Close,
        NominalAvailableAtUtc = row.AvailableAtUtc
    };
}
