using DotnetCodeMaturityLab.Features.Orders;

namespace DotnetCodeMaturityLab.Tests.Features.Orders;

public sealed class StaticMiddleLabEvidenceServiceTests
{
    [Fact]
    public async Task PagesEvidence_ExecutesRulesInMemoryAndIdentifiesSimulation()
    {
        var store = new InMemoryOrderStore();
        var evidence = new StaticMiddleLabEvidenceService(new CreateOrderService(store), store);
        var trace = new List<LabTraceEvent>();

        var result = await evidence.VerifyAsync(trace: entry => { trace.Add(entry); return Task.CompletedTask; });

        Assert.True(result.Passed);
        Assert.Contains("DEMO SIMULATION", result.Detail);
        Assert.Contains("No HTTP or SQLite", result.Detail);
        Assert.Equal(1, await store.CountAsync());
        Assert.True(trace.Count >= 4);
        Assert.All(trace, entry => Assert.Equal("SIMULATION", entry.Source));
        Assert.Contains(trace, entry => entry.English.Contains("No SQLite", StringComparison.Ordinal));
    }
}
