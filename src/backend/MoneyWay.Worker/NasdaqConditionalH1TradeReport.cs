using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Worker;

internal static class NasdaqConditionalH1TradeReport
{
    internal const string OctoberDecisionReport = "a636483d6386ebfbc3278e277fbf77abc3423aba4a2452a1dcadd396326e22ae";
    internal const int OffsetHours = 3;

    private sealed record Session(DateOnly Date, DateTimeOffset AsOfUtc, NasdaqConditionalAgreement Agreement,
        object[] Interpretations, string StrategyObservation, int DistinctRealignments, int CandidateBranches,
        int BranchesWithRealignment, object[] Branches, NasdaqConditionalTradeSimulationResult Simulation, object[] NativeOutcomeCandles);

    internal static object Create(IReadOnlyList<NasdaqConditionalH1Cut> cuts)
    {
        var sessions = cuts.Select(Evaluate).ToArray();
        var outcomes = sessions.SelectMany(session => session.Simulation.Outcomes).ToArray();
        return new
        {
            Schema = "moneyway.nasdaq-conditional-h1-trade-simulation.v1",
            Candidate = NasdaqConditionalH1TradeSimulation.Id,
            NasdaqConditionalH1TradeSimulation.Version,
            SourceCandidate = NasdaqConditionalH1Decision.Id,
            SourceCandidateVersion = "1.0.0",
            SourceDecisionReportSha256 = OctoberDecisionReport,
            PacketSha256 = NasdaqConditionalH1Decision.OctoberPacket,
            Provider = "OANDA Global Markets Limited",
            Server = "OANDA_Global-Demo-1",
            Symbol = "US100",
            Exposure = "Development",
            StrategyTimeZone = "America/Bogota",
            AvailabilityModel = "NominalBarCloseResearchOnly",
            HypothesisOffsetHours = OffsetHours,
            EntryExitModel = NasdaqResearchTradeSimulation.CandidateId,
            StopProfile = NasdaqConditionalH1TradeSimulation.StopProfile.Id,
            ActiveStop = NasdaqActiveStructuralStop.CandidateId,
            NasdaqConditionalH1TradeSimulation.TargetPolicy,
            PriceEvidence = "ModeledOHLC",
            IndependentDatasetQualified = false,
            AuthenticatedTemporalAvailability = false,
            CanonicalReady = false,
            CanonicalAdmissionPermitted = false,
            OperationalSignal = false,
            ExecutionReady = false,
            ProspectiveSimulationPermitted = false,
            TotalSessions = sessions.Length,
            SessionsWithRealignment = sessions.Count(session => session.DistinctRealignments > 0),
            DistinctRealignments = sessions.Sum(session => session.DistinctRealignments),
            CandidateBranches = sessions.Sum(session => session.CandidateBranches),
            BranchesWithRealignment = sessions.Sum(session => session.BranchesWithRealignment),
            BranchRejections = cuts.SelectMany(cut => cut.Observations.Single(arm => arm.OffsetHours == OffsetHours).Paths)
                .GroupBy(path => path.FirstBlock, StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => new NasdaqLiquidityResearchBlock(group.Key, group.Count())).ToArray(),
            SessionsWithoutEligibleEntries = sessions.Count(session => session.Simulation.Outcomes.All(outcome => outcome.EntryUtc is null)),
            Performance = Performance(outcomes),
            Sessions = sessions
        };
    }

