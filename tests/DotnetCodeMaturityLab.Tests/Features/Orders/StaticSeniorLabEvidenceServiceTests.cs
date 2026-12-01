using DotnetCodeMaturityLab.Features.Orders;

namespace DotnetCodeMaturityLab.Tests.Features.Orders;

public sealed class StaticSeniorLabEvidenceServiceTests
{
    [Fact]
    public async Task PagesExercise_LabelsEveryStepAsSimulation()
    {
        var store = new InMemoryOrderStore();
        var lab = new StaticSeniorLabEvidenceService(new CreateOrderService(store), store);
        var retry = await lab.CheckRetryAsync();
        Assert.True(retry.Passed);
        Assert.Contains("PAGES SIMULATION", retry.Detail);
        Assert.NotNull(retry.OrderId);

        var concurrency = await lab.CheckConcurrencyAsync(retry.OrderId.Value);
        Assert.True(concurrency.Passed);
        Assert.Contains("No PATCH or SQLite", concurrency.Detail);

        var recovery = await lab.CheckRecoveryAsync(retry.OrderId.Value);
        Assert.True(recovery.Passed);
        Assert.Contains("No durable outbox", recovery.Detail);
    }
}
