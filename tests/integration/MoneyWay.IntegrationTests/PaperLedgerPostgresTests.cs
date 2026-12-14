using Microsoft.EntityFrameworkCore;
using MoneyWay.Application.PaperTrading;
using MoneyWay.Domain.PaperTrading;
using MoneyWay.Infrastructure.PaperTrading;
using Npgsql;

namespace MoneyWay.IntegrationTests;

public sealed class LocalPaperLedgerPostgresFactAttribute : FactAttribute
{
    internal const string ConnectionVariable = "MONEYWAY_PAPER_LEDGER_TEST_CONNECTION";

    public LocalPaperLedgerPostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionVariable)))
            Skip = "Requires an explicit isolated local PostgreSQL paper ledger test database.";
    }
}

public sealed class PaperLedgerPostgresTests
{
    private static readonly PaperProvenance Evidence = new("synthetic.fixture", "synthetic-ledger-run", new string('b', 64));

    [LocalPaperLedgerPostgresFact]
    public async Task MigrationAndLedgerPreserveAccountingUnderRetriesFailuresAndReconnection()
    {
        var connection = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(LocalPaperLedgerPostgresFactAttribute.ConnectionVariable)!);
        Assert.Equal("127.0.0.1", connection.Host);
        Assert.Equal("moneyway_paper_ledger_test", connection.Database);
        var factory = new ContextFactory(connection.ConnectionString);
        await using var db = factory.CreateDbContext();
        var token = CancellationToken.None;
        await db.Database.MigrateAsync(token);
        var ledger = new PostgresPaperLedger(factory, TimeProvider.System);

