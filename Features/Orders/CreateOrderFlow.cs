using DotnetCodeMaturityLab.Features.Localization;

namespace DotnetCodeMaturityLab.Features.Orders;

public enum CreateOrderFlowStatus { Created, Invalid, KeyConflict }

public sealed record CreateOrderFlowResult(
    CreateOrderFlowStatus Status,
    Order? Order,
    IReadOnlyDictionary<string, string[]> Errors,
    bool Replayed);

/// <summary>
/// Chooses the ordinary or durable idempotent creation path after the HTTP layer
/// has parsed the optional key. Both paths return one application-level outcome.
/// </summary>
public sealed class CreateOrderFlow(
    CreateOrderService creation,
    OrderIdempotencyService idempotency)
{
    public async Task<CreateOrderFlowResult> CreateAsync(
        CreateOrderRequest request,
        string? idempotencyKey,
        AppLanguage language,
        CancellationToken cancellationToken = default)
    {
        if (idempotencyKey is null)
        {
            var result = await creation.CreateAsync(request, language, cancellationToken);
            return result.IsSuccess
                ? new(CreateOrderFlowStatus.Created, result.Order, result.Errors, false)
                : new(CreateOrderFlowStatus.Invalid, null, result.Errors, false);
        }

        // The idempotent service needs a valid product code to compute its stable
        // fingerprint before opening a transaction. Validate the public request first.
        var errors = CreateOrderService.Validate(request, language);
        if (errors.Count > 0)
            return new(CreateOrderFlowStatus.Invalid, null, errors, false);

        var outcome = await idempotency.CreateAsync(idempotencyKey, request, cancellationToken);
        return outcome.Conflict
            ? new(CreateOrderFlowStatus.KeyConflict, null, errors, false)
            : new(CreateOrderFlowStatus.Created, outcome.Order, errors, outcome.Replayed);
    }
}
