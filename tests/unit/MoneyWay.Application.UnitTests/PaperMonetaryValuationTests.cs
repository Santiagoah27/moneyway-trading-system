using MoneyWay.Application.PaperTrading;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.PaperTrading;

namespace MoneyWay.Application.UnitTests;

public sealed class PaperMonetaryValuationTests
{
    private const string PositionId = "synthetic-entry-01";
    private static readonly DateTimeOffset EntryAt = new(2026, 12, 13, 14, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset SettledAt = EntryAt.AddMinutes(10);
    private static readonly DateTimeOffset Cut = SettledAt.AddSeconds(1);
    private static readonly PaperAccountScope Scope = new("SyntheticLifecycle", "2", PaperEvidenceClass.ConditionalOhlc);
    private static readonly PaperAccount Account = PaperAccount.Create(Guid.Parse("00000001-0000-0000-0000-000000000000"), "USD", Scope);
    private static readonly PaperProvenance Policy = new("synthetic-config", "allocation-v1", new string('a', 64));
    private static readonly PaperProvenance Evidence = new("synthetic-replay", "resolved-position", new string('b', 64));
    private static readonly PaperEntryRiskAllocation Allocation = new(Guid.Parse("00000002-0000-0000-0000-000000000000"),
        PositionId, Account.Id, Scope, "USD", 25.12345m, EntryAt.AddMinutes(-2), EntryAt.AddMinutes(-1), Policy);

    private static PaperSimulatedEntry Entry(PaperEntryRiskAllocation? allocation) => new(PositionId, Account, EntryAt, EntryAt, allocation);

    private static PaperOutcomeEvidence Outcome(decimal grossR = 1.234567m) => new(
        Guid.Parse("00000003-0000-0000-0000-000000000000"), Account.Id, Scope,
        new(PositionId, ResearchOutcomeState.Resolved, SettledAt, grossR), Cut, Evidence);

    [Fact]
    public void ValuesPositiveNegativeAndZeroAtSourcePrecision()
    {
        var entry = Entry(Allocation);
        foreach (var (grossR, expected) in new[] { (1.234567m, 31.01658229615m), (-1.234567m, -31.01658229615m), (0m, 0m) })
        {
            var outcome = Outcome(grossR);
            var result = PaperMonetaryValuation.Evaluate(entry, [outcome], Cut);
            Assert.Equal(PaperValuationStatus.Valued, result.Status);
            var valuation = Assert.IsType<PaperGrossMonetaryValuation>(result.Valuation);
            Assert.Equal(expected, valuation.GrossHypotheticalPnl);
            Assert.Equal(grossR, valuation.Evidence.Outcome.GrossR);
            Assert.Same(Allocation, valuation.Entry.InitialRisk);
            Assert.Equal(Evidence, valuation.Evidence.Provenance);
            Assert.Equal(PaperCostAvailability.Unknown, valuation.CostAvailability);
            Assert.False(valuation.CanonicalAdmissionPermitted);
            Assert.False(valuation.OperationalSignal);
        }
    }

    [Fact]
    public void RequiresAnExplicitMatchingRiskAlreadyVisibleBeforeEntry()
    {
        Assert.Equal(PaperValuationStatus.RiskAllocationUnavailable,
            PaperMonetaryValuation.Evaluate(Entry(null), [Outcome()], Cut).Status);
        PaperEntryRiskAllocation[] invalid =
        [
            Allocation with { InitialMonetaryRisk = 0 },
            Allocation with { InitialMonetaryRisk = -1 },
            Allocation with { PolicyEvidence = Policy with { Sha256 = "" } },
            Allocation with { AccountId = Guid.NewGuid() },
            Allocation with { Scope = Scope with { Version = "3" } },
            Allocation with { Scope = Scope with { EvidenceClass = PaperEvidenceClass.QualifiedSimulation } },
            Allocation with { PositionId = "other-position" },
            Allocation with { Currency = "EUR" },
            Allocation with { AvailableAtUtc = EntryAt },
            Allocation with { AvailableAtUtc = EntryAt.AddTicks(1) },
            Allocation with { EstablishedAtUtc = EntryAt.AddSeconds(-1) }
        ];
        foreach (var risk in invalid)
            Assert.Equal(new PaperMonetaryValuationResult(PaperValuationStatus.RiskAllocationInvalid),
                PaperMonetaryValuation.Evaluate(Entry(risk), [Outcome()], Cut));
    }

    [Fact]
    public void LaterAllocationsDoNotChangeTheRiskCapturedAtEntry()
    {
        var entry = Entry(Allocation);
        var later = Allocation with { InitialMonetaryRisk = 900, EstablishedAtUtc = Cut, AvailableAtUtc = Cut };
        Assert.Equal(PaperValuationStatus.RiskAllocationInvalid,
            PaperMonetaryValuation.Evaluate(Entry(later), [Outcome()], Cut).Status);
        Assert.Equal(31.01658229615m, PaperMonetaryValuation.Evaluate(entry, [Outcome()], Cut).Valuation!.GrossHypotheticalPnl);
        Assert.Same(Allocation, entry.InitialRisk);
    }

    [Theory]
    [InlineData(ResearchOutcomeState.Incomplete)]
    [InlineData(ResearchOutcomeState.Ambiguous)]
    [InlineData(ResearchOutcomeState.Rejected)]
    public void UnresolvedStateHasNoMonetaryValue(ResearchOutcomeState state)
    {
        var outcome = Outcome() with { Outcome = new(PositionId, state) };
        Assert.Equal(new PaperMonetaryValuationResult(PaperValuationStatus.OutcomeNotResolved),
            PaperMonetaryValuation.Evaluate(Entry(Allocation), [outcome], Cut));
    }

    [Fact]
    public void RejectsConflictingOutcomesOnceTheyAreObservable()
    {
        var original = Outcome();
        var later = Outcome(-1) with { AvailableAtUtc = Cut.AddSeconds(1) };
        var entry = Entry(Allocation);
        var baseline = PaperMonetaryValuation.Evaluate(entry, [original], Cut);
        Assert.Equal(baseline, PaperMonetaryValuation.Evaluate(entry, [later, original, original], Cut));
        Assert.Equal(PaperValuationStatus.OutcomeConflict,
            PaperMonetaryValuation.Evaluate(entry, [later, original], later.AvailableAtUtc).Status);
        Assert.Equal(PaperValuationStatus.OutcomeConflict,
            PaperMonetaryValuation.Evaluate(entry, [original, later with { AvailableAtUtc = Cut }], Cut).Status);
    }

    [Fact]
    public void EntryOutcomeAndTheirEvidenceAreBoundToTheCausalCut()
    {
        var outcome = Outcome();
        var entry = Entry(Allocation);
        Assert.Equal(PaperValuationStatus.EntryUnavailable,
            PaperMonetaryValuation.Evaluate(entry, [outcome], EntryAt.AddTicks(-1)).Status);
        Assert.Equal(PaperValuationStatus.OutcomeUnavailable,
            PaperMonetaryValuation.Evaluate(entry, [outcome], Cut.AddTicks(-1)).Status);
        var incomplete = outcome with { Outcome = new(PositionId, ResearchOutcomeState.Incomplete), AvailableAtUtc = EntryAt };
        Assert.Equal(PaperValuationStatus.OutcomeNotResolved,
            PaperMonetaryValuation.Evaluate(entry, [outcome, incomplete], Cut.AddTicks(-1)).Status);
        Assert.Equal(PaperValuationStatus.Valued,
            PaperMonetaryValuation.Evaluate(entry, [outcome, incomplete], Cut).Status);

        foreach (var invalid in new[] {
            outcome with { AccountId = Guid.Empty },
            outcome with { Scope = Scope with { Candidate = "other-candidate" } },
            outcome with { Scope = Scope with { EvidenceClass = PaperEvidenceClass.QualifiedSimulation } },
            outcome with { Outcome = outcome.Outcome with { MarketEventId = "other-position" } },
            outcome with { Outcome = outcome.Outcome with { ExitUtc = Cut.AddTicks(1) } },
            outcome with { Outcome = outcome.Outcome with { GrossR = null } },
            outcome with { Provenance = Evidence with { Sha256 = "" } } })
            Assert.Equal(PaperValuationStatus.OutcomeEvidenceInvalid,
                PaperMonetaryValuation.Evaluate(entry, [invalid], Cut).Status);
    }

    [Fact]
    public void PreservesQualifiedSimulationClassAndOnlyReferencesSourceCostEvidence()
    {
        var scope = Scope with { EvidenceClass = PaperEvidenceClass.QualifiedSimulation };
        var account = PaperAccount.Create(Account.Id, "USD", scope);
        var entry = new PaperSimulatedEntry(PositionId, account, EntryAt, EntryAt, Allocation with { Scope = scope });
        var evidence = Outcome();
        evidence = evidence with { Scope = scope, Outcome = evidence.Outcome with { NetR = 1, CostEvidenceId = "source-evidence" } };
        var result = PaperMonetaryValuation.Evaluate(entry, [evidence], Cut).Valuation!;
        Assert.Equal(PaperEvidenceClass.QualifiedSimulation, result.Entry.Account.EvidenceClass);
        Assert.Equal(PaperCostAvailability.ReferencedBySource, result.CostAvailability);
        Assert.Equal(31.01658229615m, result.GrossHypotheticalPnl);
        Assert.False(result.CanonicalAdmissionPermitted);
    }

    [Fact]
    public void NeverRoundsAnUnrepresentableMonetaryAmount()
    {
        Assert.Equal(PaperValuationStatus.AmountNotExactlyRepresentable,
            PaperMonetaryValuation.Evaluate(Entry(Allocation with { InitialMonetaryRisk = decimal.MaxValue }), [Outcome(2)], Cut).Status);
        Assert.Equal(PaperValuationStatus.AmountNotExactlyRepresentable,
            PaperMonetaryValuation.Evaluate(Entry(Allocation with { InitialMonetaryRisk = 0.0000000000000000000000000001m }),
                [Outcome(0.01m)], Cut).Status);
        Assert.Equal(PaperValuationStatus.Valued,
            PaperMonetaryValuation.Evaluate(Entry(Allocation with { InitialMonetaryRisk = decimal.MaxValue }), [Outcome(1)], Cut).Status);
    }
}
