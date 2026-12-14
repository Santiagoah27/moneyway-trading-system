namespace MoneyWay.Domain.PaperTrading;

public enum PaperEvidenceClass
{
    ConditionalOhlc = 1,
    QualifiedSimulation = 2
}

public enum PaperMovementKind
{
    OpeningCapital = 1,
    ExplicitValuation = 2,
    Reversal = 3,
    GrossHypotheticalOutcome = 4
}

public sealed record PaperAccountScope(string Candidate, string Version, PaperEvidenceClass EvidenceClass)
{
    public void Validate()
    {
        PaperAccount.RequireText(Candidate, 96);
        PaperAccount.RequireText(Version, 32);
        if (!Enum.IsDefined(EvidenceClass)) throw new ArgumentException("An explicit paper evidence class is required.");
    }
}

public sealed record PaperProvenance(string Source, string Reference, string Sha256)
{
    public void Validate()
    {
        PaperAccount.RequireText(Source, 128);
        PaperAccount.RequireText(Reference, 256);
        if (Sha256 is not { Length: 64 } || Sha256.Any(c => c is not (>= '0' and <= '9' or >= 'a' and <= 'f')))
            throw new ArgumentException("A lowercase evidence SHA-256 is required.");
    }
}

public sealed class PaperAccount
{
    public const string Usd = "USD";

    private PaperAccount() { }

    public Guid Id { get; private set; }
    public string Currency { get; private set; } = null!;
    public string Candidate { get; private set; } = null!;
    public string Version { get; private set; } = null!;
    public PaperEvidenceClass EvidenceClass { get; private set; }
    public PaperAccountScope Scope => new(Candidate, Version, EvidenceClass);

    public static PaperAccount Create(Guid id, string currency, PaperAccountScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        scope.Validate();
        if (id == Guid.Empty || currency != Usd) throw new ArgumentException("An explicit USD paper account is required.");
        return new() { Id = id, Currency = currency, Candidate = scope.Candidate,
            Version = scope.Version, EvidenceClass = scope.EvidenceClass };
    }

    internal static void RequireText(string value, int max)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > max || value != value.Trim() || value.Any(char.IsControl))
            throw new ArgumentException("A bounded, nonempty evidence or candidate identifier is required.");
    }
}

public sealed class PaperMovement
{
    private PaperMovement() { }

    public Guid AccountId { get; private set; }
    public Guid Id { get; private set; }
    public string Currency { get; private set; } = null!;
    public PaperMovementKind Kind { get; private set; }
    public decimal Amount { get; private set; }
    public DateTimeOffset PostedAtUtc { get; private set; }
    public string Source { get; private set; } = null!;
    public string Reference { get; private set; } = null!;
    public string EvidenceSha256 { get; private set; } = null!;
    public Guid? ReversesId { get; private set; }
    public string? OutcomeTrace { get; private set; }

    public static PaperMovement Opening(PaperAccount account, Guid id, decimal amount, PaperProvenance evidence, DateTimeOffset at)
    {
        if (amount <= 0) throw new ArgumentException("Opening capital must be positive.");
        return Create(account, id, PaperMovementKind.OpeningCapital, amount, evidence, at);
    }

    public static PaperMovement Valuation(PaperAccount account, Guid id, string currency, PaperAccountScope scope,
        decimal? amount, PaperProvenance evidence, DateTimeOffset at)
    {
        if (currency != account.Currency || scope != account.Scope)
            throw new ArgumentException("Valuation currency and evidence scope must match the paper account.");
        if (amount is null) throw new ArgumentException("An explicit monetary valuation is required.");
        return Create(account, id, PaperMovementKind.ExplicitValuation, amount.Value, evidence, at);
    }

    public static PaperMovement Reverse(PaperAccount account, Guid id, PaperMovement original, PaperProvenance evidence, DateTimeOffset at)
    {
        if (original.AccountId != account.Id ||
            original.Kind is not (PaperMovementKind.ExplicitValuation or PaperMovementKind.GrossHypotheticalOutcome) ||
            id == original.Id || original.Amount == 0)
            throw new ArgumentException("Only a nonzero original valuation in this account can be reversed.");
        var reversal = Create(account, id, PaperMovementKind.Reversal, -original.Amount, evidence, at);
        reversal.ReversesId = original.Id;
        return reversal;
    }

    public static PaperMovement GrossOutcome(PaperAccount account, Guid id, decimal amount,
        PaperProvenance evidence, string outcomeTrace, DateTimeOffset at)
    {
        if (string.IsNullOrWhiteSpace(outcomeTrace))
            throw new ArgumentException("Original valuation and authorization trace are required.", nameof(outcomeTrace));
        var movement = Create(account, id, PaperMovementKind.GrossHypotheticalOutcome, amount, evidence, at);
        movement.OutcomeTrace = outcomeTrace;
        return movement;
    }

    public static bool CanStoreAmount(decimal amount) =>
        amount is > -1_000_000_000_000_000m and < 1_000_000_000_000_000m && decimal.Round(amount, 4) == amount;

    public bool SamePosting(PaperMovement other) =>
        AccountId == other.AccountId && Id == other.Id && Currency == other.Currency && Kind == other.Kind &&
        Amount == other.Amount && ReversesId == other.ReversesId &&
        Source == other.Source && Reference == other.Reference && EvidenceSha256 == other.EvidenceSha256;

    private static PaperMovement Create(PaperAccount account, Guid id, PaperMovementKind kind, decimal amount,
        PaperProvenance evidence, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        evidence.Validate();
        if (id == Guid.Empty || at == default || at.Offset != TimeSpan.Zero)
            throw new ArgumentException("An explicit movement identity and UTC posting time are required.");
        if (!CanStoreAmount(amount) || (amount == 0 && kind != PaperMovementKind.GrossHypotheticalOutcome))
            throw new ArgumentException("The USD amount is outside the precision, range, or zero-value policy for this movement.");
        // Match PostgreSQL timestamp precision on the initial response and after recovery.
        at = new DateTimeOffset(at.Ticks - at.Ticks % TimeSpan.TicksPerMicrosecond, TimeSpan.Zero);
        return new() { AccountId = account.Id, Id = id, Currency = account.Currency, Kind = kind, Amount = amount,
            PostedAtUtc = at, Source = evidence.Source, Reference = evidence.Reference, EvidenceSha256 = evidence.Sha256 };
    }
}
