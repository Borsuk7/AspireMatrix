using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AspireMatrix.PaymentService.Data;

/// <summary>
/// Provides a design-time factory so EF Core CLI tools can create migrations without requiring the full host.
/// </summary>
public sealed class PaymentDbContextFactory : IDesignTimeDbContextFactory<PaymentDbContext>
{
    public PaymentDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<PaymentDbContext>();
        var connectionString =
            Environment.GetEnvironmentVariable("PAYMENTS_CONNECTION") ??
            "Host=localhost;Port=5432;Database=paymentservice;Username=postgres;Password=postgres";

        optionsBuilder.UseNpgsql(connectionString);

        return new PaymentDbContext(optionsBuilder.Options);
    }
}
