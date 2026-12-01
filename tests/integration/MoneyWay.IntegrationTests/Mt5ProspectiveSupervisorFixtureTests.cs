namespace MoneyWay.IntegrationTests;

public sealed class Mt5ProspectiveSupervisorFixtureTests
{
    [Fact]
    public void BuildIsolatedProspectiveSupervisorSequence()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        fixture.Add();
        for (var sequence = 2; sequence <= 5; sequence++)
            fixture.Add(sequence, sequence - 1);
        fixture.AddUnavailable(6, 5);
        fixture.ChangeRecord(6, record => record["previous_committed_m1_head_native"] =
            Mt5ReceiptSyntheticFixture.Native(Mt5ReceiptSyntheticFixture.Head + 240));
        fixture.Add(7, 6);
        fixture.ChangeRecord(7, record => record["previous_committed_m1_head_native"] =
            Mt5ReceiptSyntheticFixture.Native(Mt5ReceiptSyntheticFixture.Head + 240));
        fixture.Add(8, 7);

        var prefix = new MoneyWay.Infrastructure.MarketData.Mt5.LocalMt5CollectorReceiptReader().Read(fixture.DirectoryPath);
        Assert.Equal(8, prefix.Records.Count);
        Assert.All(prefix.Records, value => Assert.True(value.ReceiptIntegrityValidated));
        Assert.False(prefix.Records.Single(value => value.Observation!.Metadata.Sequence == 6).CompleteNativeSampleObserved);

        var destination = Environment.GetEnvironmentVariable("MONEYWAY_SUPERVISOR_SYNTHETIC_FIXTURE");
        if (string.IsNullOrWhiteSpace(destination)) return;
        Assert.True(Path.IsPathFullyQualified(destination));
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(fixture.DirectoryPath))
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
    }
}
