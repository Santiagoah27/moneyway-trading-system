using System.Globalization;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Worker;

internal static class NasdaqHistoricalLifecycleComparison
{
    internal const string Candidate = "EXP-NQ-HISTORICAL-DEVELOPMENT-ADMISSION-V1";
    internal const string Arguments = "nasdaq-retrospective-development --packet <absolute-json> --sha256 <digest> --output <absolute-directory> --compare-conditional-h1-lifecycles --dataset <registered-id> --hypotheses <comma-separated-offsets> --temporal-provenance ADR0030";
    private const string TemporalProvenance = "ADR0030";

    internal static int[] ReadHypotheses(IReadOnlyList<string> args, IReadOnlyList<int> authorized)
    {
        if (args[8] != "--dataset" || args[10] != "--hypotheses" || args[12] != "--temporal-provenance" ||
            args[13] != TemporalProvenance)
            throw new ArgumentException(Arguments);
        var offsets = args[11].Split(',').Select(token =>
            int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out var offset) && authorized.Contains(offset)
                ? offset : throw new ArgumentException("Declare only registered clock hypotheses.")).ToArray();
        if (offsets.Distinct().Count() != offsets.Length)
            throw new ArgumentException("Declare each clock hypothesis once.");
        return offsets.Order().ToArray();
    }

    internal static object Create(NasdaqRetrospectiveScope scope,
        IReadOnlyList<NasdaqRetrospectiveDevelopmentCommand.RawFrame> frames, IReadOnlyList<int> offsets)
    {
        return new
        {
            Schema = "moneyway.nasdaq-historical-lifecycle-comparison.v1",
            Candidate,
            Version = "1.0.0",
            scope.DatasetId,
            scope.PacketSha256,
            scope.RawStart,
            scope.RawEnd,
            SourcePins = scope.Sources,
            Provider = "OANDA Global Markets Limited",
            Server = "OANDA_Global-Demo-1",
            Symbol = "US100",
            Exposure = "Development",
            StrategyTimeZone = "America/Bogota",
            TemporalProvenance,
            AvailabilityModel = "NominalBarCloseResearchOnly",
            EntryWindow = "[08:30,11:30)",
            ObservationRule = "EntryWindowCutThenContinuousM1ToFirstGapOrOperatingDateEndWithinRegisteredBounds",
            BracketEligibility = NasdaqConditionalH1BracketEligibility.CandidateId,
            EntryExitModel = NasdaqResearchTradeSimulation.CandidateId,
            IndependentDatasetQualified = false,
            AuthenticatedTemporalAvailability = false,
            CanonicalAdmissionPermitted = false,
            OperationalSignal = false,
            ProspectiveExecutionEligible = false,
            Hypotheses = offsets.Select(Compare).ToArray()
        };

        object Compare(int offset)
        {
            var projected = frames.ToDictionary(frame => frame.Timeframe,
                frame => NasdaqRetrospectiveDevelopmentCommand.Project(frame, offset, scope), StringComparer.Ordinal);
            var sessions = scope.Sessions.Order().Select(day =>
            {
                var preparation = NasdaqRetrospectiveScope.Preparation(day);
                var cutoff = preparation.AddMinutes(210);
                DateTimeOffset midnight = TimeZoneInfo.ConvertTimeToUtc(day.AddDays(1).ToDateTime(TimeOnly.MinValue),
                    NasdaqSupervisedSessionPolicy.Zone);
                var evidenceLimit = scope.RawEnd.AddHours(-offset);
                var end = midnight < evidenceLimit ? midnight : evidenceLimit;
                var request = new NasdaqConditionalLifecycleRequest(day, cutoff,
                    Slice("H1", preparation.AddHours(-15), preparation),
                    Slice("M5", preparation.AddHours(-6), cutoff), Slice("M1", preparation.AddHours(-6), cutoff),
                    FormattableString.Invariant($"{scope.DatasetId} | {scope.PacketSha256} | {TemporalProvenance} | offset {offset}h"));
                var postEntrySource = Slice("M1", preparation.AddHours(-6), end);
                return CompareSession(request, postEntrySource, offset);

                CandleSeries Slice(string name, DateTimeOffset start, DateTimeOffset until)
                {
                    var series = projected[name];
                    return new(series.ProviderId, series.Symbol, series.Timeframe,
                        series.Candles.Where(candle => candle.OpenTimeUtc >= start && candle.CloseTimeUtc <= until));
                }
            }).ToArray();
            return new
            {
                OffsetHours = offset,
                V2 = Summarize(sessions.Select(session => session.V2), NasdaqConditionalH1LifecycleProjectorV2.CandidateId),
                V3 = Summarize(sessions.Select(session => session.V3), NasdaqConditionalH1LifecycleProjectorV3.CandidateId),
                ExtensionCases = sessions.Where(session => session.V3.AnchorHistory.Count > 1 ||
                    session.V2.FirstBlocker == "UnresolvedSameSideAnchorReplacement").Select(session => new
                    {
                        session.Date, V2 = session.V2.FirstBlocker, V3 = session.V3.FirstBlocker,
                        AcceptedRevisions = Math.Max(0, session.V3.AnchorHistory.Count - 1),
                        V3RealignmentUtc = session.V3.Simulation.Lifecycle.Realignment?.ConfirmedAtUtc,
                        V3ReservedAtUtc = session.V3.Simulation.ReservedAtUtc, session.V3.Outcome
                    }).ToArray(),
                Sessions = sessions
            };
        }
    }

    internal sealed record Session(DateOnly Date, DateTimeOffset EntryObservationCutUtc,
        DateTimeOffset ContinuousObservationCutUtc, CandidateResult V2, CandidateResult V3);

    internal sealed record CandidateResult(NasdaqConditionalTradeSimulationV2Result Simulation,
        IReadOnlyList<NasdaqConditionalLifecycleTakeGroup> AnchorHistory, NasdaqResearchSimulationOutcome? Outcome,
        string? FirstBlocker, long? EntryNativeOpen, long? ExitNativeOpen, IReadOnlyList<long> AnchorNativeOpens);

    internal static Session CompareSession(NasdaqConditionalLifecycleRequest request, CandleSeries postEntrySource, int offset)
    {
        var through = request.AsOfUtc;
        foreach (var candle in postEntrySource.Candles.Where(candle => candle.OpenTimeUtc >= request.AsOfUtc))
        {
            if (candle.OpenTimeUtc != through || candle.CloseTimeUtc - candle.OpenTimeUtc != NasdaqResearchTradeSimulation.Minute)
                break;
            through = candle.CloseTimeUtc;
        }

        return new(request.OperatingDate, request.AsOfUtc, through, Evaluate(false), Evaluate(true));

        CandidateResult Evaluate(bool revise)
        {
            var simulation = NasdaqConditionalH1TradeSimulationV2.EvaluateAdmitted(request, offset, revise);
            var outcome = simulation.Outcome;
            if (through > request.AsOfUtc && outcome is { EntryUtc: not null, Reason: "NoExitBeforeDatasetCutoff" })
                outcome = NasdaqResearchTradeSimulation.ResolveOutcome(outcome, through,
                    NasdaqResearchTradeSimulation.ReadClosedMinutes(postEntrySource, through));
            IReadOnlyList<NasdaqConditionalLifecycleTakeGroup> anchors = simulation.Lifecycle is NasdaqConditionalLifecycleProjectionV3 revised
                ? revised.AnchorHistory
                : simulation.Lifecycle.InitiatingTakeGroup is { } first ? [first] : [];
            return new(simulation, anchors, outcome, FirstBlocker(simulation, outcome), Native(outcome?.EntryUtc),
                Native(outcome?.ExitEvidenceCloseUtc?.AddMinutes(-1)),
                anchors.Select(anchor => anchor.Candle.OpenTimeUtc.AddHours(offset).ToUnixTimeSeconds()).ToArray());
        }

        long? Native(DateTimeOffset? time) => time?.AddHours(offset).ToUnixTimeSeconds();
    }

    private static string? FirstBlocker(NasdaqConditionalTradeSimulationV2Result simulation, NasdaqResearchSimulationOutcome? outcome)
    {
        if (outcome is not null)
            return outcome.GrossR is null ? outcome.Reason : null;
        if (simulation.SignalBracket is { RejectionReasons.Count: > 0 } bracket)
            return bracket.RejectionReasons[0];
        var lifecycle = simulation.Lifecycle;
        if (lifecycle.State != NasdaqConditionalLifecycleState.SessionTerminated)
            return lifecycle.Reason;
        return lifecycle.Transitions[^2].State switch
        {
            NasdaqConditionalLifecycleState.WaitingForLiquidityTake => "NoLiquidityTakeBeforeWindowEnd",
            NasdaqConditionalLifecycleState.WaitingForM5Confirmation => "NoM5ConfirmationBeforeWindowEnd",
            NasdaqConditionalLifecycleState.WaitingForM1Realignment => "NoM1RealignmentBeforeWindowEnd",
            _ => lifecycle.Reason
        };
    }

    private static object Summarize(IEnumerable<CandidateResult> results, string candidate)
    {
        var rows = results.ToArray();
        return new
        {
            Candidate = candidate,
            Sessions = rows.Length,
            FirstBlockers = rows.Where(row => row.FirstBlocker is not null)
                .GroupBy(row => row.FirstBlocker).OrderBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => new { Reason = group.Key, Sessions = group.Count() }).ToArray(),
            Realignments = rows.Count(row => row.Simulation.SignalBracket is not null),
            EligibleBrackets = rows.Count(row => row.Simulation.SignalBracket?.BracketEligible == true),
            Reservations = rows.Count(row => row.Simulation.ReservedAtUtc is not null),
            Performance = NasdaqConditionalH1TradeReport.Performance(rows.Select(row => row.Outcome).OfType<NasdaqResearchSimulationOutcome>().ToArray())
        };
    }
}
