using AspireMatrix.OrderService.Models;

using Microsoft.EntityFrameworkCore;

namespace AspireMatrix.OrderService.Data;

public class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    public DbSet<OrderEntity> Orders => Set<OrderEntity>();

    public DbSet<OrderLineEntity> OrderLines => Set<OrderLineEntity>();

    public Task<int> CompletePendingAsync(Guid orderId, bool succeeded, DateTimeOffset completedAt,
        string? failureReason, CancellationToken cancellationToken) =>
        Orders.Where(o => o.ExternalId == orderId && o.Status == OrderStatus.Pending)
            .ExecuteUpdateAsync(update => update
                .SetProperty(o => o.Status, succeeded ? OrderStatus.Paid : OrderStatus.Failed)
                .SetProperty(o => o.CompletedAt, completedAt)
                .SetProperty(o => o.FailureReason, succeeded ? null : failureReason), cancellationToken);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OrderEntity>(entity =>
        {
            entity.ToTable("orders");
            entity.HasKey(o => o.Id);
            entity.HasIndex(o => o.ExternalId).IsUnique();
            entity.Property(o => o.CustomerExternalId).HasMaxLength(200).IsRequired();
            entity.Property(o => o.Status).HasConversion<string>().HasMaxLength(50);
            entity.Property(o => o.Total).HasColumnType("numeric(18,2)");
            entity.Property(o => o.FailureReason).HasMaxLength(500);

            entity.HasMany(o => o.Lines)
                .WithOne(l => l.Order!)
                .HasForeignKey(l => l.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderLineEntity>(entity =>
        {
            entity.ToTable("order_lines");
            entity.HasKey(l => l.Id);
            entity.Property(l => l.ProductName).HasMaxLength(200);
        });
    }
}
