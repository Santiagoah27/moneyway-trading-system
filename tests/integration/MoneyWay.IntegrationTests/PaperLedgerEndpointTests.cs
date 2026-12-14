using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MoneyWay.IntegrationTests;

public sealed class PaperLedgerEndpointTests
{
    [Theory]
    [InlineData("Production", "true", "127.0.0.1")]
    [InlineData("Development", "false", "127.0.0.1")]
    [InlineData("Development", "true", "192.0.2.1")]
    public async Task OpeningRequiresEnabledDevelopmentAndLocalConnection(string environment, string enabled, string address)
    {
        using var app = CreateApp(environment, enabled);
        var result = await SendOpening(app, address, "{}");
        Assert.Equal(404, result.Response.StatusCode);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"id":"af47b25b-0400-48b9-b7d5-96eaf9066ff1","openingId":"b03db848-7af6-41d0-9b0e-f4e0c7262c00","currency":"USD","scope":{"candidate":"synthetic","version":"1","evidenceClass":1},"initialCapital":10000,"provenance":{"source":"test","reference":"seed","sha256":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"}}""")]
    [InlineData("""{"id":"af47b25b-0400-48b9-b7d5-96eaf9066ff1","openingId":"b03db848-7af6-41d0-9b0e-f4e0c7262c00","currency":"EUR","scope":{"candidate":"synthetic","version":"1","evidenceClass":"ConditionalOhlc"},"initialCapital":10000,"provenance":{"source":"test","reference":"seed","sha256":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"}}""")]
    public async Task InvalidLocalOpeningIsRejectedBeforeConnectingToDatabase(string body)
    {
        using var app = CreateApp("Development", "true");
        var result = await SendOpening(app, "127.0.0.1", body);
        Assert.Equal(400, result.Response.StatusCode);
    }

    internal static WebApplicationFactory<Program> CreateApp(string environment, string enabled,
        string connection = "Host=127.0.0.1;Port=1;Database=paper_endpoint_fixture;Username=fixture") =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment(environment)
            .UseSetting("PaperLedger:Enabled", enabled)
            .UseSetting("ConnectionStrings:PaperLedger", connection));

    internal static async Task<Microsoft.AspNetCore.Http.HttpContext> SendOpening(WebApplicationFactory<Program> app,
        string address, string json)
    {
        using var body = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return await app.Server.SendAsync(context =>
        {
            context.Connection.RemoteIpAddress = IPAddress.Parse(address);
            context.Request.Method = "POST";
            context.Request.Path = "/api/paper-accounts";
            context.Request.ContentType = "application/json";
            context.Request.ContentLength = body.Length;
            context.Request.Body = body;
        });
    }
}
