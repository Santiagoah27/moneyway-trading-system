using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using MoneyWay.Application.PaperTrading;

namespace MoneyWay.Api.Endpoints;

internal static class PaperLedgerEndpoints
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        RespectRequiredConstructorParameters = true,
        NumberHandling = JsonNumberHandling.Strict,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    public static void MapPaperLedgerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var accounts = endpoints.MapGroup("/api/paper-accounts");
        accounts.MapPost("", InitializeAsync);
        accounts.MapGet("/{id:guid}", ReadAsync);
    }

    private static async Task<IResult> InitializeAsync(HttpContext context, IPaperLedger ledger, CancellationToken token)
    {
        if (!IsLocal(context)) return Results.NotFound();
        if (!context.Request.HasJsonContentType()) return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
        try
        {
            var opening = await context.Request.ReadFromJsonAsync<PaperAccountOpening>(Json, token);
            if (opening is null) return Results.BadRequest();
            var snapshot = await ledger.InitializeAsync(opening, token);
            return Results.Json(snapshot, Json);
        }
        catch (JsonException)
        {
            return Results.BadRequest("A valid explicit paper opening is required.");
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(ex.Message);
        }
        catch (PaperLedgerConflictException ex)
        {
            return Results.Conflict(ex.Message);
        }
    }

    private static async Task<IResult> ReadAsync(Guid id, HttpContext context, IPaperLedger ledger, CancellationToken token)
    {
        if (!IsLocal(context)) return Results.NotFound();
        var snapshot = await ledger.ReadAsync(id, token);
        return snapshot is null ? Results.NotFound() : Results.Json(snapshot, Json);
    }

    private static bool IsLocal(HttpContext context) =>
        context.Connection.RemoteIpAddress is { } address && IPAddress.IsLoopback(address);
}
