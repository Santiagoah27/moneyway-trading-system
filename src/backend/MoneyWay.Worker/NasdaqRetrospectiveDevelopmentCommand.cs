using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Worker;

/// <summary>Projects authorized raw Development coordinates into separate, modeled research clocks.</summary>
public sealed class NasdaqRetrospectiveDevelopmentCommand
{
    public const string SourceSchema = "moneyway.nasdaq-retrospective-raw.v1";
    private const string Availability = "NominalBarCloseResearchOnly";
    private const string OutputFile = "nasdaq-retrospective-development.json";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    internal sealed record RawBar(long OriginalTime, decimal Open, decimal High, decimal Low, decimal Close, decimal TickVolume);
    internal sealed record RawFrame(string Timeframe, string OriginalSha256, string MetadataSha256, RawBar[] Bars);
    internal sealed record Packet(string Schema, string Provider, string Server, bool Demo, string Symbol,
        string ClockRepresentation, NasdaqEvidenceExposure Exposure, DateOnly[] Sessions, RawFrame[] Frames);

    public int Execute(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        try
        {
            var conditionalH1 = args.Count == 8 && args[7] == "--conditional-h1-decision";
            var simulateConditionalH1 = args.Count == 8 && args[7] == "--simulate-conditional-h1-trades";
            var simulateConditionalH1V2 = args.Count == 8 && args[7] == "--simulate-conditional-h1-trades-v2";
            var compareLifecycles = args.Count >= 8 && args[7] == "--compare-conditional-h1-lifecycles";
            var comparePreparation = args.Count == 8 && args[7] == "--compare-h4-preparation";
            var compareScenarios = args.Count == 8 && args[7] == "--compare-h4-scenarios";
            var compareFakeout = args.Count == 8 && args[7] == "--compare-h4-fakeout";
            var compareWickfill = args.Count == 8 && args[7] == "--compare-h4-wickfill";
            var compareActiveTarget = args.Count == 8 && args[7] == "--compare-active-structural-target";
            var compareActiveStop = compareActiveTarget || args.Count == 8 && args[7] == "--compare-active-structural-stop";
            var consolidate = args.Count == 8 && args[7] == "--consolidated-research";
            var causalCrossings = args.Count == 8 && args[7] == "--compare-causal-liquidity-m5";
            var compareCrossings = causalCrossings || args.Count == 8 && args[7] == "--compare-observable-liquidity-crossings";
            var compareFakeoutContext = consolidate || args.Count == 8 && args[7] == "--compare-h4-fakeout-context";
            var compareWickfillContext = compareFakeoutContext || args.Count == 8 && args[7] == "--compare-h4-wickfill-context";
            var comparePersistentState = compareWickfillContext || compareActiveStop || args.Count == 8 && args[7] == "--compare-h4-persistent-state";
            var compareEntryTiming = args.Count == 8 && args[7] == "--compare-entry-timing";
            var compareFvg = args.Count == 8 && args[7] == "--compare-fvg-confirmation";
            var diagnose = args.Count == 8 && args[7] == "--diagnose-trade-outcomes";
            var simulate = compareFvg || compareEntryTiming || diagnose || (args.Count == 8 && args[7] == "--simulate-trade-outcomes");
            if (args.Count != (compareLifecycles ? 14 : conditionalH1 || simulateConditionalH1 || simulateConditionalH1V2 ||
                    comparePreparation || compareScenarios || compareFakeout || compareWickfill || comparePersistentState || simulate || compareCrossings ? 8 : 7)
                || args[0] != "nasdaq-retrospective-development" || args[1] != "--packet"
                || args[3] != "--sha256" || args[5] != "--output")
                throw new ArgumentException(compareLifecycles ? NasdaqHistoricalLifecycleComparison.Arguments
                    : "nasdaq-retrospective-development --packet <absolute-json> --sha256 <digest> --output <absolute-directory> [--compare-h4-preparation | --compare-h4-scenarios | --compare-h4-fakeout | --compare-h4-fakeout-context | --compare-h4-wickfill | --compare-h4-wickfill-context | --compare-h4-persistent-state | --compare-active-structural-stop | --compare-active-structural-target | --simulate-trade-outcomes | --diagnose-trade-outcomes | --compare-entry-timing | --compare-fvg-confirmation | --consolidated-research | --conditional-h1-decision | --simulate-conditional-h1-trades | --simulate-conditional-h1-trades-v2]");
            if ((consolidate || compareCrossings) && !NasdaqConsolidatedResearch.DevelopmentPackets.Contains(args[4], StringComparer.Ordinal))
                throw new ArgumentException(consolidate ? "Consolidated research requires one of the three pinned Development packets."
                    : "Observable crossing research requires one of the three pinned Development packets.");
            if ((conditionalH1 || simulateConditionalH1 || simulateConditionalH1V2) && args[4] != NasdaqConditionalH1Decision.OctoberPacket)
                throw new ArgumentException(simulateConditionalH1V2 ? "Conditional H1 V2 requires the frozen October Development packet." : "Conditional H1 V1 requires the frozen October Development packet.");
            if (simulateConditionalH1 || simulateConditionalH1V2 || compareLifecycles || compareCrossings)
            {
                var packetDirectory = Path.GetDirectoryName(Path.GetFullPath(args[2]))!;
                var relativeOutput = Path.GetRelativePath(packetDirectory, Path.GetFullPath(args[6]));
                if (!Path.IsPathRooted(relativeOutput) && relativeOutput != ".." &&
                    !relativeOutput.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                    throw new ArgumentException("Simulation reports must be outside the sealed packet directory.");
            }
            var registry = NasdaqRetrospectiveAuthorization.Load();
            var declaredOffsets = compareLifecycles ? NasdaqHistoricalLifecycleComparison.ReadHypotheses(args, registry.ClockOffsetsHours) : [];
            var explicitScope = compareLifecycles ? registry.SelectPinnedDevelopment(args[9], args[4]) : null;
            var packet = JsonSerializer.Deserialize<Packet>(NasdaqEvidenceSources.ReadPinned(args[2], args[4]), Json)
                ?? throw new ArgumentException("A raw research packet is required.");
            ValidateIdentity(packet);
            var scope = registry.Resolve(args[4], packet.Sessions);
            if (compareLifecycles && scope != explicitScope)
                throw new ArgumentException("The packet does not match the selected Development scope.");
            if (comparePersistentState && scope.PacketSha256 is null &&
                args[4] != "6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b")
                throw new ArgumentException("Persistent state research requires the frozen October packet or a reviewed Development packet.");
            if (packet.Frames is not { Length: 4 } || packet.Frames.Any(frame => frame is null || frame.Bars is not { Length: > 0 }
                || !NasdaqRetrospectiveScope.IsSha256(frame.OriginalSha256) || !NasdaqRetrospectiveScope.IsSha256(frame.MetadataSha256))
                || !NasdaqEvidenceCoverage.Timeframes.Keys.ToHashSet(StringComparer.Ordinal)
                    .SetEquals(packet.Frames.Select(frame => frame.Timeframe)))
                throw new ArgumentException("Pin one nonempty original and its metadata for each exact timeframe.");
            if (scope.Sources is { } pins && packet.Frames.Any(frame =>
                pins[frame.Timeframe] != new NasdaqRetrospectiveSourcePin(frame.OriginalSha256, frame.MetadataSha256)))
                throw new ArgumentException("Packet source hashes do not match the reviewed Development authorization.");

            if (compareCrossings)
            {
                var file = causalCrossings ? "nasdaq-causal-liquidity-m5.json" : "nasdaq-observable-liquidity-crossings.json";
                var reportContent = NasdaqObservableCrossingDevelopmentStudy.Create(scope, packet, args[4], registry.ClockOffsetsHours, causalCrossings);
                var content = JsonSerializer.Serialize(reportContent, Json) + "\n";
                NasdaqEvidenceReadinessCommand.Publish(args[6], new Dictionary<string, string> { [file] = content }, allowIdentical: true);
                output.WriteLine(Path.Combine(args[6], file));
                return 0;
            }

            if (compareLifecycles)
            {
                const string file = "nasdaq-historical-lifecycle-comparison-v1.json";
                var content = JsonSerializer.Serialize(NasdaqHistoricalLifecycleComparison.Create(scope, packet.Frames, declaredOffsets), Json) + "\n";
                NasdaqEvidenceReadinessCommand.Publish(args[6], new Dictionary<string, string> { [file] = content }, allowIdentical: true);
                output.WriteLine(Path.Combine(args[6], file));
                return 0;
            }

            if (simulateConditionalH1V2)
            {
                var projections = registry.ClockOffsetsHours.ToDictionary(offset => offset,
                    offset => packet.Frames.Where(frame => frame.Timeframe != "H4").Select(frame => Project(frame, offset, scope)).ToArray());
                const string file = "nasdaq-conditional-h1-trade-simulation-v2.json";
                var content = JsonSerializer.Serialize(NasdaqConditionalH1TradeReportV2.Create(packet.Sessions, projections), Json) + "\n";
                NasdaqEvidenceReadinessCommand.Publish(args[6], new Dictionary<string, string> { [file] = content }, allowIdentical: true);
                output.WriteLine(Path.Combine(args[6], file));
                return 0;
            }

            if (conditionalH1 || simulateConditionalH1)
            {
                var projections = registry.ClockOffsetsHours.ToDictionary(offset => offset,
                    offset => packet.Frames.Select(frame => Project(frame, offset, scope)).ToArray());
                var decisions = packet.Sessions.Order().Select(day =>
                {
                    var cutoff = NasdaqRetrospectiveScope.Preparation(day).AddMinutes(210);
                    var observations = projections.Select(pair =>
                        NasdaqConditionalH1Decision.Evaluate(day, cutoff, pair.Key, pair.Value)).ToArray();
                    return new NasdaqConditionalH1Cut(day, cutoff, NasdaqConditionalH1Decision.Compare(observations), observations);
                }).ToArray();
                var decisionReport = new
                {
                    Schema = "moneyway.nasdaq-conditional-h1-decision.v1", Candidate = NasdaqConditionalH1Decision.Id,
                    Version = "1.0.0", PacketSha256 = args[4], packet.Provider, packet.Server, packet.Symbol,
                    packet.Exposure, packet.ClockRepresentation, AvailabilityModel = Availability,
                    HypothesisBasis = "ADR0029_FrozenOctoberOffsetsAndNativeSlotPhase",
                    NativeOpeningPhaseSeconds = 0, AuthorizedSessions = packet.Sessions.Order().ToArray(),
                    SourceInventory = packet.Frames.Select(frame => new { frame.Timeframe, frame.OriginalSha256, frame.MetadataSha256 }).ToArray(),
                    Assumptions = new[] { "NoDatedQuoteOrTradeSchedule_AllH1SlotsRequired", "NoProspectiveAvailabilityClaim" },
                    ReviewStatus = "PendingIndependentReview", CanonicalReady = false, CanonicalAdmissionPermitted = false,
                    OperationalSignal = false, ExecutionReady = false, SimulatedOutcomes = "NotEvaluated", Decisions = decisions
                };
                var file = "nasdaq-conditional-h1-decision.json";
                var content = JsonSerializer.Serialize(decisionReport, Json) + "\n";
                if (simulateConditionalH1)
                {
                    var sourceReportSha256 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
                    if (sourceReportSha256 != NasdaqConditionalH1TradeReport.OctoberDecisionReport)
                        throw new ArgumentException("Conditional H1 decision bytes differ from the reproduced October report.");
                    file = "nasdaq-conditional-h1-trade-simulation.json";
                    content = JsonSerializer.Serialize(NasdaqConditionalH1TradeReport.Create(decisions), Json) + "\n";
                }
                NasdaqEvidenceReadinessCommand.Publish(args[6], new Dictionary<string, string>
                {
                    [file] = content
                }, allowIdentical: true);
                output.WriteLine(Path.Combine(args[6], file));
                return 0;
            }

            var report = new
            {
                Schema = consolidate ? "moneyway.nasdaq-consolidated-research.v1"
                    : compareFakeoutContext ? "moneyway.nasdaq-h4-fakeout-context-comparison.v1"
                    : compareWickfillContext ? "moneyway.nasdaq-h4-wickfill-context-comparison.v1"
                    : compareActiveTarget ? "moneyway.nasdaq-active-structural-target-comparison.v2"
                    : compareActiveStop ? "moneyway.nasdaq-active-structural-stop-comparison.v1"
                    : comparePersistentState ? "moneyway.nasdaq-h4-persistent-state-comparison.v1"
                    : compareWickfill ? "moneyway.nasdaq-h4-wickfill-comparison.v1"
                    : compareFakeout ? "moneyway.nasdaq-h4-fakeout-comparison.v1"
                    : compareFvg ? "moneyway.nasdaq-research-fvg-confirmation.v1"
                    : compareEntryTiming ? "moneyway.nasdaq-research-entry-timing-comparison.v1"
                    : diagnose ? "moneyway.nasdaq-research-trade-diagnostics.v1"
                    : simulate ? "moneyway.nasdaq-research-trade-simulation.v1"
                    : compareScenarios ? "moneyway.nasdaq-h4-scenario-comparison.v1"
                    : comparePreparation ? "moneyway.nasdaq-h4-preparation-comparison.v1" : "moneyway.nasdaq-retrospective-development.v1",
                PacketSha256 = args[4],
                packet.Provider, packet.Server, packet.Symbol, packet.Exposure, packet.ClockRepresentation,
                StrategyTimeZone = "America/Bogota",
                AvailabilityModel = Availability,
                OffsetSelection = "None",
                TimestampEvidenceVerified = false,
                AuthenticatedTemporalAvailability = false,
                CanonicalReady = false,
                CanonicalAdmissionPermitted = false,
                OperationalSignal = false,
                StandardEvaluation = "NotEvaluated",
                SimulatedOutcomes = simulate || compareFakeout || compareWickfill || comparePersistentState ? NasdaqResearchTradeSimulation.CandidateId
                    : "NotEvaluated_NoCompatibleExecutionContract",
                SourceInventory = packet.Frames.Select(frame => new
                {
                    frame.Timeframe, frame.OriginalSha256, frame.MetadataSha256, CandleCount = frame.Bars.Length,
                    FirstOriginalTime = frame.Bars[0].OriginalTime, LastOriginalTime = frame.Bars[^1].OriginalTime
                }).ToArray(),
                Hypotheses = registry.ClockOffsetsHours.Select(offset =>
                {
                    var id = $"copy-rates-offset-plus-{offset}-v1";
                    var sources = packet.Frames.Select(frame => Project(frame, offset, scope)).ToArray();
                    var simulations = new List<NasdaqResearchSimulationArm>();
                    var nextOpenSimulations = new List<NasdaqResearchSimulationArm>();
                    var requiredDelayed = new List<NasdaqResearchSimulationArm>();
                    var requiredBoundary = new List<NasdaqResearchSimulationArm>();
                    var diagnostics = new List<NasdaqResearchDiagnosticArm>();
                    var cuts = packet.Sessions.Order().Select(day =>
                    {
                        var preparation = NasdaqRetrospectiveScope.Preparation(day);
                        var cutoff = preparation.AddMinutes(210);
                        var h4Start = preparation.AddHours(-40);
                        var prefix = sources.Select(source =>
                        {
                            var hours = source.Timeframe.Unit == TimeframeUnit.Minute ? 6 : source.Timeframe.Amount == 4 ? 40 : 15;
                            var start = preparation.AddHours(-hours);
                            var end = source.Timeframe == NasdaqEvidenceCoverage.Timeframes["H4"] ? preparation : cutoff;
                            return new CandleSeries(source.ProviderId, source.Symbol, source.Timeframe,
                                source.Candles.Where(candle => candle.OpenTimeUtc >= start && candle.CloseTimeUtc <= end));
                        }).ToArray();
                        var request = new NasdaqResearchReplayRequest($"{scope.DatasetId}-{id}",
                            day, cutoff, prefix, h4Start, $"{Availability}/{id}");
                        var evaluator = new CompareNasdaqH4LiquidityUseCase();
                        if (comparePersistentState)
                        {
                            var h4 = sources.Single(series => series.Timeframe == NasdaqEvidenceCoverage.Timeframes["H4"]);
                            var persistent = NasdaqH4PersistentPrefix.Extend(request, h4, preparation);
                            var m1 = prefix.Single(series => series.Timeframe == NasdaqEvidenceCoverage.Timeframes["M1"]);
                            if (compareWickfillContext)
                            {
                                var fakeoutContext = compareFakeoutContext ? evaluator.CompareFakeoutContext(persistent) : null;
                                var context = fakeoutContext?.Frozen ?? evaluator.CompareWickfillContext(persistent);
                                var m5 = prefix.Single(series => series.Timeframe == NasdaqEvidenceCoverage.Timeframes["M5"]);
                                var h1 = prefix.Single(series => series.Timeframe == NasdaqEvidenceCoverage.Timeframes["H1"]);
                                var episode = persistent.OriginalSources.Single(series => series.Timeframe == h4.Timeframe);
                                var fullM5 = sources.Single(series => series.Timeframe == m5.Timeframe);
                                var fullM1 = sources.Single(series => series.Timeframe == m1.Timeframe);
                                var structural = new NasdaqActiveStructuralTarget(h1, episode, fullM5, fullM1, request.SourceProvenance, false);
                                var untouched = new NasdaqActiveStructuralTarget(h1, episode, fullM5, fullM1, request.SourceProvenance, true);
                                if (consolidate)
                                    return NasdaqConsolidatedResearch.Execute(fakeoutContext!.ToSimulationComparison(),
                                        m1, m5, structural, untouched);
                                if (fakeoutContext is not null)
                                {
                                    return new
                                    {
                                        OperatingDate = day,
                                        CutoffUtc = cutoff,
                                        Frozen = context.ContextArms.Select(arm => new
                                        {
                                            Profile = arm.Scenario.Progression.Id, arm.Selected, arm.Scenario.Assessment.SelectedScenario,
                                            Progression = Breakdown(arm.Scenario.Progression, null, "OppositeSideToScenarioDirection"),
                                            arm.Status
                                        }).ToArray(),
                                        Context = fakeoutContext.FakeoutArms.Select(arm => new
                                        {
                                            Profile = arm.Scenario.Progression.Id, arm.Scenario.Assessment.SelectedScenario,
                                            Progression = Breakdown(arm.Scenario.Progression, null, "OppositeSideToScenarioDirection"),
                                            arm.Candidates, arm.ReturnTracking, arm.Status
                                        }).ToArray(),
                                        FrozenSimulations = Simulate(context.ToSimulationComparison()),
                                        ContextSimulations = Simulate(fakeoutContext.ToSimulationComparison())
                                    };
                                }
                                return new
                                {
                                    OperatingDate = day,
                                    CutoffUtc = cutoff,
                                    Frozen = context.Frozen.WickfillArms.Select(arm => new
                                    {
                                        Profile = arm.Progression.Id, arm.Assessment.SelectedWickfill, arm.Assessment.Scenario.SelectedScenario,
                                        Progression = Breakdown(arm.Progression, null, "OppositeSideToScenarioDirection"),
                                        arm.Assessment.ObservedSequences
                                    }).ToArray(),
                                    Context = context.ContextArms.Select(arm => new
                                    {
                                        Profile = arm.Scenario.Progression.Id, arm.Selected, arm.Scenario.Assessment.SelectedScenario,
                                        Progression = Breakdown(arm.Scenario.Progression, null, "OppositeSideToScenarioDirection"),
                                        arm.Sequences, arm.Status
                                    }).ToArray(),
                                    FrozenSimulations = Simulate(context.Frozen.ToSimulationComparison()),
                                    ContextSimulations = Simulate(context.ToSimulationComparison())
                                };

                                object Simulate(NasdaqH4ScenarioComparison comparison) => new
                                {
                                    Delayed = ScenarioSimulations(NasdaqResearchTradeSimulation.Execute(comparison, m1)),
                                    Boundary = ScenarioSimulations(NasdaqResearchTradeSimulation.ExecuteNextBarOpen(comparison, m1)),
                                    ActiveDelayed = ScenarioSimulations(NasdaqResearchTradeSimulation.ExecuteWithActiveStop(comparison, m1, m5, false)),
                                    ActiveBoundary = ScenarioSimulations(NasdaqResearchTradeSimulation.ExecuteWithActiveStop(comparison, m1, m5, true)),
                                    StructuralDelayed = ScenarioSimulations(NasdaqResearchTradeSimulation.ExecuteWithActiveTarget(comparison, m1, m5, false, structural)),
                                    StructuralBoundary = ScenarioSimulations(NasdaqResearchTradeSimulation.ExecuteWithActiveTarget(comparison, m1, m5, true, structural)),
                                    UntouchedDelayed = ScenarioSimulations(NasdaqResearchTradeSimulation.ExecuteWithActiveTarget(comparison, m1, m5, false, untouched)),
                                    UntouchedBoundary = ScenarioSimulations(NasdaqResearchTradeSimulation.ExecuteWithActiveTarget(comparison, m1, m5, true, untouched))
                                };
                            }
                            if (compareActiveStop)
                            {
                                var stopComparison = evaluator.CompareWickfill(persistent).ToSimulationComparison();
                                var m5 = prefix.Single(series => series.Timeframe == NasdaqEvidenceCoverage.Timeframes["M5"]);
                                if (compareActiveTarget)
                                {
                                    var h1 = prefix.Single(series => series.Timeframe == NasdaqEvidenceCoverage.Timeframes["H1"]);
                                    var episode = persistent.OriginalSources.Single(series => series.Timeframe == h4.Timeframe);
                                    var fullM5 = sources.Single(series => series.Timeframe == m5.Timeframe);
                                    var fullM1 = sources.Single(series => series.Timeframe == m1.Timeframe);
                                    var structural = new NasdaqActiveStructuralTarget(h1, episode, fullM5, fullM1, request.SourceProvenance, false);
                                    var untouched = new NasdaqActiveStructuralTarget(h1, episode, fullM5, fullM1, request.SourceProvenance, true);
                                    return new
                                    {
                                        OperatingDate = day,
                                        CutoffUtc = cutoff,
                                        BaselineDelayed = NasdaqResearchTradeSimulation.ExecuteWithActiveStop(stopComparison, m1, m5, false),
                                        BaselineBoundary = NasdaqResearchTradeSimulation.ExecuteWithActiveStop(stopComparison, m1, m5, true),
                                        StructuralDelayed = NasdaqResearchTradeSimulation.ExecuteWithActiveTarget(stopComparison, m1, m5, false, structural),
                                        StructuralBoundary = NasdaqResearchTradeSimulation.ExecuteWithActiveTarget(stopComparison, m1, m5, true, structural),
                                        UntouchedDelayed = NasdaqResearchTradeSimulation.ExecuteWithActiveTarget(stopComparison, m1, m5, false, untouched),
                                        UntouchedBoundary = NasdaqResearchTradeSimulation.ExecuteWithActiveTarget(stopComparison, m1, m5, true, untouched)
                                    };
                                }
                                return new
                                {
                                    OperatingDate = day,
                                    CutoffUtc = cutoff,
                                    FrozenDelayed = NasdaqResearchTradeSimulation.Execute(stopComparison, m1),
                                    FrozenBoundary = NasdaqResearchTradeSimulation.ExecuteNextBarOpen(stopComparison, m1),
                                    ActiveDelayed = NasdaqResearchTradeSimulation.ExecuteWithActiveStop(stopComparison, m1, m5, false),
                                    ActiveBoundary = NasdaqResearchTradeSimulation.ExecuteWithActiveStop(stopComparison, m1, m5, true)
                                };
                            }
                            return new
                            {
                                OperatingDate = day,
                                CutoffUtc = cutoff,
                                frozenStartUtc = request.H4HistoryStartUtc,
                                persistentStartUtc = persistent.H4HistoryStartUtc,
                                Frozen = Run(request),
                                Persistent = Run(persistent)
                            };

                            object Run(NasdaqResearchReplayRequest input)
                            {
                                var comparison = evaluator.CompareWickfill(input);
                                var simulation = comparison.ToSimulationComparison();
                                return new
                                {
                                    Profiles = simulation.Baseline.Arms.Where(arm => arm.H4 is not null)
                                        .Select(arm => new { Profile = arm.Id, arm.H4, Progression = Breakdown(arm, null) }).ToArray(),
                                    Scenarios = comparison.WickfillArms.Select(arm => new { Profile = arm.Progression.Id,
                                        arm.Assessment.SelectedWickfill, arm.Assessment.Scenario.SelectedScenario,
                                        Progression = Breakdown(arm.Progression, null, "OppositeSideToScenarioDirection") }).ToArray(),
                                    Delayed = NasdaqResearchTradeSimulation.Execute(simulation, m1),
                                    Boundary = NasdaqResearchTradeSimulation.ExecuteNextBarOpen(simulation, m1)
                                };
                            }
                        }
                        if (compareFakeout || compareWickfill)
                        {
                            var wickfill = compareWickfill ? evaluator.CompareWickfill(request) : null;
                            var fakeout = wickfill?.Frozen ?? evaluator.CompareFakeout(request);
                            var m1 = prefix.Single(series => series.Timeframe == NasdaqEvidenceCoverage.Timeframes["M1"]);
                            var frozen = new
                            {
                                OperatingDate = day, CutoffUtc = cutoff,
                                Persistent = fakeout.Frozen.Baseline.Arms.Where(arm => arm.H4 is not null)
                                    .Select(arm => new { Profile = arm.Id, Progression = Breakdown(arm, null) }).ToArray(),
                                ScenarioContextV1 = ScenarioProfiles(fakeout.Frozen),
                                FakeoutReturnV1 = ScenarioProfiles(fakeout.Extended),
                                FrozenDelayed = NasdaqResearchTradeSimulation.Execute(fakeout.Frozen, m1),
                                FrozenBoundary = NasdaqResearchTradeSimulation.ExecuteNextBarOpen(fakeout.Frozen, m1),
                                FakeoutDelayed = ScenarioSimulations(NasdaqResearchTradeSimulation.Execute(fakeout.Extended, m1)),
                                FakeoutBoundary = ScenarioSimulations(NasdaqResearchTradeSimulation.ExecuteNextBarOpen(fakeout.Extended, m1))
                            };
                            if (wickfill is null)
                                return frozen;
                            var simulation = wickfill.ToSimulationComparison();
                            return new
                            {
                                OperatingDate = day, CutoffUtc = cutoff, Frozen = frozen,
                                WickfillRenewalV1 = wickfill.WickfillArms.Select(arm => new
                                {
                                    Profile = arm.Progression.Id, arm.Assessment,
                                    Progression = Breakdown(arm.Progression, null, "OppositeSideToScenarioDirection")
                                }).ToArray(),
                                WickfillDelayed = ScenarioSimulations(NasdaqResearchTradeSimulation.Execute(simulation, m1)),
                                WickfillBoundary = ScenarioSimulations(NasdaqResearchTradeSimulation.ExecuteNextBarOpen(simulation, m1))
                            };
                        }
                        var comparison = comparePreparation ? evaluator.ComparePreparation(request) : null;
                        var scenarios = compareScenarios || simulate ? evaluator.CompareScenarios(request) : null;
                        if (simulate)
                        {
                            var m1 = prefix.Single(series => series.Timeframe == NasdaqEvidenceCoverage.Timeframes["M1"]);
                            var arms = NasdaqResearchTradeSimulation.Execute(scenarios!, m1);
                            simulations.AddRange(arms);
                            if (compareFvg)
                            {
                                var nextOpen = NasdaqResearchTradeSimulation.ExecuteNextBarOpen(scenarios!, m1);
                                nextOpenSimulations.AddRange(nextOpen);
                                var required = NasdaqResearchFvgConfirmation.CompareRequired(scenarios!, m1);
                                requiredDelayed.AddRange(required.Delayed);
                                requiredBoundary.AddRange(required.BoundaryOpen);
                                return new
                                {
                                    OperatingDate = day, CutoffUtc = cutoff, Evidence = required.Evidence,
                                    OptionalDelayed = arms, OptionalBoundary = nextOpen,
                                    RequiredDelayed = required.Delayed, RequiredBoundary = required.BoundaryOpen
                                };
                            }
                            if (compareEntryTiming)
                            {
                                var nextOpen = NasdaqResearchTradeSimulation.ExecuteNextBarOpen(scenarios!, m1);
                                nextOpenSimulations.AddRange(nextOpen);
                                return new { OperatingDate = day, CutoffUtc = cutoff, Arms = arms, NextOpenArms = nextOpen,
                                    EntryBoundaries = EntryBoundaries(arms, m1) };
                            }
                            if (diagnose)
                            {
                                var detail = NasdaqResearchTradeDiagnostics.Execute(scenarios!, m1, arms);
                                diagnostics.AddRange(detail);
                                return new { OperatingDate = day, CutoffUtc = cutoff, Arms = arms, Diagnostics = detail };
                            }
                            return new { OperatingDate = day, CutoffUtc = cutoff, Arms = arms };
                        }
                        var result = scenarios?.Baseline ?? comparison?.Baseline ?? evaluator.Execute(request);
                        var cut = new
                        {
                            result.OperatingDate,
                            FirstProfileAbstentions = result.Arms.Where(arm => arm.H4 is not null).Select(arm => new
                            {
                                Profile = arm.Id,
                                Reasons = arm.H4!.Direction is null ? [arm.H4.Status]
                                    : arm.References == 0 ? ["NoEligibleH1LiquidityReference"]
                                    : arm.Paths.Where(path => path.FirstBlock != "OppositeSideToPersistentStructure")
                                        .Select(path => path.FirstBlock).Distinct().Order(StringComparer.Ordinal).ToArray()
                            }).ToArray(),
                            Result = Summarize(result)
                        };
                        if (scenarios is not null)
                            return new
                            {
                                Baseline = cut,
                                CandidateId = NasdaqH4ScenarioComparison.CandidateId,
                                CandidateVersion = NasdaqH4ScenarioComparison.Version,
                                Profiles = scenarios.ScenarioArms.Select(arm => new
                                {
                                    Profile = arm.Progression.Id,
                                    arm.Assessment,
                                    Progression = Breakdown(arm.Progression, null, "OppositeSideToScenarioDirection")
                                }).ToArray()
                            };
                        return comparison is null ? (object)cut : new
                        {
                            Baseline = cut,
                            CandidateId = NasdaqH4PreparationComparison.CandidateId,
                            CandidateVersion = "1.0.0",
                            Profiles = result.Arms.Skip(1).Zip(comparison.LatestClosedArms, CompareArms).ToArray()
                        };
                    }).ToArray();
                    if (compareFakeout || compareWickfill)
                        return new
                        {
                            Id = id, AssumedOffsetHours = offset,
                            CandidateId = compareWickfill ? NasdaqH4WickfillComparison.CandidateId : NasdaqH4FakeoutComparison.CandidateId,
                            Version = compareWickfill ? NasdaqH4WickfillComparison.Version : NasdaqH4FakeoutComparison.Version,
                            ContinuationFvg = "Optional",
                            DelayedEntryModel = NasdaqResearchTradeSimulation.CandidateId,
                            BoundaryEntryModel = NasdaqResearchTradeSimulation.NextOpenCandidateId,
                            TransactionCosts = "Unavailable_GrossOnly", Cuts = cuts
                        };
                    if (consolidate)
                        return (object)new
                        {
                            Id = id, AssumedOffsetHours = offset, Configuration = NasdaqConsolidatedResearch.Manifest(), Cuts = cuts,
                            ProfileMetrics = cuts.Cast<NasdaqConsolidatedResearch.Cut>().SelectMany(cut => cut.Simulations)
                                .GroupBy(run => run.VariantId, StringComparer.Ordinal)
                                .Select(group => new { VariantId = group.Key, Arms = AggregateSimulations(group.SelectMany(run => run.Arms)) })
                                .ToArray()
                        };
                    if (compareFakeoutContext)
                        return (object)new { Id = id, AssumedOffsetHours = offset, NasdaqH4FakeoutContextComparison.CandidateId,
                            Version = "1.0.0", ContinuationFvg = "Optional", Cuts = cuts };
                    if (compareWickfillContext)
                        return (object)new { Id = id, AssumedOffsetHours = offset, NasdaqH4WickfillContextComparison.CandidateId,
                            Version = "1.0.0", ContinuationFvg = "Optional", Cuts = cuts };
                    if (compareActiveTarget)
                        return (object)new { Id = id, AssumedOffsetHours = offset, NasdaqActiveStructuralTarget.CandidateId,
                            Version = "2.0.0", ContinuationFvg = "Optional", Cuts = cuts };
                    if (compareActiveStop)
                        return (object)new { Id = id, AssumedOffsetHours = offset, NasdaqActiveStructuralStop.CandidateId,
                            Version = "1.0.0", ContinuationFvg = "Optional", Cuts = cuts };
                    if (comparePersistentState)
                        return (object)new { Id = id, AssumedOffsetHours = offset, NasdaqH4PersistentPrefix.CandidateId,
                            Version = "1.0.0", ContinuationFvg = "Optional", Cuts = cuts };
                    if (!simulate)
                        return (object)new { Id = id, AssumedOffsetHours = offset, Cuts = cuts };
                    var aggregate = AggregateSimulations(simulations);
                    if (compareFvg)
                        return new
                        {
                            Id = id, AssumedOffsetHours = offset, NasdaqResearchFvgConfirmation.CandidateId,
                            NasdaqResearchFvgConfirmation.Version, TransactionCosts = "Unavailable_GrossOnly",
                            OptionalDelayed = aggregate, OptionalBoundary = AggregateSimulations(nextOpenSimulations),
                            RequiredDelayed = AggregateSimulations(requiredDelayed),
                            RequiredBoundary = AggregateSimulations(requiredBoundary), Cuts = cuts
                        };
                    if (compareEntryTiming)
                        return new
                        {
                            Id = id, AssumedOffsetHours = offset, NasdaqResearchTradeSimulation.Version,
                            NextOpenCandidateId = NasdaqResearchTradeSimulation.NextOpenCandidateId,
                            NextOpenVersion = NasdaqResearchTradeSimulation.NextOpenVersion,
                            BoundaryOrdering = "ModeledSignalCloseBeforeSubsequentBarOpen_NotObserved",
                            TransactionCosts = "Unavailable_GrossOnly", Arms = aggregate,
                            NextOpenArms = AggregateSimulations(nextOpenSimulations), Cuts = cuts
                        };
                    if (diagnose)
                        return new
                        {
                            Id = id, AssumedOffsetHours = offset, NasdaqResearchTradeSimulation.Version,
                            DiagnosticsId = NasdaqResearchTradeDiagnostics.CandidateId,
                            TransactionCosts = "Unavailable_GrossOnly",
                            Arms = aggregate,
                            Distributions = DiagnosticDistributions(diagnostics),
                            Cuts = cuts
                        };
                    return new
                    {
                        Id = id, AssumedOffsetHours = offset, NasdaqResearchTradeSimulation.Version,
                        TransactionCosts = "Unavailable_GrossOnly",
                        Arms = aggregate,
                        Cuts = cuts
                    };
                }).ToArray()
            };
            NasdaqEvidenceReadinessCommand.Publish(args[6], new Dictionary<string, string>
            {
                [OutputFile] = JsonSerializer.Serialize(report, Json) + "\n",
            }, allowIdentical: true);
            output.WriteLine(Path.Combine(args[6], OutputFile));
            return 0;
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException or JsonException
                                   or InvalidOperationException or FormatException or OverflowException)
        {
            error.WriteLine("Nasdaq retrospective Development packet rejected: " + e.Message);
            return 2;
        }
    }

    private static object[] ScenarioProfiles(NasdaqH4ScenarioComparison comparison) =>
        comparison.ScenarioArms.Select(arm => (object)new
        {
            Profile = arm.Progression.Id, arm.Assessment,
            Progression = Breakdown(arm.Progression, null, "OppositeSideToScenarioDirection")
        }).ToArray();

    private static NasdaqResearchSimulationArm[] ScenarioSimulations(IReadOnlyList<NasdaqResearchSimulationArm> arms) =>
        arms.Where(arm => arm.Arm.StartsWith("ScenarioContext/", StringComparison.Ordinal)).ToArray();

    private static object AggregateSimulations(IEnumerable<NasdaqResearchSimulationArm> simulations) =>
        simulations.GroupBy(arm => arm.Arm, StringComparer.Ordinal).Select(group => new
        {
            Arm = group.Key,
            RealignmentCandidates = group.Sum(arm => arm.RealignmentCandidates),
            CompleteReferenceSetups = group.Sum(arm => arm.CompleteReferenceSetups),
            DuplicatePathAssociations = group.Sum(arm => arm.DuplicatePathAssociations),
            Lanes = group.SelectMany(arm => arm.Lanes).GroupBy(lane => (lane.StopProfile, lane.TargetPolicy))
                .Select(lane => new
                {
                    lane.Key.StopProfile, lane.Key.TargetPolicy,
                    Metrics = NasdaqResearchTradeSimulation.Summarize(lane.SelectMany(item => item.Outcomes))
                }).ToArray()
        }).ToArray();

    private static object EntryBoundaries(IEnumerable<NasdaqResearchSimulationArm> arms, CandleSeries m1)
    {
        var candles = m1.Candles.ToDictionary(candle => candle.OpenTimeUtc);
        return arms.SelectMany(arm => arm.Lanes).SelectMany(lane => lane.Outcomes)
            .DistinctBy(outcome => outcome.RealignmentId).Select(outcome => new
            {
                outcome.RealignmentId,
                SignalCloseUtc = outcome.AvailableAtUtc,
                ModeledAvailabilityUtc = outcome.AvailableAtUtc,
                SubsequentBarOpenUtc = outcome.AvailableAtUtc,
                DelayedOpenUtc = outcome.AvailableAtUtc.AddMinutes(1),
                BoundaryBar = candles.GetValueOrDefault(outcome.AvailableAtUtc)
            }).ToArray();
    }

    private static object DiagnosticDistributions(IEnumerable<NasdaqResearchDiagnosticArm> diagnostics) =>
        diagnostics.GroupBy(arm => arm.Arm, StringComparer.Ordinal).Select(arm => new
        {
            Arm = arm.Key,
            Lanes = arm.SelectMany(slice => slice.Lanes).GroupBy(lane => (lane.StopProfile, lane.TargetPolicy)).Select(lane =>
            {
                var rows = lane.SelectMany(item => item.Outcomes).ToArray();
                return new
                {
                    lane.Key.StopProfile, lane.Key.TargetPolicy,
                    OpenAtObservationCutoff = rows.Count(row => row.OpenAtObservationCutoff),
                    ByTrigger = Distribution(rows, row => row.TriggerKinds.Count == 0 ? "Unknown" : string.Join("+", row.TriggerKinds)),
                    ByDirection = Distribution(rows, row => row.Simulation.Direction.ToString()),
                    ByOperatingSession = Distribution(rows, row => row.OperatingDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)),
                    ByLiquiditySource = Distribution(rows, row => row.LiquiditySources.Count == 0 ? "Unknown" : string.Join("+", row.LiquiditySources)),
                    ByFvg = Distribution(rows, row => row.FvgConfirmation),
                    ByAttribution = Distribution(rows, row => row.Attribution)
                };
            }).ToArray()
        }).ToArray();

