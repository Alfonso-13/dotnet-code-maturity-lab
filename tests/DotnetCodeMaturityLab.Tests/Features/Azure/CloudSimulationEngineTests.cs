using DotnetCodeMaturityLab.Features.Azure;

namespace DotnetCodeMaturityLab.Tests.Features.Azure;

public sealed class CloudSimulationEngineTests
{
    [Theory]
    [InlineData(CloudScenario.NormalRequest)]
    [InlineData(CloudScenario.ConcurrentTraffic)]
    [InlineData(CloudScenario.HorizontalScaling)]
    [InlineData(CloudScenario.DatabaseFailure)]
    [InlineData(CloudScenario.DeliveryFailure)]
    [InlineData(CloudScenario.RetryRecovery)]
    [InlineData(CloudScenario.UnauthorizedRequest)]
    [InlineData(CloudScenario.AiIntegration)]
    public void EveryScenarioProducesOrderedLabeledEventsAndExistingPaths(CloudScenario scenario)
    {
        var engine = new CloudSimulationEngine();
        engine.Reset(scenario, 2);

        while (engine.CanAdvance)
        {
            var result = engine.Advance();
            Assert.NotNull(result);
            Assert.False(string.IsNullOrWhiteSpace(result.Step.English));
            Assert.False(string.IsNullOrWhiteSpace(result.Step.Spanish));
            Assert.NotNull(CloudTopology.Link(result.Step.From, result.Step.To));
            Assert.True(engine.QueueDepth >= 0);
        }

        Assert.NotEmpty(engine.Events);
        Assert.Equal(Enumerable.Range(1, engine.Events.Count), engine.Events.Select(e => e.Sequence));
        Assert.Null(engine.Advance());
    }

    [Fact]
    public void UnauthorizedRequestStopsBeforeApiAndStorage()
    {
        var engine = Run(CloudScenario.UnauthorizedRequest);
        Assert.Equal(1, engine.Errors);
        Assert.False(engine.Operations.ContainsKey("api"));
        Assert.False(engine.Operations.ContainsKey("sql"));
        Assert.Equal(0, engine.QueueDepth);
    }

    [Fact]
    public void DatabaseFailureDoesNotPublishAnIntent()
    {
        var engine = Run(CloudScenario.DatabaseFailure);
        Assert.Equal(CloudResourceState.Failed, engine.States["sql"]);
        Assert.False(engine.Operations.ContainsKey("outbox"));
        Assert.False(engine.Operations.ContainsKey("bus"));
        Assert.Equal(0, engine.QueueDepth);
    }

    [Fact]
    public void DeliveryFailureRetainsPendingIntentWhileRecoveryDrainsIt()
    {
        var failed = Run(CloudScenario.DeliveryFailure);
        var recovered = Run(CloudScenario.RetryRecovery);
        Assert.Equal(1, failed.QueueDepth);
        Assert.Equal(CloudResourceState.Failed, failed.States["delivery"]);
        Assert.Equal(0, recovered.QueueDepth);
        Assert.Equal(CloudResourceState.Available, recovered.States["delivery"]);
    }

    [Fact]
    public void ScalingDistributesRequestsAcrossSelectedInstances()
    {
        var engine = Run(CloudScenario.HorizontalScaling, 3);
        Assert.Equal(10, engine.Requests); // initial web request plus nine simulated orders
        Assert.Contains(engine.Events, e => e.Step.English.Contains("instance 3", StringComparison.Ordinal));
        Assert.Equal(0, engine.QueueDepth);
    }

    [Fact]
    public void ResetClearsRunStateAndPreservesSelectedConfiguration()
    {
        var engine = Run(CloudScenario.ConcurrentTraffic, 2);
        engine.Reset(CloudScenario.ConcurrentTraffic, 2);
        Assert.Empty(engine.Events);
        Assert.Empty(engine.States);
        Assert.Equal(0, engine.Requests);
        Assert.Equal(0, engine.P95LatencyMs);
        Assert.Equal(2, engine.Instances);
    }

    private static CloudSimulationEngine Run(CloudScenario scenario, int instances = 1)
    {
        var engine = new CloudSimulationEngine();
        engine.Reset(scenario, instances);
        while (engine.CanAdvance) engine.Advance();
        return engine;
    }
}
