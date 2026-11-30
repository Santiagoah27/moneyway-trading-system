namespace MoneyWay.Worker;

internal sealed class ScheduledObservationDeadline(DateTimeOffset utc, TimeProvider clock)
{
    private static readonly TimeSpan ClockCheckInterval = TimeSpan.FromMilliseconds(250);

    internal DateTimeOffset Utc { get; } = utc;
    internal bool Expired => clock.GetUtcNow() >= Utc;

    internal void Check(CancellationToken cancellationToken)
    {
        if (Expired) throw new DeadlineReachedException();
        cancellationToken.ThrowIfCancellationRequested();
    }

    internal Task<T> InspectAsync<T>(Func<T> inspect, CancellationToken cancellationToken) =>
        RunAsync(token => Task.Run(() =>
        {
            Check(token);
            return inspect();
        }, token), cancellationToken);

    internal Task WaitAsync(TimeSpan interval, Func<TimeSpan, CancellationToken, Task> wait,
        CancellationToken cancellationToken) =>
        RunAsync(async token =>
        {
            var remaining = Remaining();
            await wait(interval < remaining ? interval : remaining, token);
            return true;
        }, cancellationToken);

    private TimeSpan Remaining()
    {
        var remaining = Utc - clock.GetUtcNow();
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    private async Task<T> RunAsync<T>(Func<CancellationToken, Task<T>> start, CancellationToken cancellationToken)
    {
        Check(cancellationToken);
        using var operation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var pending = start(operation.Token);
        try
        {
            while (!pending.IsCompleted)
            {
                Check(cancellationToken);
                var remaining = Remaining();
                var poll = remaining < ClockCheckInterval ? remaining : ClockCheckInterval;
                // A short monotonic timer also makes us re-read the absolute clock when it jumps.
                await Task.WhenAny(pending, Task.Delay(poll, clock, operation.Token));
            }
            Check(cancellationToken);
            return await pending;
        }
        finally
        {
            operation.Cancel();
            // The scheduled CLI exits even if a synchronous local I/O call is stuck in the OS.
            // It cannot publish a late result or launch another pass.
            _ = pending.ContinueWith(task => _ = task.Exception, CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }
    }

    internal sealed class DeadlineReachedException : Exception;
}