    private static object Distribution(IEnumerable<NasdaqResearchTradeDiagnostic> rows, Func<NasdaqResearchTradeDiagnostic, string> key) =>
        rows.GroupBy(key, StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => new
        {
            Group = group.Key,
            Outcomes = group.GroupBy(row => row.Simulation.Status).OrderBy(status => status.Key)
                .Select(status => new { Status = status.Key, Count = status.Count() }).ToArray()
        }).ToArray();

    private static object CompareArms(NasdaqH4LiquidityArm baseline, NasdaqH4LiquidityArm latest)
    {
        var decision = baseline.H4!;
        var structure = latest.H4!.Structure!;
        var snapshot = structure.LastNominalCloseUtc;
        var exactCloseAvailable = snapshot == decision.PreparationUtc;
        return new
        {
            Profile = baseline.Id,
            decision.PreparationUtc,
            LatestNominalCloseUtc = snapshot,
            AgeAtPreparation = decision.PreparationUtc - snapshot,
            ExactCloseAvailable = exactCloseAvailable,
            UnclassifiedGaps = structure.SourceGaps.Where(gap => !gap.DocumentedClosure).ToArray(),
            Baseline = Breakdown(baseline, exactCloseAvailable ? null : snapshot is null ? "NoClosedH4" : "ExactPreparationCloseUnavailable"),
            LatestClosed = Breakdown(latest, null),
            LatestClosedEvidence = latest.H4
        };
    }

