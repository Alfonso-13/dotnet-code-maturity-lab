using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace DotnetCodeMaturityLab.Features.Orders;

public sealed record OrderIdempotencyResult(Order? Order, bool Replayed, bool Conflict);

public sealed class OrderIdempotencyService(
    IDbContextFactory<OrderDbContext> contextFactory,
    ILogger<OrderIdempotencyService> logger)
{
    public async Task<OrderIdempotencyResult> CreateAsync(
        string key,
        CreateOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        using var activity = OrderTelemetry.Activities.StartActivity("order.create");
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var productCode = request.ProductCode!.Trim();
        // Canonicalize equivalent JSON representations before hashing. The key is scoped
        // to one order creation operation, and the hash detects accidental key reuse.
        var canonical = $"{productCode.Length}:{productCode}:{request.Quantity}:{request.UnitPrice.ToString("G29", CultureInfo.InvariantCulture)}";
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));

        await using var database = await contextFactory.CreateDbContextAsync(cancellationToken);
        // SQLite's immediate write transaction serializes competing requests before the
        // read. The unique key and order are committed together, so a retry never sees
        // a recorded key without its order or creates a second order for the same key.
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var previous = await database.OrderRequestKeys
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Key == key, cancellationToken);
        if (previous is not null)
        {
            if (previous.Fingerprint != fingerprint)
            {
                OrderTelemetry.Record("order.create", "key-conflict", started);
                logger.LogInformation("Order creation rejected because an idempotency key was reused with different data");
                return new OrderIdempotencyResult(null, false, true);
            }

            var stored = await database.Orders
                .AsNoTracking()
                .SingleAsync(order => order.Id == previous.OrderId, cancellationToken);
            OrderTelemetry.Record("order.create", "replayed", started);
            logger.LogInformation("Order creation replayed; no new order was written");
            return new OrderIdempotencyResult(stored, true, false);
        }

        var created = new Order(Guid.NewGuid(), productCode, request.Quantity, request.UnitPrice);
        database.Orders.Add(created);
        database.OrderRequestKeys.Add(new OrderRequestKey(key, fingerprint, created.Id));
        database.OrderOutbox.Add(new OrderOutboxEntry(created.Id));
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        OrderTelemetry.Record("order.create", "created", started);
        logger.LogInformation("Order created with durable idempotency protection");
        return new OrderIdempotencyResult(created, false, false);
    }
}
