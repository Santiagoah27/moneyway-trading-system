using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

/// <summary>One read-only prefix projection. Execution returns before creating a Worker host.</summary>
public sealed class Mt5CausalAvailabilityCommand
{
    private const string Usage = "mt5-causal-availability --source <absolute-directory> --through-sequence <0..999999999999> "
        + "[--through-sha256 <required-for-nonempty-prefix>] [--report <new-absolute-file-outside-git-and-source>] "
        + "[--view <observations|first-historical|receipt-cut|research-pivots|shadow|temporal-comparison|hypothesis-decision|conditional-receipt-simulation|conditional-demo>] [--details <0..128>] [--timeframe <M1|M5|H1|H4> --native-open <positive-native-raw>] "
        + "[--anchor-sequence <N> --anchor-sha256 <hash>] [--observer-journal <absolute-NDJSON-file> --observer-journal-sha256 <hash>] "
        + "[--research-date <YYYY-MM-DD; requires anchor and journal pins>] "
        + "[--clock-request <absolute-json> --clock-request-sha256 <hash>; shadow only] "
        + "[--replay-decision-utc <ISO 8601 UTC>; requires clock request and decision receipt pin] "
        + "[--comparison-request <absolute-json> --comparison-request-sha256 <hash>; required for comparison, hypothesis and conditional replay views]";
    internal static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public int Execute(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        if (args.Count == 2 && args[1] == "--help") { output.WriteLine(Usage); return 0; }
        try
        {
            var options = new Dictionary<string, string>(StringComparer.Ordinal);
            for (var i = 1; i < args.Count; i += 2)
            {
                if (i + 1 == args.Count || args[i] is not ("--source" or "--through-sequence" or "--through-sha256"
                    or "--report" or "--details" or "--timeframe" or "--native-open" or "--view" or "--research-date"
                    or "--anchor-sequence" or "--anchor-sha256" or "--observer-journal" or "--observer-journal-sha256"
                    or "--clock-request" or "--clock-request-sha256" or "--replay-decision-utc"
                    or "--comparison-request" or "--comparison-request-sha256") || !options.TryAdd(args[i], args[i + 1]))
                    throw new ArgumentException();
            }
            if (!options.TryGetValue("--source", out var source) || !Path.IsPathFullyQualified(source)
                || !options.TryGetValue("--through-sequence", out var sequence)) throw new ArgumentException();
            source = Path.TrimEndingDirectorySeparator(Path.GetFullPath(source));
            var boundary = new Mt5ReceiptPrefixBoundary(long.Parse(sequence, CultureInfo.InvariantCulture), options.GetValueOrDefault("--through-sha256"));
            var details = options.TryGetValue("--details", out var d) ? int.Parse(d, CultureInfo.InvariantCulture) : 16;
            var timeframe = options.GetValueOrDefault("--timeframe");
            var view = options.GetValueOrDefault("--view") ?? "observations";
            if (view is not ("observations" or "first-historical" or "receipt-cut" or "research-pivots" or "shadow" or "temporal-comparison" or
                "hypothesis-decision" or NasdaqConditionalReceiptSimulation.View or NasdaqConditionalDemoReplay.View)) throw new ArgumentException();
            var isShadow = view == "shadow";
            var isHypothesis = view == "hypothesis-decision";
            var isDemo = view == NasdaqConditionalDemoReplay.View;
            var isSimulation = view == NasdaqConditionalReceiptSimulation.View || isDemo;
            var isComparison = view == "temporal-comparison" || isHypothesis || isSimulation;
            var comparisonPath = options.GetValueOrDefault("--comparison-request");
            var comparisonHash = options.GetValueOrDefault("--comparison-request-sha256");
            var isResearch = view == "research-pivots" || isShadow || isComparison;
            var isCut = view == "receipt-cut" || isResearch;
            var anchorSequence = options.GetValueOrDefault("--anchor-sequence");
            var anchorHash = options.GetValueOrDefault("--anchor-sha256");
            var journalPath = options.GetValueOrDefault("--observer-journal");
            var journalHash = options.GetValueOrDefault("--observer-journal-sha256");
            var clockPath = options.GetValueOrDefault("--clock-request");
            var clockHash = options.GetValueOrDefault("--clock-request-sha256");
            DateTimeOffset? replayDecision = null;
            if (options.TryGetValue("--replay-decision-utc", out var replayText))
            {
                if (clockPath is null || !(replayText.EndsWith('Z') || replayText.EndsWith("+00:00", StringComparison.Ordinal)) ||
                    !DateTimeOffset.TryParseExact(replayText, ["yyyy-MM-dd'T'HH:mm:ssK", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK"],
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDecision) ||
                    parsedDecision.Offset != TimeSpan.Zero)
                    throw new ArgumentException("A replay decision must be explicit UTC and use a pinned clock request.");
                replayDecision = parsedDecision;
            }
            DateOnly? researchDate = options.TryGetValue("--research-date", out var date)
                ? DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
            if ((anchorSequence is null) != (anchorHash is null) || (journalPath is null) != (journalHash is null)
                || (!isCut && (anchorSequence is not null || journalPath is not null))
                || isResearch != researchDate.HasValue || (isResearch && (anchorSequence is null || journalPath is null))
                || (clockPath is null) != (clockHash is null) || (clockPath is not null && !isShadow)
                || isComparison != (comparisonPath is not null) || isComparison != (comparisonHash is not null)
                || ((isShadow || isComparison) && !options.ContainsKey("--report"))
                || (isCut && (boundary.Sequence == 0 || timeframe is not null || options.ContainsKey("--details"))))
                throw new ArgumentException();
            var anchor = anchorSequence is null ? null : new Mt5ReceiptPrefixBoundary(long.Parse(anchorSequence, CultureInfo.InvariantCulture), anchorHash);
            long? native = options.TryGetValue("--native-open", out var n) ? long.Parse(n, CultureInfo.InvariantCulture) : null;
            if (details is < 0 or > 128 || (timeframe is null) != (native is null) || native is <= 0
                || timeframe is not null && timeframe is not ("M1" or "M5" or "H1" or "H4")) throw new ArgumentException();
            var path = options.GetValueOrDefault("--report") ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoneyWay", "audits", $"mt5-causal-availability-{Guid.NewGuid():N}.json");
            if (!Path.IsPathFullyQualified(path)) throw new ArgumentException();
            path = Path.GetFullPath(path);
            var relative = Path.GetRelativePath(source, path);
            if (!Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                throw new ArgumentException();
            for (DirectoryInfo? parent = new(Path.GetDirectoryName(path)!); parent is not null; parent = parent.Parent)
                if (parent.Exists && (parent.Attributes.HasFlag(FileAttributes.ReparsePoint)
                    || Directory.Exists(Path.Combine(parent.FullName, ".git")) || File.Exists(Path.Combine(parent.FullName, ".git"))))
                    throw new ArgumentException();
            if (File.Exists(path + ".pending") || File.Exists(path) &&
                (!isShadow || File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)))
                throw new IOException("Report already exists.");

            var reader = new LocalMt5CollectorReceiptReader();
            var batch = anchor is null ? reader.ReadPrefix(source, boundary) : reader.ReadDiagnosticRange(source, anchor, boundary);
            if (isCut)
            {
                var journal = journalPath is null ? [] : ReadLabels(journalPath, journalHash!, clockPath is not null);
                var labels = journal.Select(row => row.Receipt).ToArray();
                var diagnostic = new Mt5ReceiptCutDiagnostic().Inspect(batch, Mt5ReceiptCutDiagnostic.SupportedSource, boundary, anchor, labels);
                if (isSimulation)
                {
                    var manifest = JsonSerializer.Deserialize<NasdaqConditionalReceiptSimulationRequest>(
                        NasdaqEvidenceSources.ReadPinned(comparisonPath!, comparisonHash!),
                        new JsonSerializerOptions(Json) { RespectRequiredConstructorParameters = true });
                    if (manifest is not { Preparation.Boundary: not null, Closure: not null, Anchor: not null, Boundary: not null } ||
                        ReadClosureResearchEvidence(manifest.Closure) is not { } quotes)
                        throw new ArgumentException("Explicit conditional simulation manifest and pinned closure evidence required.");
                    if (isDemo)
                    {
                        var demo = NasdaqConditionalDemoReplay.Run(manifest, batch, labels, researchDate!.Value, diagnostic, quotes);
                        var demoHash = WriteReport(path, new { ManifestSha256 = comparisonHash, ObserverJournalSha256 = journalHash, Demo = demo });
                        output.WriteLine(JsonSerializer.Serialize(new { Report = path, ReportSha256 = demoHash,
                            demo.ReceiptsConsumed, demo.Latest.Blocker }, Json));
                        return demo.ReceiptsConsumed == 0 ? 3 : 0;
                    }
                    var simulation = NasdaqConditionalReceiptSimulation.Evaluate(manifest, diagnostic, labels, researchDate!.Value, batch, quotes);
                    var simulationHash = WriteReport(path, new { ManifestSha256 = comparisonHash, ObserverJournalSha256 = journalHash, Simulation = simulation });
                    output.WriteLine(JsonSerializer.Serialize(new { Report = path, ReportSha256 = simulationHash, simulation.Blocker }, Json));
                    return simulation.Blocker is null ? 0 : 3;
                }
                if (isHypothesis)
                {
                    var optionsWithRequiredFields = new JsonSerializerOptions(Json) { RespectRequiredConstructorParameters = true };
                    var manifest = JsonSerializer.Deserialize<NasdaqHypothesisDecisionManifest>(
                        NasdaqEvidenceSources.ReadPinned(comparisonPath!, comparisonHash!), optionsWithRequiredFields);
                    if (manifest?.Support is not { Length: >= 1 and <= 16 } || manifest.Support.Any(item => item is null))
                        throw new ArgumentException("Invalid hypothesis decision manifest.");
                    foreach (var item in manifest.Support)
                        _ = NasdaqEvidenceSources.ReadPinned(item.Path, item.Sha256);
                    var decision = NasdaqHypothesisDecisionAdapter.Evaluate(manifest, diagnostic, labels, researchDate!.Value);
                    var decisionHash = WriteReport(path, new { ManifestSha256 = comparisonHash, ObserverJournalSha256 = journalHash, Decision = decision });
                    output.WriteLine(JsonSerializer.Serialize(new { Report = path, ReportSha256 = decisionHash,
                        decision.Status, decision.Reason, decision.CanonicalReady }, Json));
                    return decision.Status == "Abstained" ? 3 : 0;
                }
                if (isComparison)
                {
                    var request = JsonSerializer.Deserialize<NasdaqTemporalComparisonRequest>(
                        NasdaqEvidenceSources.ReadPinned(comparisonPath!, comparisonHash!), Json);
                    if (request is null || request.Schema != "moneyway.nasdaq-temporal-interpretation-request.v1" ||
                        request.Hypotheses is null || request.RequiredHypothesisIds is null || request.Windows is null ||
                        request.Hypotheses.Any(h => h is null) || request.Windows.Any(w => w is null))
                        throw new ArgumentException("Invalid comparison request.");
                    foreach (var hypothesis in request.Hypotheses)
                        _ = NasdaqEvidenceSources.ReadPinned(hypothesis.ProvenancePath ??
                            throw new ArgumentException("Hypothesis provenance is required."), hypothesis.ProvenanceSha256);
                    var blockers = NasdaqMt5ReceiptResearch.ScopeBlockers(diagnostic, labels, researchDate!.Value);
                    if (NasdaqProspectiveShadowResearch.HasProtectedHistory(diagnostic, researchDate.Value))
                        blockers.Add("protected_shadow_date_or_native_history");
                    var comparison = blockers.Count != 0
                        ? new NasdaqTemporalComparison("InsufficientEvidence", request.AsOfUtc, anchor, boundary,
                            diagnostic.PrefixManifestSha256, [], [], blockers.AsReadOnly())
                            { ObservationContinuity = diagnostic.ObservationContinuity, PrefixDiagnostics = diagnostic.Diagnostics }
                        : NasdaqTemporalInterpretationComparator.Compare(diagnostic, request.AsOfUtc,
                            request.RequiredHypothesisIds, request.Hypotheses, request.Windows);
                    var comparisonReportHash = WriteReport(path, new { ComparisonRequestSha256 = comparisonHash,
                        ObserverJournalSha256 = journalHash, Comparison = comparison });
                    output.WriteLine(JsonSerializer.Serialize(new { Report = path, ReportSha256 = comparisonReportHash,
                        comparison.Verdict, comparison.CanonicalReady }, Json));
                    return comparison.Verdict == "InsufficientEvidence" ? 3 : 0;
                }
                if (isShadow)
                {
                    var clockRequest = clockPath is null ? null : ReadClockRequest(clockPath, clockHash!);
                    if (clockRequest?.CausalPolicy is not null && replayDecision is null)
                        throw new ArgumentException("Causal estimates require an explicit preparation decision.");
                    var earliest = clockRequest?.CausalPolicy is not null ? researchDate!.Value.AddDays(-2) : (DateOnly?)null;
                    var shadow = NasdaqProspectiveShadowResearch.Evaluate(diagnostic, labels, researchDate!.Value, earliest);
                    if (clockRequest is not null)
                        return WriteClockSnapshot(clockRequest, clockHash!, shadow, batch, journal, source, path, output, replayDecision, earliest);
                    var shadowHash = WriteShadowReport(path, new { SourceDirectory = source, Shadow = shadow });
                    output.WriteLine(JsonSerializer.Serialize(new { Report = path, ReportSha256 = shadowHash,
                        shadow.Blockers, shadow.SessionAlignment, shadow.CanonicalReady }, Json));
                    return shadow.Blockers.Count == 0 ? 0 : 3;
                }
                if (isResearch)
                {
                    var research = NasdaqMt5ReceiptResearch.Evaluate(diagnostic, labels, researchDate!.Value);
                    var researchHash = WriteReport(path, new
                    {
                        SourceDirectory = source,
                        ObserverJournalSha256 = journalHash!.ToLowerInvariant(),
                        Research = research,
                        Audit = research.Blockers.Count == 0 ? diagnostic : null
                    });
                    output.WriteLine(JsonSerializer.Serialize(new { Report = path, ReportSha256 = researchHash,
                        research.Blockers, research.CanonicalReady }, Json));
                    return research.Blockers.Count == 0 ? 0 : 3;
                }
                var hash = WriteReport(path, new { SourceDirectory = source, ObserverJournalSha256 = journalHash?.ToLowerInvariant(), Audit = diagnostic });
                output.WriteLine(JsonSerializer.Serialize(new { Report = path, ReportSha256 = hash,
                    diagnostic.Integrity, IncludedSamples = diagnostic.Samples.Count, diagnostic.CanonicalReady }, Json));
                return diagnostic.Integrity == Mt5ReceiptStatus.Validated ? 0 : 3;
            }
            var selection = ValidatedMt5ReceiptPrefix.Select(batch, boundary);
            var projection = selection.Prefix is { } prefix ? new Mt5CausalAvailabilityAudit().Project(prefix, details) : null;
            object report = (view == "first-historical" ? projection?.HistoricalFreezeReport(details, timeframe, native)
                : projection?.Report(details, timeframe, native)) ?? new
                {
                    Schema = view == "first-historical" ? "moneyway.mt5-first-historical-observation-freeze" : "moneyway.mt5-causal-receipt-prefix-availability",
                    Version = 1,
                    batch.DirectoryScope,
                    Boundary = boundary,
                    ProjectionIntegrityStatus = selection.Status,
                    selection.InspectedRecords,
                    selection.Diagnostics,
                    ReceiptDiagnostics = batch.Records.SelectMany(r => r.Diagnostics).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(),
                    SourceObservationCausality = "unresolved",
                    SourceObservationsAvailable = false,
                    HistoricalUtcAvailability = "unresolved",
                    ProviderClosure = "unresolved",
                    AtomicMultiTimeframeSnapshot = "unresolved",
                    SelectionIntervalPropagation = "unresolved",
                    OverallUtcUncertainty = "unresolved",
                    WindowsClockAuthenticated = false,
                    Mt5NativeUtcAuthenticated = false,
                    CanonicalUtcConversionAuthorized = false,
                    UtcConversionAuthenticated = false,
                    CanonicalReady = false
                };
            var reportHash = WriteReport(path, new { SourceDirectory = source, Audit = report });
            output.WriteLine(JsonSerializer.Serialize(new
            {
                Report = path,
                ReportSha256 = reportHash,
                ProjectionIntegrityStatus = selection.Status,
                boundary.Sequence,
                selection.InspectedRecords,
                ValidatedRecords = selection.Prefix?.Records.Count ?? 0,
                ObservedCandles = projection?.Bars.Count ?? 0,
                PrefixManifestSha256 = selection.Prefix?.EvidenceManifestSha256,
                RequestedObservationAvailable = timeframe is null || projection is null ? (bool?)null
                    : projection.Find(timeframe, native!.Value) is not null,
                HistoricalUtcAvailability = "unresolved",
                ProviderClosure = "unresolved",
                CanonicalReady = false
            }, Json));
            return selection.Prefix is null ? 3 : 0;
        }
        catch (Exception e) when (e is ArgumentException or FormatException or OverflowException or NotSupportedException)
        { error.WriteLine("invalid_arguments_or_unsafe_report_path\n" + Usage); return 2; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        { error.WriteLine("report_io_unavailable_use_a_new_separate_local_path"); return 4; }
        catch (JsonException)
        { error.WriteLine("observer_journal_invalid"); return 3; }
    }

    private static string WriteShadowReport(string path, object report)
    {
        var expected = JsonSerializer.SerializeToUtf8Bytes(report, Json);
        if (!File.Exists(path))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var pending = path + "." + Guid.NewGuid().ToString("N") + ".pending";
            try
            {
                using (var file = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    file.Write(expected);
                    file.Flush(true);
                }
                File.Move(pending, path);
                return Convert.ToHexStringLower(SHA256.HashData(expected));
            }
            catch (IOException) when (File.Exists(path))
            {
                // A concurrent writer won. Accept only a byte-identical result.
            }
            finally { File.Delete(pending); }
        }
        if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("Existing shadow report is a reparse point.");
        using var existing = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (existing.Length != expected.Length)
            throw new IOException("Existing shadow report differs.");
        var bytes = new byte[expected.Length];
        existing.ReadExactly(bytes);
        if (!bytes.AsSpan().SequenceEqual(expected))
            throw new IOException("Existing shadow report differs.");
        return Convert.ToHexStringLower(SHA256.HashData(bytes));
    }

    private static NasdaqResearchClockRequest ReadClockRequest(string requestPath, string requestHash)
    {
        var options = new JsonSerializerOptions(Json) { RespectRequiredConstructorParameters = true };
        var request = JsonSerializer.Deserialize<NasdaqResearchClockRequest>(NasdaqEvidenceSources.ReadPinned(requestPath, requestHash), options)
            ?? throw new JsonException("A clock request is required.");
        if (request.Sidecars is not { Length: <= 16 } || request.Sidecars.Any(file => file is null) || request.Boundaries is null)
            throw new ArgumentException("Explicit clock sidecars and boundary list required.");
        if (request.CausalPolicy is { } policy)
        {
            if (policy.Basis is null) throw new ArgumentException("A causal policy basis is required.");
            _ = NasdaqEvidenceSources.ReadPinned(policy.Basis.Path, policy.Basis.Sha256);
        }
        return request;
    }

    private static int WriteClockSnapshot(NasdaqResearchClockRequest request, string requestHash, NasdaqProspectiveShadowReport shadow,
        Mt5ReceiptBatch batch,
        IReadOnlyList<NasdaqResearchClockLabel> journal, string source, string path, TextWriter output, DateTimeOffset? replayDecision,
        DateOnly? earliestPointDate)
    {
        var lifecycleResearch = request.DecisionConsumer?.LifecycleResearchVersion == NasdaqProspectiveLifecycleResearch.CandidateId;
        if ((request.DecisionConsumer is not null || request.EffectivePreparation is not null) &&
            (replayDecision is null || (request.CausalPolicy is null && !lifecycleResearch)))
            throw new ArgumentException("The prospective decision consumer requires a causal policy and a replay decision cutoff.");
        if (request.DecisionConsumer is { LifecycleResearchVersion: not null, Entry: not null })
            throw new ArgumentException("Prospective lifecycle research does not admit entry policies.");
        if (request.DecisionConsumer is { ConditionalProviderClosure: not null } closureDecision &&
            (closureDecision.LifecycleResearchVersion != NasdaqProspectiveLifecycleResearch.CandidateId ||
                closureDecision is { EntryFeasibility: not null } or { Entry: not null } or { Quote: not null } ||
                request.EffectivePreparation?.ClosureAwareCoverage is not null))
            throw new ArgumentException("Conditional provider closure requires an isolated lifecycle research request.");
        if (replayDecision is { } at && (request.CausalPolicy is not null || lifecycleResearch))
        {
            if (request.CausalPolicy is null)
                return WriteCausalResult(EvaluateCausal(request, shadow, batch, journal, at, earliestPointDate));
            if (request.DecisionConsumer?.EntryFeasibility is { } feasibility)
            {
                if (request.DecisionConsumer is not { Version: NasdaqProspectiveDecisionConsumer.Version,
                    LifecycleResearchVersion: NasdaqProspectiveLifecycleResearch.CandidateId, RequireContinuationFvg: false,
                    Quote: null, Entry: null } || feasibility.Version != NasdaqProspectiveEntryFeasibility.Version ||
                    feasibility.PolicyBasis is null || feasibility.Decision?.Boundary is null || shadow.Anchor is null ||
                    feasibility.DeclaredAtUtc > request.CausalPolicy.DeclaredAtHostUtcCandidate ||
                    feasibility.Quote is { Evidence: null } or { Response: null } or { ReviewBasis: null })
                    throw new ArgumentException("Feasibility research requires an explicit lifecycle policy, pinned decision and prior policy basis.");
                var basis = ReadEvidence<NasdaqProspectiveFeasibilityBasis>(feasibility.PolicyBasis);
                if (basis != new NasdaqProspectiveFeasibilityBasis(feasibility.Version, shadow.DeclaredDevelopmentDate,
                    NasdaqProspectiveLifecycleResearch.CandidateId, feasibility.DeclaredAtUtc, NasdaqClosureAwareInventory.ProfileId))
                    throw new ArgumentException("Feasibility policy basis does not match the lifecycle comparison and reviewed risk profile.");

                var current = EvaluateCausal(request, shadow, batch, journal, at, earliestPointDate);
                var original = Replay(feasibility.Decision, null, clockOnly: false);
                var result = NasdaqProspectiveEntryFeasibility.Evaluate(feasibility, new(at, shadow.Boundary), request.HostDeviationBudgetMs,
                    original, current, ReadQuote);
                var feasibilityHash = WriteShadowReport(path, new { SourceDirectory = source, ClockRequestSha256 = requestHash,
                    shadow.Anchor, shadow.Boundary, Decision = original, Observation = current, Feasibility = result });
                output.WriteLine(JsonSerializer.Serialize(new { Report = path, ReportSha256 = feasibilityHash, result.Status, result.Reason }, Json));
                return result.Status == "ConditionallyFeasible" ? 0 : 3;
            }
            if (request.DecisionConsumer?.Entry is { } entry)
            {
                if (!NasdaqProspectiveEntry.AuthorizesProfile(entry, request.EffectivePreparation, request.DecisionConsumer))
                    throw new ArgumentException("The entry policy does not match the owner-approved Closure-Aware V2 research profile.");
                if (shadow.Anchor is null || request.DecisionConsumer.Quote is not null ||
                    entry.PolicyBasis is null || entry.Attempts is null || entry.Attempts.Any(item =>
                        item is null || item.Decision?.Boundary is null || item.Entry?.Boundary is null ||
                        item.Quote?.Evidence is null || item.Quote.Response is null) ||
                    entry.DeclaredAtUtc > request.CausalPolicy.DeclaredAtHostUtcCandidate)
                    throw new ArgumentException("Entry research requires a pinned anchor and a policy declared before calibration.");
                if (shadow.Evidence?.CutLocalReceiptClockLabel is not { } frontierLabel ||
                    request.HostDeviationBudgetMs is < 0 or > 60_000 ||
                    frontierLabel.AddMilliseconds(request.HostDeviationBudgetMs) > at)
                    throw new ArgumentException("The frontier receipt must be observable at the requested cutoff.");
                var basis = JsonSerializer.Deserialize<NasdaqProspectiveEntryBasis>(
                    NasdaqEvidenceSources.ReadPinned(entry.PolicyBasis.Path, entry.PolicyBasis.Sha256),
                    new JsonSerializerOptions(Json) { RespectRequiredConstructorParameters = true });
                if (basis != new NasdaqProspectiveEntryBasis(entry.Version, entry.Arm, entry.StopProfile, entry.TargetProfile,
                    entry.DeclaredAtUtc, shadow.DeclaredDevelopmentDate, request.DecisionConsumer.RequireContinuationFvg, entry.Exit?.Version,
                    request.EffectivePreparation?.Version, request.EffectivePreparation?.QualifiedWarmup?.Version,
                    request.DecisionConsumer.LowerTimeframeBoundaryVersion ??
                        (request.EffectivePreparation?.LowerTimeframeWarmup is not null ? NasdaqLowerTimeframeBoundary.Version : null),
                    request.EffectivePreparation?.LowerTimeframeWarmup?.Manifest?.Sha256,
                    request.EffectivePreparation?.ClosureAwareCoverage?.Manifest?.Sha256))
                    throw new ArgumentException("Entry policy basis does not match the research configuration.");
                var frontier = new NasdaqProspectiveEntryCut(at, shadow.Boundary);
                var result = NasdaqProspectiveEntry.Evaluate(entry, frontier, request.HostDeviationBudgetMs,
                    (cut, quote) => Replay(cut, quote, clockOnly: false), ReadQuote);
                object report;
                var status = result.Status;
                if (entry.Exit is { } exit)
                {
                    if (exit.Version != NasdaqProspectiveExit.Version || exit.Observations is null ||
                        exit.Observations.Any(item => item is null || item.Cut?.Boundary is null ||
                            item.Quote?.Evidence is null || item.Quote.Response is null))
                        throw new ArgumentException("A versioned prospective exit request with pinned cuts and quote evidence is required.");
                    var exitResult = NasdaqProspectiveExit.Evaluate(exit, result, frontier, request.HostDeviationBudgetMs,
                        cut => Replay(cut, null, clockOnly: true), ReadQuote, ReadCoverage, ReadEvidence<NasdaqProspectiveExitCashEvidence>);
                    report = new { SourceDirectory = source, ClockRequestSha256 = requestHash,
                        shadow.Anchor, Frontier = frontier, Entry = result, Exit = exitResult };
                    status = exitResult.Status;
                }
                else
                {
                    report = new { SourceDirectory = source, ClockRequestSha256 = requestHash,
                        shadow.Anchor, Frontier = frontier, Entry = result };
                }
                var entryHash = WriteShadowReport(path, report);
                output.WriteLine(JsonSerializer.Serialize(new { Report = path, ReportSha256 = entryHash, Status = status }, Json));
                return result.ReservedAtUtc.HasValue ? 0 : 3;

                NasdaqProspectiveExecutableRange? ReadCoverage(NasdaqEvidenceFile pin)
                {
                    var coverage = ReadEvidence<NasdaqProspectiveExecutableRange>(pin);
                    return coverage?.SourceEvidence is { } sourceEvidence && ReadEvidence<NasdaqExecutableSidePrefixEvidence>(sourceEvidence) ==
                        new NasdaqExecutableSidePrefixEvidence(coverage.Source, coverage.PriceSide, coverage.FromEntryUtc,
                            coverage.ThroughNativeQuoteTimeMs, coverage.Low, coverage.High, Gaps: 0) ? coverage : null;
                }

            }
            return WriteCausalResult(EvaluateCausal(request, shadow, batch, journal, at, earliestPointDate));

            (Mt5CorrelatedExecutionInput? Input, string Status) ReadQuote(NasdaqProspectiveQuoteBinding binding, DateTimeOffset cutoff) =>
                NasdaqProspectiveDecisionConsumer.ReadQuote(binding, binding.RealignmentId, cutoff, request.HostDeviationBudgetMs);

            NasdaqCausalPreparationResult? Replay(NasdaqProspectiveEntryCut cut, NasdaqProspectiveQuoteBinding? quote, bool clockOnly)
            {
                if (shadow.Anchor is not { } anchor || !shadow.DiscoveryPrefix.Any(row => row.Sequence == cut.Boundary.Sequence &&
                    row.Sha256 == cut.Boundary.RecordSha256) || cut.AsOfUtc > at)
                    return null;
                var labels = journal.Where(row => row.Receipt.Sequence <= cut.Boundary.Sequence).ToArray();
                var discoveries = labels.Select(row => row.Receipt).ToArray();
                var cutBatch = new LocalMt5CollectorReceiptReader().ReadDiagnosticRange(source, anchor, cut.Boundary);
                var evidence = new Mt5ReceiptCutDiagnostic().Inspect(cutBatch, Mt5ReceiptCutDiagnostic.SupportedSource,
                    cut.Boundary, anchor, discoveries);
                var cutShadow = NasdaqProspectiveShadowResearch.Evaluate(evidence, discoveries, shadow.DeclaredDevelopmentDate,
                    earliestPointDate);
                return EvaluateCausal(request with
                {
                    DecisionConsumer = request.DecisionConsumer! with { Quote = quote, Entry = null, EntryFeasibility = null }
                }, cutShadow, cutBatch, labels, cut.AsOfUtc, earliestPointDate, clockOnly);
            }
        }
        NasdaqResearchClockAssessment assessment = new("Abstained", "InvalidOrUnboundClockEvidence", null, null, [], 0, []);
        try
        {
            if (replayDecision is null || NasdaqProspectiveReplayAvailability.FrontierBlock(replayDecision.Value, request, shadow) is null)
            {
                var points = shadow.Evidence is null ? [] : request.Sidecars.Select(file =>
                    NasdaqProspectiveClockResearch.ReadPoint(file, shadow)).ToArray();
                assessment = NasdaqProspectiveClockResearch.Assess(request, shadow, journal, points);
            }
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or ArgumentException or FormatException or OverflowException)
        {
            assessment = new("Abstained", "InvalidOrUnboundClockEvidence", null, null, [], 0, []);
        }
        var clockJournal = shadow.Evidence is null ? [] : journal.Where(row => row.Receipt.Sequence > shadow.Anchor!.Sequence &&
            row.Receipt.Sequence <= shadow.Boundary.Sequence).OrderBy(row => row.Receipt.Sequence).ToArray();
        if (replayDecision is { } decisionUtc)
        {
            var decision = NasdaqProspectiveReplayAvailability.Assess(decisionUtc, request, shadow, assessment);
            var decisionHash = WriteShadowReport(path, new { SourceDirectory = source, ClockRequestSha256 = requestHash, Decision = decision });
            output.WriteLine(JsonSerializer.Serialize(new { Report = path, ReportSha256 = decisionHash, decision.Status, decision.Arms }, Json));
            return 3;
        }
        var hash = WriteShadowReport(path, new { SourceDirectory = source, Shadow = shadow, ClockRequestSha256 = requestHash,
            ClockRequest = request, ClockJournal = clockJournal, ClockAssessment = assessment });
        output.WriteLine(JsonSerializer.Serialize(new { Report = path, ReportSha256 = hash, assessment.Status, assessment.Reason }, Json));
        return assessment.Status == "Abstained" ? 3 : 0;

        int WriteCausalResult(NasdaqCausalPreparationResult result)
        {
            object report = request.DecisionConsumer?.EntryFeasibility is not null
                ? new { SourceDirectory = source, ClockRequestSha256 = requestHash, shadow.Anchor, shadow.Boundary, Decision = result }
                : new { SourceDirectory = source, ClockRequestSha256 = requestHash, shadow.Anchor, shadow.Boundary,
                    ClockRequest = request, Decision = result };
            var causalHash = WriteShadowReport(path, report);
            output.WriteLine(JsonSerializer.Serialize(new { Report = path, ReportSha256 = causalHash, result.Status, result.Reason }, Json));
            return result.Status is "ResearchPreparationEvaluated" or "ResearchDecisionEvaluated" ? 0 : 3;
        }
    }

    private static NasdaqCausalPreparationResult EvaluateCausal(NasdaqResearchClockRequest request, NasdaqProspectiveShadowReport shadow,
        Mt5ReceiptBatch batch, IReadOnlyList<NasdaqResearchClockLabel> journal, DateTimeOffset at, DateOnly? earliestPointDate,
        bool clockOnly = false)
    {
        var points = new List<NasdaqResearchClockPoint>();
        if (request.HostDeviationBudgetMs is >= 0 and <= 60_000 &&
            shadow.Evidence?.CutLocalReceiptClockLabel is { } cutTime &&
            cutTime.AddMilliseconds(request.HostDeviationBudgetMs) <= at &&
            NasdaqTradingWindowAlignment.Evaluate(at, at).PreparationUtc is { } preparation)
        {
            try
            {
                points.AddRange(request.Sidecars.Select(file => NasdaqProspectiveClockResearch.ReadCausalPoint(
                    file, shadow, earliestPointDate, preparation, request.HostDeviationBudgetMs))
                    .OfType<NasdaqResearchClockPoint>());
            }
            catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or ArgumentException or FormatException or OverflowException)
            {
                points.Clear();
            }
        }
        NasdaqPreparationNativeGrid? grid = null;
        if (!clockOnly && request.EffectivePreparation is { Version: NasdaqEffectivePreparation.Version, GridEvidence: { } pin } effective &&
            effective.EffectiveAsOfUtc <= at && ReadEvidence<NasdaqPreparationNativeGrid>(pin) is { Provenance: { } provenance } reviewed &&
            reviewed.AvailableByUtc <= effective.EffectiveAsOfUtc)
        {
            try
            {
                _ = NasdaqEvidenceSources.ReadPinned(provenance.Path, provenance.Sha256);
                grid = reviewed;
            }
            catch (Exception error) when (error is IOException or ArgumentException or InvalidOperationException or UnauthorizedAccessException)
            {
                // A missing or modified basis cannot disambiguate a native preparation slot.
            }
        }
        if (grid?.LowerTimeframe is { } lower && (request.DecisionConsumer?.LowerTimeframeBoundaryVersion is not null ||
            request.EffectivePreparation?.LowerTimeframeWarmup is not null))
        {
            try
            {
                if (lower.Provenance is not { } basis) throw new ArgumentException("Lower-timeframe grid basis is required.");
                _ = NasdaqEvidenceSources.ReadPinned(basis.Path, basis.Sha256);
            }
            catch (Exception error) when (error is IOException or ArgumentException or InvalidOperationException or UnauthorizedAccessException)
            {
                grid = grid with { LowerTimeframe = null };
            }
        }
        var snapshot = grid is not null && request.EffectivePreparation?.QualifiedWarmup?.Snapshot is { } snapshotPin
            ? batch.Records.SingleOrDefault(record => record.Observation?.Metadata.Sequence == snapshotPin.Sequence &&
                record.ActualSha256 == snapshotPin.RecordSha256)
            : null;
        var closure = grid is not null && request.EffectivePreparation?.ClosureAwareCoverage?.Manifest is { } closurePin
            ? ReadClosureManifest(closurePin) : null;
        var lowerWarmup = grid is not null && request.EffectivePreparation?.LowerTimeframeWarmup?.Manifest is { } lowerPin
            ? ReadLowerWarmup(lowerPin) : null;
        var hypothesis = request.DecisionConsumer?.ConditionalProviderClosure;
        var quotes = hypothesis is null ? null : ReadClosureResearchEvidence(hypothesis);
        return NasdaqCausalPreparationReplay.Evaluate(at, request, shadow, journal, points, clockOnly, grid, snapshot, closure, lowerWarmup,
            quotes, hypothesis is null ? null : batch);
    }

