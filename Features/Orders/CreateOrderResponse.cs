namespace DotnetCodeMaturityLab.Features.Orders;

public sealed record CreateOrderResponse(
    Guid Id,
    string ProductCode,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal,
    string Status,
    long Revision)
{
    public static CreateOrderResponse FromOrder(Order order) => new(
        order.Id,
        order.ProductCode,
        order.Quantity,
        order.UnitPrice,
        order.Subtotal,
        order.Status.ToString(),
        order.Revision);
}
