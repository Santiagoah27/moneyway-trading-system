namespace MoneyWay.Worker;

internal static class WorkerEntryPoint
{
    private static async Task<int> Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "nasdaq-target-identity")
            return NasdaqTargetIdentityCommand.Execute(args, Console.Out, Console.Error);

        if (args.Length > 0 && args[0] == "nasdaq-entry-risk")
            return NasdaqEntryRiskCommand.Execute(args, Console.Out, Console.Error);

        if (args.Length > 0 && args[0] == "nasdaq-contextual-tp")
            return NasdaqProfitProtectionCommand.Execute(args, Console.Out, Console.Error);

        if (args.Length > 0 && args[0] == "nasdaq-exposed-v5-benchmark")
            return NasdaqExposedBenchmarkCommand.Execute(args, Console.Out, Console.Error);

        if (args.Length > 0 && args[0] == "nasdaq-controlled-retrospective")
            return new NasdaqControlledRetrospectiveCommand().Execute(args, Console.Out, Console.Error);

        if (args.Length > 0 && args[0] == "nasdaq-retrospective-development")
        {
            return new NasdaqRetrospectiveDevelopmentCommand().Execute(args, Console.Out, Console.Error);
        }

        if (args.Length > 0 && args[0] == "nasdaq-h4-development")
        {
            return new NasdaqH4DevelopmentCommand().Execute(args, Console.Out, Console.Error);
        }

        if (args.Length > 0 && args[0] == "nasdaq-standard-review")
        {
            return new NasdaqStandardReviewCommand().Execute(args, Console.Out, Console.Error);
        }

        if (args.Length > 0 && args[0] == "nasdaq-validation-protocol")
        {
            return new NasdaqValidationProtocolCommand().Execute(args, Console.Out, Console.Error);
        }

        if (args.Length > 0 && args[0] == "nasdaq-evidence-readiness")
        {
            return new NasdaqEvidenceReadinessCommand().Execute(args, Console.Out, Console.Error);
        }

        if (args.Length > 0 && args[0] == "nasdaq-window-research")
        {
            return new NasdaqTradingWindowResearchCommand().Execute(args, Console.Out, Console.Error);
        }

        if (args.Length > 0 && args[0] == "m5-fvg-research")
        {
            return new M5FvgResearchCommand().Execute(args, Console.Out, Console.Error);
        }

        if (args.Length > 0 && args[0] == "h4-structure-research")
        {
            return new H4StructureResearchCommand().Execute(args, Console.Out, Console.Error);
        }

        if (args.Length > 0 && args[0] == "nasdaq-session-liquidity")
        {
            return new NasdaqSessionLiquidityResearchCommand().Execute(args, Console.Out, Console.Error);
        }

        if (args.Length > 0 && args[0] == "m5-swing-lab")
        {
            return new M5SwingLabCommand().Execute(args, Console.Out, Console.Error);
        }

        if (args.Length > 0 && args[0] == "mt5-timestamp-witness")
        {
            return await new Mt5TimestampWitnessCommand().ExecuteAsync(args, Console.Out, Console.Error);
        }

        if (args.Length > 0 && args[0] == "mt5-causal-availability")
        {
            return new Mt5CausalAvailabilityCommand().Execute(args, Console.Out, Console.Error);
        }

        if (args.Length > 0 && args[0] == "mt5-lifecycle")
        {
            return new Mt5LifecycleCommand().Execute(args, Console.Out, Console.Error);
        }

        if (args.Length > 0 && string.Equals(args[0], "mt5-receipt", StringComparison.Ordinal))
        {
            if (args.Length > 1 && args[1] == "observe")
            {
                using var cancellation = new CancellationTokenSource();
                ConsoleCancelEventHandler cancel = (_, eventArgs) =>
                {
                    eventArgs.Cancel = true;
                    cancellation.Cancel();
                };
                Console.CancelKeyPress += cancel;
                try
                {
                    using var control = args.Contains("--stop-on-stdin-eof", StringComparer.Ordinal) ? Console.OpenStandardInput() : null;
                    return await new Mt5ReceiptObservationCommand().ExecuteAsync(args, Console.Out, Console.Error, cancellation.Token, control);
                }
                finally
                {
                    Console.CancelKeyPress -= cancel;
                }
            }
            return new Mt5ReceiptCommand().Execute(args, Console.Out, Console.Error);
        }

        if (args.Length > 0 && string.Equals(args[0], "replay-csv", StringComparison.Ordinal))
        {
            return new HistoricalReplayCommand().Execute(args, Console.Out, Console.Error);
        }

        var builder = Host.CreateApplicationBuilder(args);
        builder.Services.AddHostedService<Worker>();
        if (builder.Configuration["NasdaqConditionalDemo:ManifestPath"] is not null)
            builder.Services.AddHostedService<NasdaqConditionalDemoObserver>();

        var host = builder.Build();
        host.Run();
        return 0;
    }
}
