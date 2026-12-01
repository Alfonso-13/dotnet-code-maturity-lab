namespace DotnetCodeMaturityLab.Features.Orders;

/// <summary>
/// Optional local background pump. It is disabled by default so the Senior
/// laboratory can reproduce a pending entry and explicitly trigger recovery.
/// </summary>
public sealed class OrderOutboxWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<OrderOutboxWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        try
        {
            do
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var processor = scope.ServiceProvider.GetRequiredService<OrderOutboxProcessor>();
                    await processor.ProcessBatchAsync(cancellationToken: stoppingToken);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    // An entry remains pending if a batch fails. Retry on the next tick
                    // without recording exception text that might include provider data.
                    logger.LogError("Local outbox batch failed with {FailureType}; retrying later",
                        exception.GetType().Name);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host shutdown should not be reported as a failed delivery.
        }
    }
}
