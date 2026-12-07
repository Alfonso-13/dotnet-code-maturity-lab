namespace DotnetCodeMaturityLab.Features.Orders;

public sealed record SeniorLabCheck(bool Passed, string Detail, Guid? OrderId = null, string? DetailEs = null);

/// <summary>
/// The Senior capstone uses the same three decisions in both hosts. The server
/// crosses real HTTP and SQLite boundaries; Pages labels browser-only behavior.
/// </summary>
public interface ISeniorLabEvidenceService
{
    Task<SeniorLabCheck> CheckRetryAsync(CancellationToken cancellationToken = default, Func<LabTraceEvent, Task>? trace = null);
    Task<SeniorLabCheck> CheckConcurrencyAsync(Guid orderId, CancellationToken cancellationToken = default, Func<LabTraceEvent, Task>? trace = null);
    Task<SeniorLabCheck> CheckRecoveryAsync(Guid orderId, CancellationToken cancellationToken = default, Func<LabTraceEvent, Task>? trace = null);
}
