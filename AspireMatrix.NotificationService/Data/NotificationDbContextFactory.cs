using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AspireMatrix.NotificationService.Data;

/// <summary>
/// Provides a design-time factory so EF Core CLI tools can create migrations without requiring the full host.
/// </summary>
public sealed class NotificationDbContextFactory : IDesignTimeDbContextFactory<NotificationDbContext>
{
    public NotificationDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<NotificationDbContext>();
        var connectionString =
            Environment.GetEnvironmentVariable("NOTIFICATIONS_CONNECTION") ??
            "Host=localhost;Port=5432;Database=notificationservice;Username=postgres;Password=postgres";

        optionsBuilder.UseNpgsql(connectionString);

        return new NotificationDbContext(optionsBuilder.Options);
    }
}
