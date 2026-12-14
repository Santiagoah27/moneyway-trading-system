using MoneyWay.Api;
using MoneyWay.Api.Endpoints;
using Microsoft.EntityFrameworkCore;
using MoneyWay.Application.PaperTrading;
using MoneyWay.Application.StrategyDefinitions;
using MoneyWay.Application.StrategyEvaluation;
using MoneyWay.Infrastructure.Strategies.Nasdaq;
using MoneyWay.Infrastructure.PaperTrading;

var builder = WebApplication.CreateBuilder(args);
var paperLedgerEnabled = builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("PaperLedger:Enabled");
if (paperLedgerEnabled)
{
    var connection = builder.Configuration.GetConnectionString("PaperLedger")
        ?? throw new InvalidOperationException("A dedicated development PaperLedger connection is required.");
    builder.Services.AddDbContextFactory<PaperLedgerDbContext>(options =>
        options.UseNpgsql(connection, postgres => postgres.SetPostgresVersion(18, 0)));
    builder.Services.AddSingleton(TimeProvider.System);
    builder.Services.AddScoped<IPaperLedger, PostgresPaperLedger>();
}
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<EvaluateStrategyUseCase>();
builder.Services.AddSingleton<StrategyDefinitionCatalog>();
builder.Services.AddSingleton<EvaluateRegisteredStrategyUseCase>();
builder.Services.AddSingleton<ReadNasdaqHistoricalReport>();
builder.Services.AddSingleton(s =>
{
    var localData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoneyWay");
    var operational = Path.Combine(localData, "supervised-execution-evidence");
    var development = builder.Environment.IsDevelopment();
    var directory = builder.Configuration["NasdaqExecutionEvidence:Directory"] ??
        (development ? Path.Combine(localData, "dev", "supervised-execution-evidence") : operational);
    var store = new LocalNasdaqExecutionEvidenceStore(directory);
    if (development)
    {
        var effective = Path.GetFullPath(directory);
        if (ContainsDirectory(operational, effective) || ContainsDirectory(effective, operational))
            throw new InvalidOperationException("Development execution evidence must be separate from the operational default directory.");
        s.GetRequiredService<ILogger<LocalNasdaqExecutionEvidenceStore>>()
            .LogInformation("Development execution evidence directory: {Directory}", effective);
    }
    return store;
});
builder.Services.AddSingleton(s => new ReadNasdaqSupervisedDiagnostic(s.GetRequiredService<LocalNasdaqExecutionEvidenceStore>(),
    s.GetRequiredService<ReadNasdaqHistoricalReport>(), builder.Configuration["NasdaqHistoricalDemo:ReportPath"],
    builder.Configuration["NasdaqHistoricalDemo:ExpectedSha256"], s.GetRequiredService<ReadNasdaqHistoricalEvidencePackages>()));
builder.Services.AddSingleton(s => new ReadNasdaqHistoricalEvidencePackages(builder.Configuration["NasdaqHistoricalPackages:RegistryDirectory"],
    builder.Configuration.GetSection("NasdaqHistoricalPackages:Roots").GetChildren().Where(c => c.Value is not null)
        .ToDictionary(c => c.Key, c => c.Value!, StringComparer.Ordinal), s.GetRequiredService<ReadNasdaqHistoricalReport>()));

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<ReadNasdaqReceiptCutReport>();
    builder.Services.AddCors(options => options.AddPolicy("DevelopmentFrontend", policy =>
        policy.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod()));
}

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseCors("DevelopmentFrontend");
    app.MapNasdaqHistoricalDemoEndpoints();
    app.MapNasdaqConditionalDemoEndpoints();
    app.MapNasdaqReceiptCutEndpoints();
    app.MapNasdaqExecutionEvidenceEndpoints();
    app.MapNasdaqHistoricalPackageEndpoints();
    app.MapNasdaqPreparationEndpoints();
    app.MapNasdaqPreparationArtifactEndpoints();
    app.MapNasdaqPreparationReceiptBindingEndpoints();
}

app.MapHealthChecks("/health");
app.MapGet("/api/system/status", () => Results.Ok(new SystemStatusResponse(
    "MoneyWay Trading System", "bootstrap", "disabled", false)));
app.MapStrategyEvaluationEndpoints();
app.MapStrategyDefinitionEndpoints();
if (paperLedgerEnabled)
    app.MapPaperLedgerEndpoints();

app.Run();

static bool ContainsDirectory(string directory, string other)
{
    var relative = Path.GetRelativePath(directory, other);
    return !Path.IsPathRooted(relative) && relative != ".." &&
        !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
}

public partial class Program;
