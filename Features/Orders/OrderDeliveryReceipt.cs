namespace DotnetCodeMaturityLab.Features.Orders;

/// <summary>A durable local receipt for the educational sink, not proof of email or broker delivery.</summary>
public sealed class OrderDeliveryReceipt
{
    private OrderDeliveryReceipt() { }

    public OrderDeliveryReceipt(Guid orderId)
    {
        OrderId = orderId;
        RecordedAtUtc = DateTime.UtcNow;
    }

    public Guid OrderId { get; private set; }
    public DateTime RecordedAtUtc { get; private set; }
}