    private static object Breakdown(NasdaqH4LiquidityArm arm, string? exactCloseBlock,
        string directionExclusion = "OppositeSideToPersistentStructure")
    {
        var h4 = arm.H4!;
        var structure = h4.Structure!;
        return new
        {
            h4.Direction, h4.Status, h4.Context, structure.Classification, structure.ClosedCandleCount,
            ConfirmedHighs = structure.ConfirmedPivots.Count(pivot => pivot.Kind == H4PivotKind.High),
            ConfirmedLows = structure.ConfirmedPivots.Count(pivot => pivot.Kind == H4PivotKind.Low),
            FirstH4Block = h4.Direction is not null ? null : exactCloseBlock ?? (h4.Status switch
            {
                "PersistentConfirmedH4Structure" => null,
                "H4PreparationSourceUnavailable" => structure.SourceGaps.Any(gap => !gap.DocumentedClosure)
                    ? "UnclassifiedH4Gap" : "InsufficientH4History",
                "UnconfirmedH4Structure" when structure.Status == H4ResearchStatus.InsufficientConfirmedPivots
                    => "InsufficientConfirmedPivots",
                "AmbiguousH4Preparation" when structure.Classification is H4StructureClassification.Mixed or H4StructureClassification.Indeterminate
                    => structure.Classification.ToString(),
                _ => h4.Status
            }),
            arm.References, arm.Setups, arm.Triggers, arm.Realignments, arm.StructuralSl, arm.StructuralTp, arm.BothReferences,
            DirectionExcludedReferences = arm.Inventory.Count(item => item.Status == directionExclusion),
            EligibleReferenceBlocks = arm.Paths.Where(path => h4.Direction is not null && path.FirstBlock != directionExclusion)
                .GroupBy(path => path.FirstBlock, StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => new
                {
                    Reason = group.Key,
                    Associations = group.Count(),
                    References = group.Select(path => path.ReferenceId).Distinct(StringComparer.Ordinal).Count()
                }).ToArray(),
            ProgressedPaths = arm.Paths.Where(path => path.TakeId is not null).ToArray()
        };
    }

