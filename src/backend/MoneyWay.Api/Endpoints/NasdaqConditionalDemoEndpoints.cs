using System.Security.Cryptography;
using System.Text.Json;

namespace MoneyWay.Api.Endpoints;

public static class NasdaqConditionalDemoEndpoints
{
    public static IEndpointRouteBuilder MapNasdaqConditionalDemoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/nasdaq/conditional-demo", Read)
            .WithName("GetNasdaqConditionalDemo")
            .WithSummary("Read the pinned, hypothetical receipt replay for the Development Demo");
        return endpoints;
    }

    private static async Task<IResult> Read(HttpContext context, IConfiguration configuration)
    {
        context.Response.Headers.CacheControl = "no-store";
        var path = configuration["NasdaqConditionalDemo:ReportPath"];
        var pin = configuration["NasdaqConditionalDemo:ExpectedSha256"];
        if (string.IsNullOrWhiteSpace(path)) return Results.NotFound();
        if (!Path.IsPathFullyQualified(path) || path.StartsWith(@"\", StringComparison.Ordinal) ||
            path.StartsWith("//", StringComparison.Ordinal) || pin is not { Length: 64 } || !pin.All(char.IsAsciiHexDigit))
            return Results.Problem(statusCode: 503, title: "Conditional Demo report configuration invalid");
        try
        {
            await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous);
            if (file.Length is <= 0 or > 16 * 1024 * 1024) return Invalid();
            var bytes = new byte[file.Length];
            await file.ReadExactlyAsync(bytes, context.RequestAborted);
            if (file.ReadByte() != -1 || !Convert.ToHexString(SHA256.HashData(bytes)).Equals(pin, StringComparison.OrdinalIgnoreCase))
                return Invalid();
            using var json = JsonDocument.Parse(bytes, new JsonDocumentOptions { AllowDuplicateProperties = false });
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
    }
}
