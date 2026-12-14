using Microsoft.EntityFrameworkCore;
using MoneyWay.Application.PaperTrading;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.PaperTrading;
using MoneyWay.Infrastructure.PaperTrading;
using MoneyWay.TestFixtures;
using Npgsql;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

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
            db.Database.ExecuteSqlRawAsync("TRUNCATE paper_ledger.accounts, paper_ledger.movements, paper_ledger.session_journal", token));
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

    [LocalPaperLedgerPostgresFact]
    public async Task OutcomeAccountingPersistsExactGrossAmountsAndOriginalEvidenceAcrossRetriesAndRollback()
    {
        var connection = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(LocalPaperLedgerPostgresFactAttribute.ConnectionVariable)!);
        Assert.Equal("127.0.0.1", connection.Host);
        Assert.Equal("moneyway_paper_ledger_test", connection.Database);
        var factory = new ContextFactory(connection.ConnectionString);
        await using var db = factory.CreateDbContext();
        var token = CancellationToken.None;
        await db.Database.MigrateAsync(token);
        var ledger = new PostgresPaperLedger(factory, TimeProvider.System);
        var authorizer = new FixtureAuthorizer();
        var adapter = new PaperOutcomeAccounting(ledger, authorizer);
        var scope = new PaperAccountScope("SyntheticOutcome", "2", PaperEvidenceClass.ConditionalOhlc);
        var account = PaperAccount.Create(Guid.NewGuid(), "USD", scope);
        await ledger.InitializeAsync(new(account.Id, Guid.NewGuid(), account.Currency, scope, 10_000m, Evidence), token);
        Assert.Single((await ledger.ReadAsync(account.Id, token))!.Movements);

        var at = new DateTimeOffset(2026, 12, 13, 14, 0, 0, TimeSpan.Zero);
        var cut = at.AddMinutes(2);
        PaperSimulatedEntry Entry(string id) => new(id, account, at, at, new(Guid.NewGuid(), id, account.Id, scope,
            "USD", 1m, at.AddMinutes(-2), at.AddMinutes(-1), Evidence));
        PaperOutcomeEvidence Settled(string id, decimal grossR) => new(Guid.NewGuid(), account.Id, scope,
            new(id, ResearchOutcomeState.Resolved, at.AddMinutes(1), grossR), cut, Evidence);

        var entry = Entry("positive");
        var outcome = Settled(entry.PositionId, 1.2345m);
        var duplicates = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => adapter.PostAsync(entry, [outcome], cut, token)));
        var first = Assert.Single(duplicates, row => row.Status == PaperOutcomeAccountingStatus.Recorded);
        Assert.Equal(7, duplicates.Count(row => row.Status == PaperOutcomeAccountingStatus.AlreadyRecorded));
        Assert.All(duplicates, row => Assert.Equal(first.MovementId, row.MovementId));
        var conflict = await adapter.PostAsync(entry, [outcome with { OutcomeId = Guid.NewGuid() }], cut, token);
        Assert.Equal(PaperOutcomeAccountingStatus.AccountingConflict, conflict.Status);
        var changedRisk = new PaperSimulatedEntry(entry.PositionId, account, at, at,
            entry.InitialRisk! with { InitialMonetaryRisk = 2m });
        Assert.Equal(PaperOutcomeAccountingStatus.AccountingConflict, (await adapter.PostAsync(changedRisk, [outcome], cut, token)).Status);
        var otherPosition = Entry("other-position");
        Assert.Equal(PaperOutcomeAccountingStatus.AccountingConflict, (await adapter.PostAsync(otherPosition,
            [outcome with { Outcome = outcome.Outcome with { MarketEventId = otherPosition.PositionId } }], cut, token)).Status);
        Assert.Equal(PaperOutcomeAccountingStatus.Recorded,
            (await adapter.PostAsync(Entry("negative"), [Settled("negative", -0.1234m)], cut, token)).Status);

        var flat = Entry("zero");
        var zero = Settled("zero", 0m);
        Assert.Equal(PaperOutcomeAccountingStatus.Recorded, (await adapter.PostAsync(flat, [zero], cut, token)).Status);
        Assert.Equal(PaperOutcomeAccountingStatus.AlreadyRecorded, (await adapter.PostAsync(flat, [zero], cut, token)).Status);
        Assert.Equal(PaperOutcomeAccountingStatus.AccountingConflict,
            (await adapter.PostAsync(flat, [Settled("zero", 1m)], cut, token)).Status);

        var recoveryConnection = new NpgsqlConnectionStringBuilder(connection.ConnectionString) { Pooling = false };
        var recoveredLedger = new PostgresPaperLedger(new ContextFactory(recoveryConnection.ConnectionString), TimeProvider.System);
        var recoveredAdapter = new PaperOutcomeAccounting(recoveredLedger, authorizer);
        Assert.Equal(PaperOutcomeAccountingStatus.AlreadyRecorded,
            (await recoveredAdapter.PostAsync(entry, [outcome], cut.AddMinutes(1), token)).Status);
        var snapshot = (await recoveredLedger.ReadAsync(account.Id, token))!;
        Assert.Equal(10_001.1111m, snapshot.CurrentBalance);
        Assert.Equal("GrossHypotheticalResearch", snapshot.BalanceBasis);
        Assert.Equal(4, snapshot.Movements.Count);
        Assert.False(snapshot.CanonicalAdmissionPermitted);
        var original = Assert.Single(snapshot.Movements, row => row.Id == first.MovementId);
        Assert.Equal(PaperMovementKind.GrossHypotheticalOutcome, original.Kind);
        using var trace = JsonDocument.Parse(original.OutcomeTrace!);
        var valuation = trace.RootElement.GetProperty("valuation");
        Assert.Equal(first.ValuationSha256,
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(valuation.GetRawText()))));
        Assert.Equal(entry.InitialRisk!.Id, valuation.GetProperty("InitialRisk").GetProperty("Id").GetGuid());
        Assert.Equal(Evidence.Sha256, valuation.GetProperty("InitialRisk").GetProperty("PolicyEvidence").GetProperty("Sha256").GetString());
        Assert.Equal(outcome.OutcomeId, valuation.GetProperty("Evidence").GetProperty("OutcomeId").GetGuid());
        Assert.Equal(Evidence.Sha256, valuation.GetProperty("Evidence").GetProperty("Provenance").GetProperty("Sha256").GetString());
        Assert.Equal(cut, trace.RootElement.GetProperty("approval").GetProperty("AvailableAtUtc").GetDateTimeOffset());

        var failedEntry = Entry("transaction-failure");
        var failedOutcome = Settled(failedEntry.PositionId, 9m);
        await db.Database.ExecuteSqlRawAsync("""
            ALTER TABLE paper_ledger.movements ADD CONSTRAINT ck_fixture_outcome_failure CHECK ("Kind" <> 4 OR "Amount" <> 9) NOT VALID
            """, token);
        try
        {
            var ex = await Assert.ThrowsAsync<DbUpdateException>(() => adapter.PostAsync(failedEntry, [failedOutcome], cut, token));
            Assert.Equal(PostgresErrorCodes.CheckViolation, Assert.IsType<PostgresException>(ex.InnerException).SqlState);
            var unchanged = (await recoveredLedger.ReadAsync(account.Id, token))!;
            Assert.Equal(snapshot.CurrentBalance, unchanged.CurrentBalance);
            Assert.Equal(snapshot.Movements.Count, unchanged.Movements.Count);
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE paper_ledger.movements DROP CONSTRAINT ck_fixture_outcome_failure", token);
        }
        Assert.Equal(PaperOutcomeAccountingStatus.Recorded, (await recoveredAdapter.PostAsync(failedEntry, [failedOutcome], cut, token)).Status);
        await recoveredLedger.ReverseValuationAsync(account.Id, Guid.NewGuid(), original.Id, Evidence, token);
        Assert.Equal(PaperOutcomeAccountingStatus.AlreadyRecorded,
            (await recoveredAdapter.PostAsync(entry, [outcome], cut, token)).Status);
        Assert.Equal(10_008.8766m, (await recoveredLedger.ReadAsync(account.Id, token))!.CurrentBalance);
    }

    private sealed class FixtureAuthorizer : IPaperOutcomePostingAuthorizer
    {
        public Task<PaperOutcomeApproval?> VerifyAsync(PaperOutcomePostingIntent intent, DateTimeOffset asOfUtc, CancellationToken token) =>
            Task.FromResult<PaperOutcomeApproval?>(new(intent.Sha256, asOfUtc, Evidence));
    }

    [LocalPaperLedgerPostgresFact]
    public async Task SupervisedPaperSessionReconcilesAuthorizedOutcomesAndRecoversWithoutReassigningRisk()
    {
        var connection = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable(LocalPaperLedgerPostgresFactAttribute.ConnectionVariable)!);
        Assert.Equal("127.0.0.1", connection.Host);
        Assert.Equal("moneyway_paper_ledger_test", connection.Database);
        var factory = new ContextFactory(connection.ConnectionString);
        await using var db = factory.CreateDbContext();
        var token = CancellationToken.None;
        await db.Database.MigrateAsync(token);
        var ledger = new PostgresPaperLedger(factory, TimeProvider.System);
        using var source = new PaperSessionSyntheticFixture();
        var supervisor = new SupervisedPaperSession(ledger, ledger, source, source.Verifier());
        var account = Guid.NewGuid();
        var alternate = Guid.NewGuid();
        var scope = PaperSessionSyntheticFixture.V2;
        await ledger.InitializeAsync(new(account, Guid.NewGuid(), "USD", scope, 10_000m, Evidence), token);
        await ledger.InitializeAsync(new(alternate, Guid.NewGuid(), "USD", PaperSessionSyntheticFixture.V3, 10_000m, Evidence), token);
        var id = Guid.NewGuid();
        var at = PaperSessionSyntheticFixture.At;
        var cut = PaperSessionSyntheticFixture.Cut;
        var bindingRecord = new PaperSessionBinding(id, account, scope, "US100", PaperSessionSyntheticFixture.Configuration,
            PaperSessionSyntheticFixture.Policy);
        var binding = source.Add(PaperSessionEvidenceKind.Binding, bindingRecord, at);
        Assert.Equal(PaperSessionStatus.Recorded, (await supervisor.BindAsync(binding.Reference, cut, token)).Status);
        var other = source.Add(PaperSessionEvidenceKind.Binding, bindingRecord with { AccountId = alternate, Scope = PaperSessionSyntheticFixture.V3 }, at);
        Assert.Equal(PaperSessionStatus.BindingConflict, (await supervisor.BindAsync(other.Reference, cut, token)).Status);

        async Task<string> Prepare(string position, decimal grossR)
        {
            var entry = source.AddEntry(binding.Hash, position, out var risk, amount: 2m);
            Assert.Equal(PaperSessionStatus.Recorded, (await supervisor.RecordEntryAsync(id, entry.Reference, risk.Reference, cut, token)).Status);
            var outcome = source.AddOutcome(id, position, entry.Hash, grossR);
            var preview = (await supervisor.AccountAsync(id, position, null, cut, token)).Accounting!;
            Assert.Equal(PaperOutcomeAccountingStatus.AuthorizationUnavailable, preview.Status);
            Assert.Equal(2m, preview.Valuation!.Valuation!.Entry.InitialRisk!.InitialMonetaryRisk);
            Assert.NotNull(preview.ValuationSha256);
            return source.Add(PaperSessionEvidenceKind.Approval,
                new PaperSessionApproval(entry.Hash, outcome.Hash, preview.ValuationSha256), cut).Reference;
        }

        var gain = await Prepare("profit", 1.2345m);
        var duplicate = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(_ => supervisor.AccountAsync(id, "profit", gain, cut, token)));
        Assert.Single(duplicate, result => result.Accounting?.Status == PaperOutcomeAccountingStatus.Recorded);
        Assert.Equal(7, duplicate.Count(result => result.Accounting?.Status == PaperOutcomeAccountingStatus.AlreadyRecorded));
        var loss = await Prepare("loss", -0.5m);
        Assert.Equal(PaperOutcomeAccountingStatus.Recorded, (await supervisor.AccountAsync(id, "loss", loss, cut, token)).Accounting!.Status);
        var flat = await Prepare("flat", 0m);
        Assert.Equal(PaperOutcomeAccountingStatus.Recorded, (await supervisor.AccountAsync(id, "flat", flat, cut, token)).Accounting!.Status);

        var fine = source.AddEntry(binding.Hash, "precision", out var fineRisk);
        Assert.Equal(PaperSessionStatus.Recorded, (await supervisor.RecordEntryAsync(id, fine.Reference, fineRisk.Reference, cut, token)).Status);
        source.AddOutcome(id, "precision", fine.Hash, 0.012345m);
        Assert.Equal(PaperOutcomeAccountingStatus.AmountOutsideLedgerPrecisionOrRange,
            (await supervisor.AccountAsync(id, "precision", null, cut, token)).Accounting!.Status);

        var rejected = await Prepare("rollback", 4.25m);
        await db.Database.ExecuteSqlRawAsync("""
            ALTER TABLE paper_ledger.movements ADD CONSTRAINT ck_fixture_session_failure CHECK ("Kind" <> 4 OR "Amount" <> 8.5) NOT VALID
            """, token);
        try
        {
            var error = await Assert.ThrowsAsync<DbUpdateException>(() => supervisor.AccountAsync(id, "rollback", rejected, cut, token));
            Assert.Equal(PostgresErrorCodes.CheckViolation, Assert.IsType<PostgresException>(error.InnerException).SqlState);
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE paper_ledger.movements DROP CONSTRAINT ck_fixture_session_failure", token);
        }

        var recovery = new NpgsqlConnectionStringBuilder(connection.ConnectionString) { Pooling = false };
        var recovered = new PostgresPaperLedger(new ContextFactory(recovery.ConnectionString), TimeProvider.System);
        var reopened = new SupervisedPaperSession(recovered, recovered, source, source.Verifier());
        var original = await reopened.AccountAsync(id, "profit", gain, cut.AddTicks(1), token);
        Assert.Equal(PaperOutcomeAccountingStatus.AlreadyRecorded, original.Accounting!.Status);
        Assert.Equal(10_001.469m, original.Balance!.CurrentBalance);
        Assert.Equal(4, original.Balance.Movements.Count);
        Assert.False(original.Balance.CanonicalAdmissionPermitted);
        Assert.False(original.Balance.BrokerExecutionEnabled);
        Assert.Single((await recovered.ReadAsync(alternate, token))!.Movements);
        var retry = await reopened.AccountAsync(id, "rollback", rejected, cut, token);
        Assert.Equal(PaperOutcomeAccountingStatus.Recorded, retry.Accounting!.Status);
        Assert.Equal(10_009.969m, retry.Balance!.CurrentBalance);
        var rewrite = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlRawAsync(
            """UPDATE paper_ledger.session_journal SET "PinJson" = "PinJson" WHERE false""", token));
        Assert.Equal(PostgresErrorCodes.ObjectNotInPrerequisiteState, rewrite.SqlState);
    }
}