        var scope = new PaperAccountScope("SyntheticLifecycle", "2", PaperEvidenceClass.ConditionalOhlc);
        var request = new PaperAccountOpening(Guid.NewGuid(), Guid.NewGuid(), "USD", scope, 10_000m, Evidence);
        Assert.Null(await ledger.ReadAsync(request.Id, token));
        var opened = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => ledger.InitializeAsync(request, token)));
        Assert.All(opened, row =>
        {
            Assert.Single(row.Movements);
            Assert.Equal(10_000m, row.InitialBalance);
            Assert.Equal(row.InitialBalance, row.CurrentBalance);
            Assert.False(row.CanonicalAdmissionPermitted);
            Assert.False(row.BrokerExecutionEnabled);
            Assert.False(row.AutomaticMonetaryPnlAvailable);
            Assert.Equal(scope, row.Scope);
        });
        await Assert.ThrowsAsync<PaperLedgerConflictException>(() =>
            ledger.InitializeAsync(request with { InitialCapital = 1m }, token));

        var movement = new PaperValuation(Guid.NewGuid(), "USD", scope, 0.1234m, Evidence);
        await Assert.ThrowsAsync<ArgumentException>(() => ledger.PostValuationAsync(request.Id, movement with { Amount = null }, token));
        await Assert.ThrowsAsync<ArgumentException>(() => ledger.PostValuationAsync(request.Id, movement with { Currency = "EUR" }, token));
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => ledger.PostValuationAsync(request.Id, movement, token)));
        await Assert.ThrowsAsync<PaperLedgerConflictException>(() =>
            ledger.PostValuationAsync(request.Id, movement with { Provenance = Evidence with { Reference = "different" } }, token));
        await ledger.PostValuationAsync(request.Id, movement with { Id = Guid.NewGuid(), Amount = -0.0001m }, token);

        var other = request with { Id = Guid.NewGuid(), Scope = scope with { Version = "3", EvidenceClass = PaperEvidenceClass.QualifiedSimulation } };
        await ledger.InitializeAsync(other, token);
        await Assert.ThrowsAsync<ArgumentException>(() => ledger.PostValuationAsync(other.Id, movement, token));
        Assert.Single((await ledger.ReadAsync(other.Id, token))!.Movements);

        var recoveryConnection = new NpgsqlConnectionStringBuilder(connection.ConnectionString) { Pooling = false };
        var reopened = new PostgresPaperLedger(new ContextFactory(recoveryConnection.ConnectionString), TimeProvider.System);
        var recovered = Assert.IsType<PaperLedgerSnapshot>(await reopened.ReadAsync(request.Id, token));
        Assert.Equal(10_000.1233m, recovered.CurrentBalance);
        Assert.Equal(3, recovered.Movements.Count);
        Assert.Equal(scope, recovered.Scope);
        Assert.Contains(recovered.Movements, row => row.Id == movement.Id && row.EvidenceSha256 == Evidence.Sha256);
        var reversal = Guid.NewGuid();
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => reopened.ReverseValuationAsync(request.Id, reversal, movement.Id, Evidence, token)));
        await Assert.ThrowsAsync<PaperLedgerConflictException>(() => reopened.ReverseValuationAsync(request.Id, Guid.NewGuid(), movement.Id, Evidence, token));
        Assert.Equal(9_999.9999m, (await reopened.ReadAsync(request.Id, token))!.CurrentBalance);

        var rejected = request with { Id = Guid.NewGuid(), OpeningId = Guid.NewGuid(),
            Provenance = Evidence with { Reference = "fixture-rejected-opening" } };
        await db.Database.ExecuteSqlRawAsync("""
            ALTER TABLE paper_ledger.movements ADD CONSTRAINT ck_fixture_rejected_opening CHECK ("Reference" <> 'fixture-rejected-opening')
            """, token);
        try
        {
            var failure = await Assert.ThrowsAsync<DbUpdateException>(() => ledger.InitializeAsync(rejected, token));
            Assert.Equal(PostgresErrorCodes.CheckViolation, Assert.IsType<PostgresException>(failure.InnerException).SqlState);
            Assert.Null(await reopened.ReadAsync(rejected.Id, token));
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE paper_ledger.movements DROP CONSTRAINT ck_fixture_rejected_opening", token);
        }

        var update = await Assert.ThrowsAsync<PostgresException>(() =>
            db.Database.ExecuteSqlRawAsync("""UPDATE paper_ledger.movements SET "Amount" = 1 WHERE false""", token));
        Assert.Equal(PostgresErrorCodes.ObjectNotInPrerequisiteState, update.SqlState);
        var truncate = await Assert.ThrowsAsync<PostgresException>(() =>
            db.Database.ExecuteSqlRawAsync("TRUNCATE paper_ledger.accounts, paper_ledger.movements", token));
        Assert.Equal(PostgresErrorCodes.ObjectNotInPrerequisiteState, truncate.SqlState);
        Assert.Equal(4, (await reopened.ReadAsync(request.Id, token))!.Movements.Count);

        using var app = PaperLedgerEndpointTests.CreateApp("Development", "true", connection.ConnectionString);
        var apiAccount = Guid.NewGuid();
        var apiOpening = Guid.NewGuid();
        var post = await PaperLedgerEndpointTests.SendOpening(app, "127.0.0.1", $$"""
            {
              "id": "{{apiAccount}}", "openingId": "{{apiOpening}}", "currency": "USD", "initialCapital": 10000,
              "scope": { "candidate": "SyntheticLifecycle", "version": "2", "evidenceClass": "ConditionalOhlc" },
              "provenance": { "source": "synthetic.fixture", "reference": "synthetic-api", "sha256": "{{Evidence.Sha256}}" }
            }
            """);
        Assert.Equal(200, post.Response.StatusCode);
        var get = await app.Server.SendAsync(context =>
        {
            context.Connection.RemoteIpAddress = System.Net.IPAddress.Loopback;
            context.Request.Method = "GET";
            context.Request.Path = $"/api/paper-accounts/{apiAccount}";
        }, token);
        Assert.Equal(200, get.Response.StatusCode);
        Assert.Equal(10_000m, (await reopened.ReadAsync(apiAccount, token))!.CurrentBalance);
    }

    private sealed class ContextFactory(string connection) : IDbContextFactory<PaperLedgerDbContext>
    {
        public PaperLedgerDbContext CreateDbContext() => new(new DbContextOptionsBuilder<PaperLedgerDbContext>()
            .UseNpgsql(connection, postgres => postgres.SetPostgresVersion(18, 0)).Options);
    }
}
