using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MoneyWay.Infrastructure.PaperTrading;

public sealed class PaperLedgerDesignTimeFactory : IDesignTimeDbContextFactory<PaperLedgerDbContext>
{
    public PaperLedgerDbContext CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<PaperLedgerDbContext>()
            .UseNpgsql("Host=127.0.0.1;Port=1;Database=moneyway_paper_ledger_design;Username=design",
                postgres => postgres.SetPostgresVersion(18, 0))
            .Options);
}
