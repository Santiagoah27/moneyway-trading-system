using Microsoft.EntityFrameworkCore;
using MoneyWay.Application.PaperTrading;
using MoneyWay.Domain.PaperTrading;
using Npgsql;

namespace MoneyWay.Infrastructure.PaperTrading;

public sealed class PostgresPaperLedger(IDbContextFactory<PaperLedgerDbContext> factory, TimeProvider clock) : IPaperLedger, IPaperSessionJournal
{
    public async Task<PaperSessionJournalEntry?> ReadAsync(Guid sessionId, string key, CancellationToken token)
    {
        await using var db = await factory.CreateDbContextAsync(token);
        return await FindSessionRecordAsync(db, sessionId, key, token);
    }

    public async Task<PaperSessionJournalWrite> AppendAsync(PaperSessionJournalEntry entry, CancellationToken token)
    {
        await using var db = await factory.CreateDbContextAsync(token);
        var existing = await FindSessionRecordAsync(db, entry.SessionId, entry.Key, token);
        if (existing is null)
        {
            db.SessionJournal.Add(entry);
            if (await TryInsertAsync(db, token)) return PaperSessionJournalWrite.Recorded;
            existing = await FindSessionRecordAsync(db, entry.SessionId, entry.Key, token);
        }
        return existing == entry ? PaperSessionJournalWrite.AlreadyRecorded : PaperSessionJournalWrite.Conflict;
    }

    private static Task<PaperSessionJournalEntry?> FindSessionRecordAsync(PaperLedgerDbContext db, Guid sessionId, string key,
        CancellationToken token) => db.SessionJournal.AsNoTracking().SingleOrDefaultAsync(row => row.SessionId == sessionId && row.Key == key, token);

    public async Task<PaperLedgerSnapshot> InitializeAsync(PaperAccountOpening request, CancellationToken cancellationToken)
    {
        var account = PaperAccount.Create(request.Id, request.Currency, request.Scope);
        var opening = PaperMovement.Opening(account, request.OpeningId, request.InitialCapital, request.Provenance, clock.GetUtcNow());
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var existing = await ReadAsync(account.Id, cancellationToken);
        if (existing is null)
        {
            db.Accounts.Add(account);
            db.Movements.Add(opening);
            // One relational SaveChanges commits the account and its opening together.
            if (await TryInsertAsync(db, cancellationToken))
                return Snapshot(account, [opening]);
            existing = await ReadAsync(account.Id, cancellationToken);
        }
        if (existing is null || existing.Scope != account.Scope || existing.Currency != account.Currency ||
            !existing.Movements.Single(row => row.Kind == PaperMovementKind.OpeningCapital).SamePosting(opening))
            throw new PaperLedgerConflictException("The paper account identity already has different opening terms.");
        return existing;
    }

    public async Task<PaperLedgerSnapshot?> ReadAsync(Guid accountId, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var rows = await (
            from account in db.Accounts.AsNoTracking()
            where account.Id == accountId
            join movement in db.Movements.AsNoTracking() on account.Id equals movement.AccountId into movements
            from movement in movements.DefaultIfEmpty()
            orderby movement!.PostedAtUtc, movement.Id
            select new { Account = account, Movement = movement }).ToArrayAsync(cancellationToken);
        return rows.Length == 0 ? null : Snapshot(rows[0].Account, rows.Select(row => row.Movement).OfType<PaperMovement>().ToArray());
    }

    public async Task PostValuationAsync(Guid accountId, PaperValuation request, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var account = await RequireAccountAsync(db, accountId, cancellationToken);
        await PostAsync(db, PaperMovement.Valuation(account, request.Id, request.Currency, request.Scope,
            request.Amount, request.Provenance, clock.GetUtcNow()), cancellationToken);
    }

    public async Task<PaperOutcomeWriteStatus> PostOutcomeAsync(PaperAuthorizedOutcome request, CancellationToken cancellationToken)
    {
        var intent = request.Intent;
        var expected = intent.Valuation.Entry.Account;
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var account = await RequireAccountAsync(db, expected.Id, cancellationToken);
        if (account.Scope != expected.Scope || account.Currency != expected.Currency)
            throw new PaperLedgerConflictException("The persisted account has a different paper scope.");
        var evidence = new PaperProvenance("moneyway.paper-outcome.v1", intent.Valuation.Evidence.OutcomeId.ToString("D"), intent.Sha256);
        var movement = PaperMovement.GrossOutcome(account, intent.MovementId, intent.Valuation.GrossHypotheticalPnl,
            evidence, request.OutcomeTrace, clock.GetUtcNow());
        return await PostAsync(db, movement, cancellationToken);
    }

    public async Task ReverseValuationAsync(Guid accountId, Guid reversalId, Guid originalId, PaperProvenance provenance,
        CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var account = await RequireAccountAsync(db, accountId, cancellationToken);
        var original = await FindAsync(db, accountId, originalId, cancellationToken)
            ?? throw new ArgumentException("The original paper valuation does not exist.");
        await PostAsync(db, PaperMovement.Reverse(account, reversalId, original, provenance, clock.GetUtcNow()), cancellationToken);
    }

    private static PaperLedgerSnapshot Snapshot(PaperAccount account, PaperMovement[] movements)
    {
        var opening = movements.SingleOrDefault(row => row.Kind == PaperMovementKind.OpeningCapital)
            ?? throw new InvalidOperationException("The persisted account has no opening movement.");
        return new(account.Id, account.Currency, account.Scope, opening.Amount, movements.Sum(row => row.Amount),
            Array.AsReadOnly(movements));
    }

    private static async Task<PaperAccount> RequireAccountAsync(PaperLedgerDbContext db, Guid id, CancellationToken token) =>
        await db.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, token)
        ?? throw new ArgumentException("An existing paper account is required.");

    private static Task<PaperMovement?> FindAsync(PaperLedgerDbContext db, Guid accountId, Guid id, CancellationToken token) =>
        db.Movements.AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == accountId && row.Id == id, token);

    private static async Task<PaperOutcomeWriteStatus> PostAsync(PaperLedgerDbContext db, PaperMovement movement, CancellationToken token)
    {
        var existing = await FindAsync(db, movement.AccountId, movement.Id, token);
        if (existing is null)
        {
            db.Movements.Add(movement);
            if (await TryInsertAsync(db, token)) return PaperOutcomeWriteStatus.Recorded;
            existing = await FindAsync(db, movement.AccountId, movement.Id, token);
        }
        if (existing is null || !existing.SamePosting(movement))
            throw new PaperLedgerConflictException("The movement identity conflicts or the valuation is already reversed.");
        return PaperOutcomeWriteStatus.AlreadyRecorded;
    }

    private static async Task<bool> TryInsertAsync(PaperLedgerDbContext db, CancellationToken token)
    {
        try
        {
            await db.SaveChangesAsync(token);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // PostgreSQL resolves concurrent attempts; compare the committed winner after rollback.
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
