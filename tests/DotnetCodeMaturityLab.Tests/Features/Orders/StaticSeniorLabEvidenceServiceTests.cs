using DotnetCodeMaturityLab.Features.Orders;

namespace DotnetCodeMaturityLab.Tests.Features.Orders;

public sealed class StaticSeniorLabEvidenceServiceTests
{
    [Fact]
    public async Task PagesExercise_LabelsEveryStepAsSimulation()
    {
        var store = new InMemoryOrderStore();
        var lab = new StaticSeniorLabEvidenceService(new CreateOrderService(store), store);
        var trace = new List<LabTraceEvent>();
        Task Record(LabTraceEvent entry) { trace.Add(entry); return Task.CompletedTask; }
        var retry = await lab.CheckRetryAsync(trace: Record);
        Assert.True(retry.Passed);
        Assert.Contains("PAGES SIMULATION", retry.Detail);
        Assert.NotNull(retry.OrderId);

        var concurrency = await lab.CheckConcurrencyAsync(retry.OrderId.Value, trace: Record);
        Assert.True(concurrency.Passed);
        Assert.Contains("No PATCH or SQLite", concurrency.Detail);

        var recovery = await lab.CheckRecoveryAsync(retry.OrderId.Value, trace: Record);
        Assert.True(recovery.Passed);
        Assert.Contains("No durable outbox", recovery.Detail);
        Assert.True(trace.Count >= 8);
        Assert.All(trace, entry => Assert.Equal("SIMULATION", entry.Source));
        Assert.Contains(trace, entry => entry.English.Contains("no HTTP", StringComparison.Ordinal));
    }
}
