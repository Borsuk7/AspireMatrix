using AspireMatrix.CatalogService.Data;
using AspireMatrix.CatalogService.Models;

using Microsoft.EntityFrameworkCore;

namespace AspireMatrix.CatalogService.Services;

public class CatalogDbInitializer(IServiceProvider services, ILogger<CatalogDbInitializer> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        await db.Database.EnsureCreatedAsync(cancellationToken);

        if (await db.Products.AnyAsync(cancellationToken))
        {
            return;
        }

        var seed = new[]
        {
            new Product
            {
                ExternalId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Name = "Starter Widget",
                Description = "Entry-level widget for demos",
                Price = 19.99m
            },
            new Product
            {
                ExternalId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Name = "Pro Widget",
                Description = "More durable and feature rich",
                Price = 49.99m
            },
            new Product
            {
                ExternalId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                Name = "Enterprise Widget",
                Description = "Best for scale-out workloads",
                Price = 99.99m
            }
        };

        await db.Products.AddRangeAsync(seed, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded catalog database with {Count} products", seed.Length);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
