using Microsoft.EntityFrameworkCore;

namespace DotnetCodeMaturityLab.Features.Orders;

public interface IOrderDeliverySink
{
    Task DeliverAsync(Order order, CancellationToken cancellationToken = default);
}

/// <summary>
/// A local, durable demonstration sink. A receipt means this process recorded the
/// handoff; it does not claim an email, broker message, or remote consumer ran.
/// </summary>
public sealed class SqliteOrderDeliverySink(IDbContextFactory<OrderDbContext> contextFactory)
    : IOrderDeliverySink
{
    public async Task DeliverAsync(Order order, CancellationToken cancellationToken = default)
    {
        await using var database = await contextFactory.CreateDbContextAsync(cancellationToken);
        // Delivery can succeed while acknowledging the outbox entry fails. A retry
        // therefore needs a unique business receipt, not a claim of exactly-once transport.
        await database.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT OR IGNORE INTO "OrderDeliveryReceipts" ("OrderId", "RecordedAtUtc")
            VALUES ({order.Id}, {DateTime.UtcNow})
            """, cancellationToken);
    }
}

public sealed record OutboxBatchResult(int Examined, int Delivered, int Failed);

public sealed class OrderOutboxProcessor(
    IDbContextFactory<OrderDbContext> contextFactory,
    IOrderDeliverySink sink,
    TimeProvider clock,
    ILogger<OrderOutboxProcessor> logger)
{
    public async Task<OutboxBatchResult> ProcessBatchAsync(
        int maxBatch = 20,
        CancellationToken cancellationToken = default) =>
        await ProcessAsync(maxBatch, null, sink, cancellationToken);

    /// <summary>
    /// Process one known order for an isolated local exercise. The supplied sink
    /// can inject a controlled failure without altering the production worker.
    /// </summary>
    public Task<OutboxBatchResult> ProcessOrderAsync(
        Guid orderId,
        IOrderDeliverySink deliverySink,
        CancellationToken cancellationToken = default) =>
        ProcessAsync(1, orderId, deliverySink, cancellationToken);

    private async Task<OutboxBatchResult> ProcessAsync(
        int maxBatch,
        Guid? orderId,
        IOrderDeliverySink deliverySink,
        CancellationToken cancellationToken)
    {
        if (maxBatch is < 1 or > 50)
            throw new ArgumentOutOfRangeException(nameof(maxBatch));

        var now = clock.GetUtcNow().UtcDateTime;
        await using var reader = await contextFactory.CreateDbContextAsync(cancellationToken);
        var ids = await reader.OrderOutbox.AsNoTracking()
            .Where(entry => entry.ProcessedAtUtc == null
                && entry.DeadLetteredAtUtc == null
                && (orderId == null || entry.OrderId == orderId)
                && (entry.NextAttemptAtUtc == null || entry.NextAttemptAtUtc <= now))
            .OrderBy(entry => entry.CreatedAtUtc)
            .ThenBy(entry => entry.Id)
            .Take(maxBatch)
            .Select(entry => entry.Id)
            .ToArrayAsync(cancellationToken);

        var delivered = 0;
        var failed = 0;
        foreach (var id in ids)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using var database = await contextFactory.CreateDbContextAsync(cancellationToken);
            var entry = await database.OrderOutbox.SingleAsync(item => item.Id == id, cancellationToken);
            if (entry.ProcessedAtUtc is not null) continue;

            var order = await database.Orders.AsNoTracking()
                .SingleAsync(item => item.Id == entry.OrderId, cancellationToken);
            var succeeded = false;
            try
            {
                await deliverySink.DeliverAsync(order, cancellationToken);
                succeeded = true;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Leave the intent pending. Do not store the exception text, which may
                // contain data from an external provider or its request.
                logger.LogWarning("Local outbox delivery failed; the entry remains pending for retry");
            }

            entry.RecordAttempt(succeeded, clock.GetUtcNow().UtcDateTime);
            await database.SaveChangesAsync(cancellationToken);
            if (succeeded) delivered++;
            else failed++;
        }

        return new(ids.Length, delivered, failed);
    }
}