    internal static IReadOnlyList<Mt5ExecutionCapture>? ReadClosureResearchEvidence(NasdaqConditionalClosurePolicy policy)
    {
        if (policy.Provenance is null || policy.Quotes is { Length: > 16 }) return null;
        try
        {
            _ = NasdaqEvidenceSources.ReadPinned(policy.Provenance.Path, policy.Provenance.Sha256);
            var captures = new List<Mt5ExecutionCapture>();
            foreach (var pin in policy.Quotes ?? [])
            {
                if (pin is not { Evidence: not null, Response: not null }) return null;
                var evidence = Mt5CorrelatedExecutionEvidence.Read(
                    NasdaqEvidenceSources.ReadPinned(pin.Evidence.Path, pin.Evidence.Sha256), pin.Evidence.Sha256,
                    NasdaqEvidenceSources.ReadPinned(pin.Response.Path, pin.Response.Sha256), pin.Response.Sha256);
                if (evidence.CaptureDiagnostic is not { Capture: { } capture }) return null;
                captures.Add(capture);
            }
            return captures.AsReadOnly();
        }
        catch (Exception error) when (error is IOException or ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    internal static NasdaqLowerWarmupInput? ReadLowerWarmup(NasdaqEvidenceFile pin)
    {
        if (ReadEvidence<NasdaqLowerWarmupManifest>(pin) is not { HistoricalGridBasis: { } grid, AcquisitionBasis: { } acquisition,
            M1: { } m1, M5: { } m5 } manifest) return null;
        try
        {
            if (ReadEvidence<NasdaqLowerWarmupHistoricalGrid>(grid) is not { SourceEvidence: { } originalGrid } gridReview)
                return null;
            _ = NasdaqEvidenceSources.ReadPinned(originalGrid.Path, originalGrid.Sha256);
            if (ReadEvidence<NasdaqLowerWarmupAcquisition>(acquisition) != new NasdaqLowerWarmupAcquisition(
                    manifest.Company, manifest.Server, manifest.Symbol, manifest.Demo,
                    manifest.CaptureStartedUtc, manifest.CaptureFinishedUtc, manifest.SnapshotReceipt, m1.Sha256, m5.Sha256,
                    manifest.SynchronizedBefore, manifest.SynchronizedAfter)) return null;
            var rows = Read(m1, "M1", NasdaqLowerWarmup.M1Count).Concat(Read(m5, "M5", NasdaqLowerWarmup.M5Count)).ToArray();
            return new(manifest, Array.AsReadOnly(rows), gridReview);
        }
        catch (Exception error) when (error is IOException or ArgumentException or InvalidOperationException or
            UnauthorizedAccessException or FormatException or OverflowException or KeyNotFoundException)
        {
            return null;
        }

        static IEnumerable<NasdaqLowerWarmupRow> Read(NasdaqEvidenceFile file, string name, int count) =>
            NasdaqEvidenceSources.ReadNativeRates(NasdaqEvidenceSources.ReadPinned(file.Path, file.Sha256)).Take(count + 1)
                .Select(row => new NasdaqLowerWarmupRow(name, new(NasdaqEvidenceSources.NativeSeconds(row.NativeOpen), row.NativeOpen),
                    row.Open, row.High, row.Low, row.Close));
    }

    internal static NasdaqClosureAwareManifest? ReadClosureManifest(NasdaqEvidenceFile pin)
    {
        if (ReadEvidence<NasdaqClosureAwareManifest>(pin) is not { Exceptions.Length: <= NasdaqClosureAwareCoverage.MaxIntervals } manifest ||
            manifest.Exceptions.Any(item => item is null)) return null;
        try
        {
            foreach (var basis in manifest.Exceptions.Select(item => item.Provenance).Prepend(manifest.QuoteProvenance).Prepend(manifest.TradeProvenance))
            {
                if (basis is null) return null;
                _ = NasdaqEvidenceSources.ReadPinned(basis.Path, basis.Sha256);
            }
            return manifest;
        }
        catch (Exception error) when (error is IOException or ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static T? ReadEvidence<T>(NasdaqEvidenceFile pin)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(NasdaqEvidenceSources.ReadPinned(pin.Path, pin.Sha256),
                new JsonSerializerOptions(Json) { RespectRequiredConstructorParameters = true });
        }
        catch (Exception error) when (error is IOException or ArgumentException or InvalidOperationException or UnauthorizedAccessException or JsonException)
        {
            return default;
        }
    }

    private static NasdaqResearchClockLabel[] ReadLabels(string path, string expectedHash, bool includeMonotonic)
    {
        if (!Path.IsPathFullyQualified(path)) throw new ArgumentException("Use an absolute observer journal path.");
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length > LocalMt5CollectorReceiptReader.MaxFileBytes) throw new JsonException("Observer journal exceeds its bound.");
        var bytes = new byte[file.Length];
        file.ReadExactly(bytes);
        if (!Convert.ToHexStringLower(SHA256.HashData(bytes)).Equals(expectedHash, StringComparison.OrdinalIgnoreCase))
            throw new JsonException("Observer journal hash mismatch.");
        return ParseLabels(bytes, includeMonotonic);
    }

    internal static NasdaqResearchClockLabel[] ParseLabels(byte[] bytes, bool includeMonotonic)
    {
        using var lines = new StreamReader(new MemoryStream(bytes));
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var labels = new List<NasdaqResearchClockLabel>();
        while (lines.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var label = JsonSerializer.Deserialize<Mt5LocalReceiptLabel>(line, options);
            if (label is null || label.Sequence <= 0 || label.Sha256 is null || label.ObservedAtHostUtcCandidate == default)
                throw new JsonException("Observer journal row is incomplete.");
            long? monotonic = null;
            if (includeMonotonic)
            {
                using var json = JsonDocument.Parse(line);
                if (json.RootElement.TryGetProperty("monotonicNs", out var value) && value.ValueKind == JsonValueKind.Number &&
                    value.TryGetInt64(out var ns))
                    monotonic = ns;
            }
            labels.Add(new(label, monotonic));
        }
        return labels.ToArray();
    }

    internal static string WriteReport(string path, object report)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using (var file = new FileStream(path + ".pending", FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(file, report, Json);
            file.Flush(true);
        }
        File.Move(path + ".pending", path);
        return Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    }
}