    private static object Summarize(NasdaqH4LiquidityResearchReport result) => new
    {
        result.CandidateId, result.Version, result.DatasetId, result.ReplayCutoff, result.PreparationUtc,
        result.Window, result.FrozenControl, result.FrozenControlOutcome, result.UnavailableLiquidityReferences,
        Arms = result.Arms.Select(arm => new
        {
            arm.Id, arm.H4, arm.Inventory, arm.References, arm.Setups, arm.Triggers, arm.Pullbacks,
            arm.Realignments, arm.StructuralSl, arm.StructuralTp, arm.BothReferences, arm.LongestChain, arm.FirstBlocks,
            Paths = arm.Paths.Where(path => path.TakeId is not null).ToArray()
        }).ToArray(),
        DocumentaryPaths = result.DocumentaryPaths
            .Where(path => path.Triggers.Count > 0 || path.FvgAnchoredMarketRealignmentId is not null)
            .Select(path => new
            {
                path.EpisodeId, path.Configuration, path.Profile, path.TriggerOrdering, path.M1Outcome,
                path.AssessmentUtc, path.MarketRealignmentId, path.FvgAnchoredMarketRealignmentId,
                path.M5SourceGaps, path.M1SourceGaps,
                Triggers = path.Triggers.Select(trigger => new
                {
                    trigger.ConfirmationId, trigger.MarketEventId, trigger.Kind, trigger.Direction,
                    trigger.ConfirmedAtUtc, trigger.ValidityAtAssessment, trigger.OriginZone,
                    trigger.OptionalFvgStatus, trigger.OptionalFvgs
                }).ToArray()
            }).ToArray(),
        GeometryByMarketRealignmentId = result.GeometryByMarketRealignmentId.ToDictionary(pair => pair.Key, pair => new
        {
            EntryReference = pair.Value.Stops[0].CloseReference,
            Stops = pair.Value.Stops.Select(stop => new
            {
                stop.Profile, stop.Direction, stop.Selected, stop.OnProtectiveSide, stop.DistancePoints,
                stop.Outcome, stop.ReasonCode, stop.SourceGaps
            }).ToArray(),
            Targets = pair.Value.Targets.Select(target => new
            {
                target.Profile, target.TargetPrice, target.RewardDistancePoints, target.Outcome, target.ReasonCode,
                Selected = target.Candidates.Where(candidate => target.SelectedIds.Contains(candidate.Id)).ToArray()
            }).ToArray()
        })
    };

