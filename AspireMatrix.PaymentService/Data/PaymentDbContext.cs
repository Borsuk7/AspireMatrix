using AspireMatrix.PaymentService.Models;

using Microsoft.EntityFrameworkCore;

namespace AspireMatrix.PaymentService.Data;

public class PaymentDbContext(DbContextOptions<PaymentDbContext> options) : DbContext(options)
{
    public DbSet<PaymentEntity> Payments => Set<PaymentEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PaymentEntity>(entity =>
        {
            entity.ToTable("payments");
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => p.OrderExternalId).IsUnique();
            entity.Property(p => p.Status).HasConversion<string>().HasMaxLength(50);
            entity.Property(p => p.Amount).HasColumnType("numeric(18,2)");
            entity.Property(p => p.FailureReason).HasMaxLength(500);
        });
    }
}
