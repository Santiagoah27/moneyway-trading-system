using System.Text.Json;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Api.Endpoints;

public static class NasdaqConditionalDemoEndpoints
{
    public static IEndpointRouteBuilder MapNasdaqConditionalDemoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/nasdaq/conditional-demo", Read)
            .WithName("GetNasdaqConditionalDemo")
            .WithSummary("Read the hypothetical receipt replay for the Development Demo");
        return endpoints;
    }

    private static IResult Read(HttpContext context, IConfiguration configuration)
    {
        context.Response.Headers.CacheControl = "no-store";
        var path = configuration["NasdaqConditionalDemo:ReportPath"];
        var pin = configuration["NasdaqConditionalDemo:ExpectedSha256"];
        var publication = configuration["NasdaqConditionalDemo:PublicationDirectory"];
        var manifest = configuration["NasdaqConditionalDemo:ManifestSha256"];
        if (string.IsNullOrWhiteSpace(path) && publication is null) return Results.NotFound();
        if (publication is null ? !Local(path) || !NasdaqConditionalDemoPublication.IsSha256(pin) :
            path is not null || !Local(publication) || !NasdaqConditionalDemoPublication.IsSha256(manifest))
            return Results.Problem(statusCode: 503, title: "Conditional Demo report configuration invalid");
        try
        {
            byte[] bytes;
            NasdaqConditionalDemoPublication? latest = null;
            if (publication is null)
                bytes = NasdaqConditionalDemoPublication.ReadPinned(path!, pin!);
            else
            {
                latest = NasdaqConditionalDemoPublication.Read(publication);
                if (!latest.ManifestSha256.Equals(manifest, StringComparison.OrdinalIgnoreCase)) return Invalid();
                bytes = latest.ReadReport(publication);
            }
            using var json = JsonDocument.Parse(bytes, new JsonDocumentOptions { AllowDuplicateProperties = false });
            if (latest is not null && (json.RootElement.GetProperty("manifest_sha256").GetString() != latest.ManifestSha256 ||
                json.RootElement.GetProperty("observer_journal_sha256").GetString() != latest.JournalSha256))
                return Invalid();
            var demo = json.RootElement.GetProperty("demo");
            if (demo.GetProperty("schema").GetString() != "moneyway.nasdaq-conditional-demo.v1" ||
                demo.GetProperty("execution_ready").ValueKind != JsonValueKind.False ||
                demo.GetProperty("canonical_admission_permitted").ValueKind != JsonValueKind.False ||
                demo.GetProperty("progress").ValueKind != JsonValueKind.Array ||
                demo.GetProperty("latest").GetProperty("price_basis").GetString() != "HypotheticalModeledOHLC")
                return Invalid();
            return Results.Json(demo.Clone());
        }
        catch (FileNotFoundException) { return Results.NotFound(); }
        catch (DirectoryNotFoundException) { return Results.NotFound(); }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException) { return Invalid(); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        { return Results.Problem(statusCode: 503, title: "Conditional Demo report inaccessible"); }

        static IResult Invalid() => Results.Problem(statusCode: 422, title: "Conditional Demo report invalid");
        static bool Local(string? value) => value is not null && Path.IsPathFullyQualified(value) &&
            !value.StartsWith(@"\\", StringComparison.Ordinal) && !value.StartsWith("//", StringComparison.Ordinal);
    }
}
