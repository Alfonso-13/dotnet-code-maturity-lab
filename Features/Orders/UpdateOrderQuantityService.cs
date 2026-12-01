using Microsoft.EntityFrameworkCore;

namespace DotnetCodeMaturityLab.Features.Orders;

public sealed record UpdateOrderQuantityRequest(int Quantity, long ExpectedRevision);

public enum UpdateOrderQuantityStatus { Updated, Invalid, NotFound, Conflict }

public sealed record UpdateOrderQuantityResult(UpdateOrderQuantityStatus Status, Order? Order);

public sealed class UpdateOrderQuantityService(
    IDbContextFactory<OrderDbContext> contextFactory,
    ILogger<UpdateOrderQuantityService> logger)
{
    public async Task<UpdateOrderQuantityResult> UpdateAsync(
        Guid id,
        UpdateOrderQuantityRequest request,
        CancellationToken cancellationToken = default)
    {
        using var activity = OrderTelemetry.Activities.StartActivity("order.quantity.update");
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        if (request.Quantity <= 0 || request.ExpectedRevision <= 0)
            return new(UpdateOrderQuantityStatus.Invalid, null);

        await using var database = await contextFactory.CreateDbContextAsync(cancellationToken);
        var current = await database.Orders.AsNoTracking()
            .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);
        if (current is null)
            return new(UpdateOrderQuantityStatus.NotFound, null);

        if (request.Quantity > decimal.MaxValue / current.UnitPrice)
            return new(UpdateOrderQuantityStatus.Invalid, null);

        var subtotal = request.Quantity * current.UnitPrice;
        // The WHERE predicate is the concurrency check. Only one writer can move
        // revision N to N+1, even if both read N before either reaches this SQL.
        var changed = await database.Orders
            .Where(order => order.Id == id && order.Revision == request.ExpectedRevision)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(order => order.Quantity, request.Quantity)
                .SetProperty(order => order.Subtotal, subtotal)
                .SetProperty(order => order.Revision, request.ExpectedRevision + 1),
                cancellationToken);
        if (changed == 0)
        {
            OrderTelemetry.Record("order.quantity.update", "revision-conflict", started);
            logger.LogInformation("Order quantity update rejected due to a stale revision");
            return new(UpdateOrderQuantityStatus.Conflict, null);
        }

        var updated = await database.Orders.AsNoTracking()
            .SingleAsync(order => order.Id == id, cancellationToken);
        OrderTelemetry.Record("order.quantity.update", "updated", started);
        return new(UpdateOrderQuantityStatus.Updated, updated);
    }
}
