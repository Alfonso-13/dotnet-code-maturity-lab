using DotnetCodeMaturityLab.Features.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace DotnetCodeMaturityLab.Tests.Features.Orders;

public sealed class OrderOutboxProcessorTests
{
    [Fact]
    public async Task TargetedLabRecovery_DoesNotConsumeOtherPendingOrders()
    {
        var path = Path.Combine(Path.GetTempPath(), $"order-targeted-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<OrderDbContext>()
            .UseSqlite($"Data Source={path};Pooling=False").Options;
        var factory = new TestContextFactory(options);
        try
        {
            await OrderDatabaseInitializer.InitializeAsync(factory);
            var service = new CreateOrderService(new SqliteOrderStore(factory));
            var first = await service.CreateAsync(new CreateOrderRequest("FIRST", 1, 10m));
            var second = await service.CreateAsync(new CreateOrderRequest("SECOND", 1, 10m));
            var clock = new ManualTimeProvider();
            var processor = new OrderOutboxProcessor(factory, new FailingSink(), clock,
                NullLogger<OrderOutboxProcessor>.Instance);
            var sink = new SqliteOrderDeliverySink(factory);

            Assert.Equal(new OutboxBatchResult(1, 1, 0),
                await processor.ProcessOrderAsync(first.Order!.Id, sink));
            await using var database = await factory.CreateDbContextAsync();
            Assert.NotNull((await database.OrderOutbox.SingleAsync(entry =>
                entry.OrderId == first.Order.Id)).ProcessedAtUtc);
            Assert.Null((await database.OrderOutbox.SingleAsync(entry =>
                entry.OrderId == second.Order!.Id)).ProcessedAtUtc);
            Assert.Equal(1, await database.OrderDeliveryReceipts.CountAsync());
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task FailedHandoff_RemainsPending_ThenRecordsOneDurableReceipt()
    {
        var path = Path.Combine(Path.GetTempPath(), $"order-outbox-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<OrderDbContext>()
            .UseSqlite($"Data Source={path};Pooling=False")
            .Options;
        var factory = new TestContextFactory(options);
        try
        {
            await OrderDatabaseInitializer.InitializeAsync(factory);
            var service = new CreateOrderService(new SqliteOrderStore(factory));
            var created = await service.CreateAsync(new CreateOrderRequest("MONITOR-24", 1, 100m));
            Assert.True(created.IsSuccess);

            var clock = new ManualTimeProvider();
            var failedProcessor = new OrderOutboxProcessor(factory, new FailingSink(),
                clock, NullLogger<OrderOutboxProcessor>.Instance);
            var failed = await failedProcessor.ProcessBatchAsync();
            Assert.Equal(new OutboxBatchResult(1, 0, 1), failed);
            Assert.Equal(new OutboxBatchResult(0, 0, 0),
                await failedProcessor.ProcessBatchAsync());

            var sink = new SqliteOrderDeliverySink(factory);
            var recoveredProcessor = new OrderOutboxProcessor(factory, sink, clock,
                NullLogger<OrderOutboxProcessor>.Instance);
            clock.Advance(TimeSpan.FromSeconds(5));
            var recovered = await recoveredProcessor.ProcessBatchAsync();
            Assert.Equal(new OutboxBatchResult(1, 1, 0), recovered);
            Assert.Equal(new OutboxBatchResult(0, 0, 0),
                await recoveredProcessor.ProcessBatchAsync());

            // Simulate a crash after the sink wrote a second receipt but before
            // that outbox entry was acknowledged. Reprocessing must be harmless.
            var second = await service.CreateAsync(new CreateOrderRequest("KEYBOARD-1", 1, 50m));
            await sink.DeliverAsync(second.Order!);
            Assert.Equal(new OutboxBatchResult(1, 1, 0),
                await recoveredProcessor.ProcessBatchAsync());
            await using var database = await factory.CreateDbContextAsync();
            var entries = await database.OrderOutbox.ToArrayAsync();
            Assert.Equal(2, entries.Length);
            Assert.Equal([1, 2], entries.Select(entry => entry.AttemptCount).Order());
            Assert.All(entries, entry => Assert.NotNull(entry.ProcessedAtUtc));
            Assert.Equal(2, await database.OrderDeliveryReceipts.CountAsync());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task ThreeFailedAttempts_StopAutomaticRetry_AndKeepDeadLetterVisible()
    {
        var path = Path.Combine(Path.GetTempPath(), $"order-deadletter-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<OrderDbContext>()
            .UseSqlite($"Data Source={path};Pooling=False")
            .Options;
        var factory = new TestContextFactory(options);
        try
        {
            await OrderDatabaseInitializer.InitializeAsync(factory);
            await new CreateOrderService(new SqliteOrderStore(factory)).CreateAsync(
                new CreateOrderRequest("MONITOR-24", 1, 100m));
            var clock = new ManualTimeProvider();
            var processor = new OrderOutboxProcessor(factory, new FailingSink(), clock,
                NullLogger<OrderOutboxProcessor>.Instance);

            Assert.Equal(1, (await processor.ProcessBatchAsync()).Failed);
            clock.Advance(TimeSpan.FromSeconds(5));
            Assert.Equal(1, (await processor.ProcessBatchAsync()).Failed);
            clock.Advance(TimeSpan.FromSeconds(10));
            Assert.Equal(1, (await processor.ProcessBatchAsync()).Failed);
            clock.Advance(TimeSpan.FromMinutes(1));
            Assert.Equal(new OutboxBatchResult(0, 0, 0),
                await processor.ProcessBatchAsync());

            await using var database = await factory.CreateDbContextAsync();
            var entry = await database.OrderOutbox.SingleAsync();
            Assert.Equal(3, entry.AttemptCount);
            Assert.NotNull(entry.DeadLetteredAtUtc);
            Assert.Null(entry.ProcessedAtUtc);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private sealed class FailingSink : IOrderDeliverySink
    {
        public Task DeliverAsync(Order order, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Controlled failure");
    }

    private sealed class TestContextFactory(DbContextOptions<OrderDbContext> options)
        : IDbContextFactory<OrderDbContext>
    {
        public OrderDbContext CreateDbContext() => new(options);

        public Task<OrderDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(CreateDbContext());
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = DateTimeOffset.UtcNow;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan duration) => _now += duration;
    }
}
