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
        var language = httpContext.Request.Headers.AcceptLanguage.ToString()
            .StartsWith("es", StringComparison.OrdinalIgnoreCase)
            ? AppLanguage.Spanish
            : AppLanguage.English;
        var keyHeader = httpContext.Request.Headers["Idempotency-Key"];
        if (keyHeader.Count > 0)
        {
            var key = keyHeader.ToString();
            if (keyHeader.Count != 1 || key.Length is < 1 or > 128 || key.Any(character => character is < '!' or > '~'))
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["Idempotency-Key"] = ["Provide one printable ASCII key with 1 to 128 characters."]
                });

            var errors = CreateOrderService.Validate(request, language);
            if (errors.Count > 0)
                return Results.ValidationProblem(errors);

            var outcome = await idempotency.CreateAsync(key, request, cancellationToken);
            if (outcome.Conflict)
                return Results.Problem(
                    title: "Idempotency key conflict",
                    detail: "This key was already used for a different order request.",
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
        CancellationToken cancellationToken)
    {
        var result = await service.UpdateAsync(id, request, cancellationToken);
        return result.Status switch
        {
            UpdateOrderQuantityStatus.Updated => Results.Ok(CreateOrderResponse.FromOrder(result.Order!)),
            UpdateOrderQuantityStatus.NotFound => Results.NotFound(),
            UpdateOrderQuantityStatus.Invalid => Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(request.Quantity)] = ["Provide a positive quantity and expected revision within the supported range."]
            }),
            _ => Results.Problem(
                title: "Order revision conflict",
                detail: "Reload the order and decide whether to apply this change to its current revision.",
                statusCode: StatusCodes.Status409Conflict)
        };
    }
}