    internal static void ValidateIdentity(Packet packet)
    {
        if (packet.Schema != SourceSchema || packet.Provider != "OANDA Global Markets Limited"
            || packet.Server != "OANDA_Global-Demo-1" || !packet.Demo || packet.Symbol != "US100"
            || packet.ClockRepresentation != "UnshiftedCopyRatesRangeIntegers" || packet.Exposure != NasdaqEvidenceExposure.Development
            || packet.Sessions is not { Length: > 0 })
            throw new ArgumentException("Only raw, unshifted US100 Demo coordinates and explicit Development dates are allowed.");
    }

    internal static CandleSeries Project(RawFrame frame, int offset, NasdaqRetrospectiveScope scope)
    {
        var timeframe = NasdaqEvidenceCoverage.Timeframes[frame.Timeframe];
        var duration = NasdaqEvidenceCoverage.Duration(timeframe);
        var provider = NasdaqEvidenceSources.Provider;
        var symbol = NasdaqEvidenceSources.Instrument;
        return new CandleSeries(provider, symbol, timeframe, frame.Bars.Select(raw =>
        {
            if (raw is null || raw.OriginalTime % (long)duration.TotalSeconds != 0)
                throw new ArgumentException($"Off-grid raw {frame.Timeframe} opening coordinate.");
            var coordinate = DateTimeOffset.FromUnixTimeSeconds(raw.OriginalTime);
            if (coordinate < scope.RawStart || coordinate + duration > scope.RawEnd)
                throw new ArgumentException($"Raw {frame.Timeframe} bar outside the authorized original range.");
            var open = coordinate.AddHours(-offset);
            return new Candle(provider, symbol, timeframe, open, open + duration, raw.Open, raw.High, raw.Low,
                raw.Close, raw.TickVolume);
        }));
    }

}
