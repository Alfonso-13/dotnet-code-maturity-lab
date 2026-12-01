using Microsoft.EntityFrameworkCore;

namespace DotnetCodeMaturityLab.Features.Orders;

public sealed class OrderDbContext(DbContextOptions<OrderDbContext> options)
    : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderRequestKey> OrderRequestKeys => Set<OrderRequestKey>();
    public DbSet<OrderOutboxEntry> OrderOutbox => Set<OrderOutboxEntry>();
    public DbSet<OrderDeliveryReceipt> OrderDeliveryReceipts => Set<OrderDeliveryReceipt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var order = modelBuilder.Entity<Order>();

        order.ToTable("Orders");
        order.HasKey(entity => entity.Id);
        order.Property(entity => entity.ProductCode).HasMaxLength(80).IsRequired();
        order.Property(entity => entity.UnitPrice).HasPrecision(18, 2);
        order.Property(entity => entity.Subtotal).HasPrecision(18, 2);
        order.Property(entity => entity.Status).HasConversion<string>().HasMaxLength(24);
        order.Property(entity => entity.Revision).HasDefaultValue(1L);

        var requestKey = modelBuilder.Entity<OrderRequestKey>();
        requestKey.ToTable("OrderRequestKeys");
        requestKey.HasKey(entity => entity.Key);
        requestKey.Property(entity => entity.Key).HasMaxLength(128);
        requestKey.Property(entity => entity.Fingerprint).HasMaxLength(64).IsRequired();
        requestKey.HasOne<Order>().WithMany().HasForeignKey(entity => entity.OrderId);

        var outbox = modelBuilder.Entity<OrderOutboxEntry>();
        outbox.ToTable("OrderOutbox");
        outbox.HasKey(entity => entity.Id);
        outbox.HasIndex(entity => entity.OrderId).IsUnique();
        outbox.HasOne<Order>().WithMany().HasForeignKey(entity => entity.OrderId);

        var receipt = modelBuilder.Entity<OrderDeliveryReceipt>();
        receipt.ToTable("OrderDeliveryReceipts");
        receipt.HasKey(entity => entity.OrderId);
        receipt.HasOne<Order>().WithMany().HasForeignKey(entity => entity.OrderId);
    }
}
