using DotnetCodeMaturityLab.Features.Orders;
using Microsoft.EntityFrameworkCore;

namespace DotnetCodeMaturityLab.Tests.Features.Orders;

public sealed class OrderDatabaseInitializerTests
{
    [Fact]
    public async Task InitializeAsync_UnknownLegacySchema_StopsBeforeChangingData()
    {
        var path = Path.Combine(Path.GetTempPath(), $"order-unknown-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<OrderDbContext>()
            .UseSqlite($"Data Source={path};Pooling=False")
            .Options;
        var factory = new TestContextFactory(options);
        try
        {
            await using (var database = await factory.CreateDbContextAsync())
                await database.Database.ExecuteSqlRawAsync(
                    "CREATE TABLE Orders (Id TEXT PRIMARY KEY, UnexpectedColumn TEXT)");

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                OrderDatabaseInitializer.InitializeAsync(factory));
            Assert.False(File.Exists(path + ".pre-migrations.bak"));
            await using var unchanged = await factory.CreateDbContextAsync();
            Assert.Empty(await unchanged.Database.GetAppliedMigrationsAsync());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InitializeAsync_CreatesOrBaselinesSchema_AndPreservesOrders(bool legacy)
    {
        var path = Path.Combine(Path.GetTempPath(), $"order-migrations-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<OrderDbContext>()
            .UseSqlite($"Data Source={path};Pooling=False")
            .Options;
        var factory = new TestContextFactory(options);
        try
        {
            if (legacy)
            {
                await using var oldDatabase = await factory.CreateDbContextAsync();
                await oldDatabase.Database.ExecuteSqlRawAsync("""
                    CREATE TABLE "Orders" (
                        "Id" TEXT NOT NULL CONSTRAINT "PK_Orders" PRIMARY KEY,
                        "ProductCode" TEXT NOT NULL,
                        "Quantity" INTEGER NOT NULL,
                        "UnitPrice" TEXT NOT NULL,
                        "Subtotal" TEXT NOT NULL,
                        "Status" TEXT NOT NULL
                    );
                    """);
                await oldDatabase.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO "Orders" ("Id", "ProductCode", "Quantity", "UnitPrice", "Subtotal", "Status")
                    VALUES ({Guid.NewGuid()}, {"LEGACY-1"}, {2}, {"12.5"}, {"25"}, {"Created"});
                    """);
            }

            await OrderDatabaseInitializer.InitializeAsync(factory);
            await OrderDatabaseInitializer.InitializeAsync(factory);

            await using var database = await factory.CreateDbContextAsync();
            Assert.Equal(5, (await database.Database.GetAppliedMigrationsAsync()).Count());
            Assert.Equal(legacy ? 1 : 0, await database.Orders.CountAsync());
            if (legacy)
            {
                Assert.Equal("LEGACY-1", (await database.Orders.SingleAsync()).ProductCode);
                Assert.True(File.Exists(path + ".pre-migrations.bak"));
            }
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".pre-migrations.bak");
        }
    }

    private sealed class TestContextFactory(DbContextOptions<OrderDbContext> options)
        : IDbContextFactory<OrderDbContext>
    {
        public OrderDbContext CreateDbContext() => new(options);

        public Task<OrderDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(CreateDbContext());
    }
}