    private static Session Evaluate(NasdaqConditionalH1Cut cut)
    {
        var chosen = cut.Observations.Single(arm => arm.OffsetHours == OffsetHours);
        var preparation = NasdaqRetrospectiveScope.Preparation(cut.Date);
        var branches = chosen.Paths.Select(path => new NasdaqConditionalTradeBranch(path.MarketRealignmentId, path.FirstBlock)).ToArray();
        var simulation = chosen.Blocker is not null ? new NasdaqConditionalTradeSimulationResult([], null, [])
            : NasdaqConditionalH1TradeSimulation.Evaluate(branches, chosen.Geometry, Series("M1", chosen.M1), Series("M5", chosen.M5),
                preparation.AddMinutes(30), preparation.AddMinutes(210), cut.AsOfUtc);
        return new(cut.Date, cut.AsOfUtc, cut.Agreement, cut.Observations.Select(arm => (object)new
        {
            arm.OffsetHours, arm.Result, arm.Blocker,
            H1Inventory = arm.H1.Select(window => new
            {
                window.Rule, window.Required, window.Complete,
                PresentNativeOpens = window.Bars.Select(bar => bar.NativeOpen),
                Missing = window.Missing.Select(open => new { ProjectedOpenUtc = open, NativeOpen = Native(open, arm.OffsetHours) })
            })
        }).ToArray(), chosen.Result,
            branches.Select(branch => branch.RealignmentId).OfType<string>().Distinct(StringComparer.Ordinal).Count(),
            branches.Length, branches.Count(branch => branch.RealignmentId is not null),
            chosen.Paths.Select(path => (object)new
            {
                Path = path,
                TakeNativeOpen = Native(path.TakeAtUtc?.AddMinutes(-5), OffsetHours),
                TriggerNativeOpen = Native(path.TriggerAtUtc?.AddMinutes(-5), OffsetHours),
                PullbackNativeOpen = Native(path.PullbackAtUtc?.AddMinutes(-1), OffsetHours),
                RealignmentNativeOpen = Native(path.RealignmentAtUtc?.AddMinutes(-1), OffsetHours)
            }).ToArray(), simulation,
            simulation.Outcomes.Select(outcome => (object)new
            {
                outcome.RealignmentId,
                EntryNativeOpen = Native(outcome.EntryUtc, OffsetHours),
                ExitEvidenceNativeOpen = Native(outcome.ExitEvidenceCloseUtc?.AddMinutes(-1), OffsetHours)
            }).ToArray());
    }

    private static long? Native(DateTimeOffset? open, int offset) => open?.AddHours(offset).ToUnixTimeSeconds();

    private static CandleSeries Series(string frame, NasdaqConditionalWindow window) =>
        new(NasdaqEvidenceSources.Provider, NasdaqEvidenceSources.Instrument, NasdaqEvidenceCoverage.Timeframes[frame],
            window.Bars.Select(bar => bar.Candle));

    internal static object Performance(IReadOnlyList<NasdaqResearchSimulationOutcome> outcomes)
    {
        var entries = outcomes.Where(outcome => outcome.EntryUtc is not null).OrderBy(outcome => outcome.EntryUtc).ToArray();
        var settled = entries.Where(outcome => outcome.GrossR is not null).ToArray();
        var best = settled.Where(outcome => outcome.GrossR > 0m).MaxBy(outcome => outcome.GrossR);
        var withoutBest = best is null ? null : NasdaqResearchTradeSimulation.Summarize(settled.Where(outcome => outcome != best));
        var streak = 0;
        var longest = 0;
        foreach (var entry in entries)
        {
            streak = entry.Status == NasdaqResearchTradeStatus.StopLoss ? streak + 1 : 0;
            longest = Math.Max(longest, streak);
        }
        var metrics = NasdaqResearchTradeSimulation.Summarize(outcomes);
        return new
        {
            Metrics = new
            {
                metrics.Setups, ModeledEntries = metrics.Executable, metrics.Rejected, metrics.Unresolved, metrics.Incomplete,
                metrics.TakeProfit, metrics.StopLoss, metrics.SettledGrossR, metrics.SettledExpectancyR,
                metrics.SettledWinRate, metrics.SettledProfitFactor, metrics.SettledMaxDrawdownR
            },
            WinRateDenominator = settled.Length,
            AmbiguousExits = entries.Count(entry => entry.Status == NasdaqResearchTradeStatus.Unresolved),
            IncompleteOutcomesAfterEntry = entries.Count(entry => entry.Status == NasdaqResearchTradeStatus.Incomplete),
            LongestResolvedLosingStreak = settled.Length == 0 ? (int?)null : longest,
            NetR = (decimal?)null,
            CostEvidence = "Unavailable",
            LargestWinningTrade = best?.GrossR,
            GrossRWithoutLargestWinner = withoutBest?.SettledGrossR,
            ExpectancyWithoutLargestWinner = withoutBest?.SettledExpectancyR,
            OutcomeReasons = outcomes.GroupBy(outcome => outcome.Reason, StringComparer.Ordinal)
                .OrderBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => new NasdaqLiquidityResearchBlock(group.Key, group.Count())).ToArray()
        };
    }
}
