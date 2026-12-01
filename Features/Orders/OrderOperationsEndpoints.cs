using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace DotnetCodeMaturityLab.Features.Orders;

public sealed record OutboxOperationsResponse(
    int Pending,
    int Processed,
    int NeedsReview,
    int LocalReceipts);

public static class OrderOperationsEndpoints
{
    public const string ReadPolicy = "orders.operations.read";
    public const string RatePolicy = "order-operations";

    public static IEndpointRouteBuilder MapOrderOperations(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/operations/outbox", async (
                IDbContextFactory<OrderDbContext> contextFactory,
                CancellationToken cancellationToken) =>
            {
                await using var database = await contextFactory.CreateDbContextAsync(cancellationToken);
                return Results.Ok(new OutboxOperationsResponse(
                    await database.OrderOutbox.CountAsync(entry =>
                        entry.ProcessedAtUtc == null && entry.DeadLetteredAtUtc == null,
                        cancellationToken),
                    await database.OrderOutbox.CountAsync(entry =>
                        entry.ProcessedAtUtc != null, cancellationToken),
                    await database.OrderOutbox.CountAsync(entry =>
                        entry.DeadLetteredAtUtc != null, cancellationToken),
                    await database.OrderDeliveryReceipts.CountAsync(cancellationToken)));
            })
            .WithName("GetOrderOutboxOperations")
            .WithTags("Operations")
            .RequireAuthorization(ReadPolicy)
            .RequireRateLimiting(RatePolicy)
            .Produces<OutboxOperationsResponse>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status429TooManyRequests);

        return endpoints;
    }
}
