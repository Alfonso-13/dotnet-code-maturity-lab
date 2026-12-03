using DotnetCodeMaturityLab.Features.Localization;

namespace DotnetCodeMaturityLab.Features.Orders;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/orders")
            .WithTags("Orders");

        group.MapPost("/", CreateOrder)
            .WithName("CreateOrder")
            .Produces<CreateOrderResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem();

        group.MapGet("/", GetOrders)
            .WithName("GetOrders")
            .Produces<IReadOnlyCollection<CreateOrderResponse>>();

        group.MapGet("/{id:guid}", GetOrder)
            .WithName("GetOrderById")
            .Produces<CreateOrderResponse>()
            .Produces(StatusCodes.Status404NotFound);

        group.MapPatch("/{id:guid}/quantity", UpdateQuantity)
            .WithName("UpdateOrderQuantity")
            .Produces<CreateOrderResponse>()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem();

        return endpoints;
    }

    private static async Task<IResult> CreateOrder(
        CreateOrderRequest request,
        CreateOrderService service,
        OrderIdempotencyService idempotency,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        // The localized teaching UI passes Accept-Language, while API callers that
        // omit it retain the existing English validation contract.
        var language = RequestLanguage(httpContext);
        var keyHeader = httpContext.Request.Headers["Idempotency-Key"];
        if (keyHeader.Count > 0)
        {
            var key = keyHeader.ToString();
            if (keyHeader.Count != 1 || key.Length is < 1 or > 128 || key.Any(character => character is < '!' or > '~'))
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["Idempotency-Key"] = [OrderApiText.InvalidIdempotencyKey.Get(language)]
                });

            var errors = CreateOrderService.Validate(request, language);
            if (errors.Count > 0)
                return Results.ValidationProblem(errors);

            var outcome = await idempotency.CreateAsync(key, request, cancellationToken);
            if (outcome.Conflict)
                return Results.Problem(
                    title: OrderApiText.IdempotencyConflictTitle.Get(language),
                    detail: OrderApiText.IdempotencyConflictDetail.Get(language),
                    statusCode: StatusCodes.Status409Conflict);

            if (outcome.Replayed)
                httpContext.Response.Headers["Idempotency-Replayed"] = "true";

            var saved = CreateOrderResponse.FromOrder(outcome.Order!);
            return Results.Created($"/api/orders/{saved.Id}", saved);
        }

        var result = await service.CreateAsync(request, language, cancellationToken);

        if (!result.IsSuccess)
        {
            return Results.ValidationProblem(result.Errors);
        }

        var response = CreateOrderResponse.FromOrder(result.Order!);

        return Results.Created($"/api/orders/{response.Id}", response);
    }

    private static async Task<IResult> GetOrders(
        IOrderStore store,
        CancellationToken cancellationToken) =>
        Results.Ok((await store.GetAllAsync(cancellationToken)).Select(CreateOrderResponse.FromOrder));

    private static async Task<IResult> GetOrder(
        Guid id,
        IOrderStore store,
        CancellationToken cancellationToken)
    {
        var order = await store.FindAsync(id, cancellationToken);

        return order is null
            ? Results.NotFound()
            : Results.Ok(CreateOrderResponse.FromOrder(order));
    }

    private static async Task<IResult> UpdateQuantity(
        Guid id,
        UpdateOrderQuantityRequest request,
        UpdateOrderQuantityService service,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await service.UpdateAsync(id, request, cancellationToken);
        var language = RequestLanguage(httpContext);
        return result.Status switch
        {
            UpdateOrderQuantityStatus.Updated => Results.Ok(CreateOrderResponse.FromOrder(result.Order!)),
            UpdateOrderQuantityStatus.NotFound => Results.NotFound(),
            UpdateOrderQuantityStatus.Invalid => Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(request.Quantity)] = [OrderApiText.InvalidQuantityOrRevision.Get(language)]
            }),
            _ => Results.Problem(
                title: OrderApiText.RevisionConflictTitle.Get(language),
                detail: OrderApiText.RevisionConflictDetail.Get(language),
                statusCode: StatusCodes.Status409Conflict)
        };
    }

    private static AppLanguage RequestLanguage(HttpContext context) =>
        context.Request.Headers.AcceptLanguage.ToString().StartsWith("es", StringComparison.OrdinalIgnoreCase)
            ? AppLanguage.Spanish
            : AppLanguage.English;
}
