using AspireMatrix.AuthService.Data;
using Microsoft.AspNetCore.Identity;

namespace AspireMatrix.AuthService.Services;

public class AuthDbInitializer(IServiceProvider services, ILogger<AuthDbInitializer> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        await db.Database.EnsureCreatedAsync(cancellationToken);

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        var customerRole = "customer";
        if (!await roleManager.RoleExistsAsync(customerRole))
        {
            await roleManager.CreateAsync(new IdentityRole(customerRole));
        }

        var existing = await userManager.FindByNameAsync("demo-user");
        if (existing is null)
        {
            var seedUser = new IdentityUser
            {
                UserName = "demo-user",
                Email = "demo@example.com",
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(seedUser, "Pass123$!");
            if (createResult.Succeeded)
            {
                await userManager.AddToRoleAsync(seedUser, customerRole);
                logger.LogInformation("Seeded auth database with default user {UserName}", seedUser.UserName);
            }
            else
            {
                logger.LogError("Failed to seed default user: {Errors}", string.Join(", ", createResult.Errors.Select(e => e.Description)));
            }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
