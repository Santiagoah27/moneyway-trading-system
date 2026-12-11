using MoneyWay.Api;
using MoneyWay.Api.Endpoints;
using MoneyWay.Application.StrategyDefinitions;
using MoneyWay.Application.StrategyEvaluation;
using MoneyWay.Infrastructure.Strategies.Nasdaq;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<EvaluateStrategyUseCase>();
builder.Services.AddSingleton<StrategyDefinitionCatalog>();
builder.Services.AddSingleton<EvaluateRegisteredStrategyUseCase>();
builder.Services.AddSingleton<ReadNasdaqHistoricalReport>();
builder.Services.AddSingleton(_ => new LocalNasdaqExecutionEvidenceStore(
    builder.Configuration["NasdaqExecutionEvidence:Directory"] ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MoneyWay", "supervised-execution-evidence")));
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

app.Run();

public partial class Program;
