using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Worker;

internal static class NasdaqConditionalH1TradeReportV2
{
    internal static object Create(IReadOnlyList<DateOnly> days, IReadOnlyDictionary<int, CandleSeries[]> projections)
    {
        const string packet = NasdaqConditionalH1Decision.OctoberPacket;
        const int modeledOffset = NasdaqConditionalH1TradeReport.OffsetHours;
        var evaluator = new NasdaqConditionalH1TradeSimulationV2();
        var sessions = days.Order().Select(day =>
        {
            var preparation = NasdaqRetrospectiveScope.Preparation(day);
            var cutoff = preparation.AddMinutes(210);
            var interpretations = projections.OrderBy(pair => pair.Key).Select(pair =>
            {
                var sources = pair.Value;
                var result = evaluator.Evaluate(new(day, cutoff, Series("H1", preparation.AddHours(-15), preparation),
                    Series("M5", preparation.AddHours(-6), cutoff), Series("M1", preparation.AddHours(-6), cutoff),
                    "Verified original October Development", new(packet, pair.Key)));
                return new { OffsetHours = pair.Key, Result = result };

                CandleSeries Series(string name, DateTimeOffset start, DateTimeOffset end)
                {
                    var source = sources.Single(item => item.Timeframe == NasdaqEvidenceCoverage.Timeframes[name]);
                    return new(source.ProviderId, source.Symbol, source.Timeframe,
                        source.Candles.Where(bar => bar.OpenTimeUtc >= start && bar.CloseTimeUtc <= end));
                }
            }).ToArray();
            return new
            {
                Date = day,
                AsOfUtc = cutoff,
                Simulation = interpretations.Single(arm => arm.OffsetHours == modeledOffset).Result,
                OtherInterpretations = interpretations.Where(arm => arm.OffsetHours != modeledOffset).Select(arm => new
                {
                    arm.OffsetHours, arm.Result.Lifecycle.State, arm.Result.Lifecycle.Reason,
                    arm.Result.ReservedAtUtc, arm.Result.Outcome
                }).ToArray()
            };
        }).ToArray();
        var results = sessions.Select(session => session.Simulation).ToArray();
        var outcomes = results.Select(result => result.Outcome).OfType<NasdaqResearchSimulationOutcome>().ToArray();
        return new
        {
            Schema = "moneyway.nasdaq-conditional-h1-trade-simulation.v2",
            Candidate = NasdaqConditionalH1TradeSimulationV2.Id,
            Version = "2.0.0",
            Control = NasdaqConditionalH1TradeSimulation.Id,
            Lifecycle = NasdaqConditionalH1LifecycleProjectorV2.CandidateId,
            BracketEligibility = NasdaqConditionalH1BracketEligibility.CandidateId,
            EntryExitModel = NasdaqResearchTradeSimulation.CandidateId,
            PacketSha256 = packet,
            Exposure = "Development",
            HypothesisOffsetHours = modeledOffset,
            StrategyTimeZone = "America/Bogota",
            AvailabilityModel = "NominalBarCloseResearchOnly",
            PriceEvidence = "ModeledOHLC",
            IndependentDatasetQualified = false,
            AuthenticatedTemporalAvailability = false,
            CanonicalAdmissionPermitted = false,
            OperationalSignal = false,
            ProspectiveExecutionEligible = false,
            TotalSessions = sessions.Length,
            SessionsWithRealignment = results.Count(result => result.SignalBracket is not null),
            StructurallyEligibleBrackets = results.Count(result => result.SignalBracket?.BracketEligible == true),
            Reservations = results.Count(result => result.ReservedAtUtc is not null),
            Entries = outcomes.Count(outcome => outcome.EntryUtc is not null),
            Performance = NasdaqConditionalH1TradeReport.Performance(outcomes),
            Sessions = sessions
        };
    }
}
