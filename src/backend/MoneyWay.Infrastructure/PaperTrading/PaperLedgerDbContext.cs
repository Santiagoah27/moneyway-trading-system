using Microsoft.EntityFrameworkCore;
using MoneyWay.Application.PaperTrading;
using MoneyWay.Domain.PaperTrading;

namespace MoneyWay.Infrastructure.PaperTrading;

public sealed class PaperLedgerDbContext(DbContextOptions<PaperLedgerDbContext> options) : DbContext(options)
{
    internal DbSet<PaperAccount> Accounts => Set<PaperAccount>();
    internal DbSet<PaperMovement> Movements => Set<PaperMovement>();
    internal DbSet<PaperSessionJournalEntry> SessionJournal => Set<PaperSessionJournalEntry>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("paper_ledger");
        var account = model.Entity<PaperAccount>();
        account.ToTable("accounts", table =>
        {
            table.HasCheckConstraint("ck_paper_accounts_currency", """ "Currency" = 'USD' """);
            table.HasCheckConstraint("ck_paper_accounts_evidence_class", """ "EvidenceClass" IN (1, 2) """);
        });
        account.HasKey(row => row.Id);
        account.HasAlternateKey(row => new { row.Id, row.Currency });
        account.Ignore(row => row.Scope);
        account.Property(row => row.Currency).HasMaxLength(3);
        account.Property(row => row.Candidate).HasMaxLength(96);
        account.Property(row => row.Version).HasMaxLength(32);

        var movement = model.Entity<PaperMovement>();
        movement.ToTable("movements", table =>
        {
            table.HasCheckConstraint("ck_paper_movements_shape", """
                ("Kind" = 1 AND "Amount" > 0 AND "ReversesId" IS NULL AND "OutcomeTrace" IS NULL)
                OR ("Kind" = 2 AND "Amount" <> 0 AND "ReversesId" IS NULL AND "OutcomeTrace" IS NULL)
                OR ("Kind" = 3 AND "Amount" <> 0 AND "ReversesId" <> "Id" AND "ReversesId" IS NOT NULL AND "OutcomeTrace" IS NULL)
                OR ("Kind" = 4 AND "ReversesId" IS NULL AND "OutcomeTrace" IS NOT NULL AND length("OutcomeTrace") BETWEEN 1 AND 16384)
                """.ReplaceLineEndings("\n"));
        });
        movement.HasKey(row => new { row.AccountId, row.Id });
        movement.HasIndex(row => row.AccountId).IsUnique().HasFilter(""" "Kind" = 1 """);
        movement.HasIndex(row => new { row.AccountId, row.ReversesId }).IsUnique();
        movement.HasIndex(row => new { row.AccountId, row.Reference }).IsUnique().HasFilter(""" "Kind" = 4 """);
        movement.Property(row => row.Currency).HasMaxLength(3);
        movement.Property(row => row.Amount).HasPrecision(19, 4);
        movement.Property(row => row.Source).HasMaxLength(128);
        movement.Property(row => row.Reference).HasMaxLength(256);
        movement.Property(row => row.EvidenceSha256).HasMaxLength(64);
        movement.HasOne<PaperAccount>().WithMany().HasForeignKey(row => new { row.AccountId, row.Currency })
            .HasPrincipalKey(row => new { row.Id, row.Currency }).OnDelete(DeleteBehavior.Restrict);
        movement.HasOne<PaperMovement>().WithMany().HasForeignKey(row => new { row.AccountId, row.ReversesId })
            .OnDelete(DeleteBehavior.Restrict);

        var journal = model.Entity<PaperSessionJournalEntry>();
        journal.ToTable("session_journal");
        journal.HasKey(row => new { row.SessionId, row.Key });
        journal.Property(row => row.Key).HasMaxLength(262);
        journal.Property(row => row.PinJson).HasMaxLength(4096);
        journal.HasOne<PaperAccount>().WithMany().HasForeignKey(row => row.AccountId).OnDelete(DeleteBehavior.Restrict);
    }
}
