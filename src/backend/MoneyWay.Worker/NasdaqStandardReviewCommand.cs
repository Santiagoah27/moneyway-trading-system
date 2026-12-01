using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;

namespace MoneyWay.Worker;

public sealed class NasdaqStandardReviewCommand
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        RespectRequiredConstructorParameters = true,
        Converters =
        {
            new JsonStringEnumConverter(allowIntegerValues: false),
            new NasdaqEvidenceReadinessCommand.ExplicitUtcConverter(),
        },
    };

    public int Execute(IReadOnlyList<string> args, TextWriter output, TextWriter error)
    {
        try
        {
            if (args.Count != 5 || args[0] != "nasdaq-standard-review" || args[1] != "--request" || args[3] != "--output")
                throw new ArgumentException("nasdaq-standard-review --request <absolute-json> --output <absolute-directory>");
            var bytes = NasdaqEvidenceSources.Read(args[2]).AsSpan();
            if (bytes.StartsWith(new byte[] { 0xEF, 0xBB, 0xBF })) bytes = bytes[3..];
            var request = JsonSerializer.Deserialize<NasdaqStandardReviewRequest>(bytes, Json)
                ?? throw new ArgumentException("Explicit review package request required.");
            var package = new NasdaqStandardReviewPreflight().Export(request);
            const string name = "review-package.json";
            var json = JsonSerializer.Serialize(package, Json) + "\n";
            var hash = NasdaqEvidenceSources.Hash(Encoding.UTF8.GetBytes(json));
            NasdaqEvidenceReadinessCommand.Publish(args[4], new Dictionary<string, string>
            {
                [name] = json,
                ["review-package.sha256"] = hash + "  " + name + "\n",
            }, allowIdentical: true);
            output.WriteLine(Path.Combine(args[4], name));
            output.WriteLine(package.FirstUnmetDependency is { } unmet
                ? $"Documentary dependency: {unmet.Stage} ({unmet.Status})."
                : "No unmet documentary dependency in the selected Standard review.");
            output.WriteLine("PendingTemporalAdmission. CanonicalAdmissionPermitted=false.");
            return 0;
        }
        catch (Exception e) when (e is ArgumentException or FormatException or JsonException or IOException or UnauthorizedAccessException)
        {
            error.WriteLine("Nasdaq Standard review package rejected: " + e.Message);
            return 2;
        }
    }
}
