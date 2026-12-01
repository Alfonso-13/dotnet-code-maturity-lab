namespace DotnetCodeMaturityLab.Features.Orders;

public sealed class OrderOutboxEntry
{
    private OrderOutboxEntry() { }

    public OrderOutboxEntry(Guid orderId)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? ProcessedAtUtc { get; private set; }
    public DateTime? NextAttemptAtUtc { get; private set; }
    public DateTime? DeadLetteredAtUtc { get; private set; }
    public int AttemptCount { get; private set; }

    public void RecordAttempt(bool delivered, DateTime utcNow)
    {
        AttemptCount++;
        if (delivered)
        {
            ProcessedAtUtc = utcNow;
            NextAttemptAtUtc = null;
        }
        else if (AttemptCount >= 3)
        {
            DeadLetteredAtUtc = utcNow;
            NextAttemptAtUtc = null;
        }
        else
        {
            NextAttemptAtUtc = utcNow.AddSeconds(5 * (1 << (AttemptCount - 1)));
        }
    }
}
