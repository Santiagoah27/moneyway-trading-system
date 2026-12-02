using System.Text.Json;
using System.Text.Json.Serialization;
using MoneyWay.Application.Research.Nasdaq;

namespace MoneyWay.Worker;

/// <summary>Replays only Development cuts of one hash-pinned documentary registration.</summary>
public sealed class NasdaqH4DevelopmentCommand
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public int Execute(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        try
        {
            if (args.Count != 7 || args[0] != "nasdaq-h4-development" || args[1] != "--registration"
                || args[3] != "--sha256" || args[5] != "--output")
                throw new ArgumentException("nasdaq-h4-development --registration <absolute-registration.json> --sha256 <digest> --output <absolute-directory>");
            var bytes = NasdaqEvidenceSources.ReadPinned(args[2], args[4]);
            using var envelope = JsonDocument.Parse(bytes);
            if (envelope.RootElement.GetProperty("schema").GetString() != NasdaqEvidenceReadinessCommand.RegistrationSchema)
                throw new ArgumentException("A versioned Nasdaq documentary evidence registration is required.");
            var request = NasdaqEvidenceReadinessCommand.ReadRegistration(bytes).Request;
            if (request.Sessions is not { Count: > 0 } || request.Sessions.Any(session => session is null))
                throw new ArgumentException("Explicit registered session inventory required.");
            if (request.Sessions.GroupBy(session => session.OperatingDate)
                .Any(day => day.Select(session => session.Exposure).Distinct().Count() != 1))
                throw new ArgumentException("One exposure classification per operating date is required.");
            var development = request.Sessions.Where(session => session.Exposure == NasdaqEvidenceExposure.Development).ToArray();
            if (development.Length == 0)
                throw new ArgumentException("No registered Development cut. Reserved partitions are excluded before evaluation.");
            // The frozen prospective validation protocol reserves these dates separately from retrospective coverage.
            if (development.Any(session => session.OperatingDate is { Year: 2026, Month: 11, Day: 23 or 24 }))
                throw new ArgumentException("The frozen prospective Validation and HeldOut dates cannot be evaluated as Development.");

            var (sources, closures, readiness) = NasdaqEvidenceReadinessCommand.Assess(request with { Sessions = development });
            var coverage = new NasdaqH4DevelopmentCoverage();
            var cuts = readiness.Select(session => coverage.Execute(session, sources.Series, closures, request.DatasetId, request.Provenance)).ToArray();
            var report = new
            {
                Schema = "moneyway.nasdaq-h4-development-coverage.v1",
                CandidateId = "EXP-NQ-H4-DEVELOPMENT-COVERAGE-V1",
                BaselineCandidateId = NasdaqH4LiquidityResearchReport.ResearchId,
                RegistrationSha256 = args[4],
                request.DatasetId,
                request.ProviderId,
                request.Symbol,
                request.Provenance,
                SourceInventory = sources.Sources,
                ExcludedNonDevelopmentCuts = request.Sessions.Count - development.Length,
                DevelopmentSessions = cuts.Select(cut => cut.Session.OperatingDate).Distinct().Count(),
                EvaluatedChainCuts = cuts.Count(cut => cut.ChainEvaluated),
                FirstH4Blocks = cuts.SelectMany(cut => cut.Profiles).GroupBy(profile => profile.FirstH4Block, StringComparer.Ordinal)
                    .OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => new { Reason = group.Key, CutProfiles = group.Count() }).ToArray(),
                Cuts = cuts,
                IndependentlyValidated = false,
                AuthenticatedTemporalAvailability = false,
                CanonicalAdmissionPermitted = false,
                OperationalSignal = false
            };
            const string filename = "nasdaq-h4-development-coverage.json";
            NasdaqEvidenceReadinessCommand.Publish(args[6], new Dictionary<string, string>
            {
                [filename] = JsonSerializer.Serialize(report, Json) + "\n",
            }, allowIdentical: true);
            output.WriteLine(Path.Combine(args[6], filename));
            return 0;
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException or JsonException
                                   or InvalidOperationException or KeyNotFoundException or FormatException or OverflowException)
        {
            error.WriteLine("Nasdaq H4 Development evidence quarantined: " + e.Message);
            return 2;
        }
    }
}
