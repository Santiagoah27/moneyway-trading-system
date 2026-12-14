using MoneyWay.Domain.PaperTrading;

namespace MoneyWay.Domain.UnitTests;

public sealed class PaperLedgerTests
{
    private static readonly PaperAccountScope Scope = new("SyntheticLedger", "2", PaperEvidenceClass.ConditionalOhlc);
    private static readonly PaperProvenance Evidence = new("fixture", "capital authorization", new string('a', 64));
    private static readonly DateTimeOffset At = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.00001")]
    [InlineData("1000000000000000")]
    public void OpeningRejectsInvalidAmounts(string amount)
    {
        var account = PaperAccount.Create(Guid.NewGuid(), "USD", Scope);
        Assert.Throws<ArgumentException>(() =>
            PaperMovement.Opening(account, Guid.NewGuid(), decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture), Evidence, At));
    }

    [Fact]
    public void OnlyExplicitMatchingValuationsCanChangeBalance()
    {
        var account = PaperAccount.Create(Guid.NewGuid(), "USD", Scope);
        var id = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => PaperAccount.Create(account.Id, "EUR", Scope));
        Assert.Throws<ArgumentException>(() => PaperAccount.Create(account.Id, "USD", Scope with { EvidenceClass = (PaperEvidenceClass)3 }));
        Assert.Throws<ArgumentException>(() => PaperMovement.Valuation(account, id, "EUR", Scope, 1m, Evidence, At));
        Assert.Throws<ArgumentException>(() => PaperMovement.Valuation(account, id, "USD", Scope with { Version = "3" }, 1m, Evidence, At));
        Assert.Throws<ArgumentException>(() => PaperMovement.Valuation(account, id, "USD", Scope, null, Evidence, At));
        Assert.Throws<ArgumentException>(() => PaperMovement.Valuation(account, id, "USD", Scope, 1m, Evidence with { Sha256 = "unknown" }, At));
        var original = PaperMovement.Valuation(account, id, "USD", Scope, -0.0001m, Evidence, At);
        var reversal = PaperMovement.Reverse(account, Guid.NewGuid(), original, Evidence, At.AddSeconds(1));
        Assert.Equal(0.0001m, reversal.Amount);
        Assert.Equal(id, reversal.ReversesId);
        Assert.Equal(-0.0001m, original.Amount);
        Assert.Throws<ArgumentException>(() => PaperMovement.Reverse(account, Guid.NewGuid(), reversal, Evidence, At));
        var opening = PaperMovement.Opening(account, Guid.NewGuid(), 10_000m, Evidence, At);
        Assert.Throws<ArgumentException>(() => PaperMovement.Reverse(account, Guid.NewGuid(), opening, Evidence, At));
    }
}
