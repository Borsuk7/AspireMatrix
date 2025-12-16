using AspireMatrix.AuthService.Data;
using AspireMatrix.AuthService.Services;
using AspireMatrix.AuthService.Models;
using AspireMatrix.Shared;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddSingleton<JwtTokenFactory>();

builder.Services.AddIdentityCore<IdentityUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequiredLength = 6;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AuthDbContext>()
    .AddSignInManager();

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.AddNpgsqlDbContext<AuthDbContext>(ResourceNames.Db.Auth);
builder.Services.AddHostedService<AuthDbInitializer>();

var app = builder.Build();

app.UseExceptionHandler();

app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/openapi/v1.json", "v1");
        c.RoutePrefix = string.Empty;
        c.InjectStylesheet("swagger-dark.css");
    });
}

app.MapPost("/api/auth/register", async Task<IResult> (
        RegisterRequest request,
        UserManager<IdentityUser> userManager,
        JwtTokenFactory tokenFactory) =>
    {
        if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Results.BadRequest("Username and password are required.");
        }

        var existing = await userManager.FindByNameAsync(request.UserName);
        if (existing is not null)
        {
            return Results.BadRequest("User already exists.");
        }

        var user = new IdentityUser
        {
            UserName = request.UserName,
            Email = $"{request.UserName}@example.com",
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return Results.BadRequest(string.Join(", ", result.Errors.Select(e => e.Description)));
        }

        await userManager.AddToRoleAsync(user, "customer");

        var roles = await userManager.GetRolesAsync(user);
        var token = tokenFactory.Create(user.Id, roles);
        return Results.Ok(new TokenResponse(token, "Bearer"));
    })
    .AllowAnonymous();

app.MapPost("/api/auth/login", async Task<IResult> (
        LoginRequest request,
        SignInManager<IdentityUser> signInManager,
        UserManager<IdentityUser> userManager,
        JwtTokenFactory tokenFactory) =>
    {
        var user = await userManager.FindByNameAsync(request.UserName);
        if (user is null)
        {
            return Results.BadRequest("Invalid credentials.");
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, false);
        if (!result.Succeeded)
        {
            return Results.BadRequest("Invalid credentials.");
        }

        var roles = await userManager.GetRolesAsync(user);
        var token = tokenFactory.Create(user.Id, roles);
        return Results.Ok(new TokenResponse(token, "Bearer"));
    })
    .AllowAnonymous();

app.MapDefaultEndpoints();

app.Run();
