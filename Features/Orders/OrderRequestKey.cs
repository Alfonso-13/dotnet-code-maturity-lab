namespace DotnetCodeMaturityLab.Features.Orders;

public sealed class OrderRequestKey
{
    private OrderRequestKey() { }

    public OrderRequestKey(string key, string fingerprint, Guid orderId)
    {
        Key = key;
        Fingerprint = fingerprint;
        OrderId = orderId;
    }

    public string Key { get; private set; } = string.Empty;
    public string Fingerprint { get; private set; } = string.Empty;
    public Guid OrderId { get; private set; }
}
