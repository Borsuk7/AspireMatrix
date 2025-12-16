using AspireMatrix.CatalogService.Data;
using AspireMatrix.CatalogService.Models;
using AspireMatrix.CatalogService.Services;
using AspireMatrix.Shared;

using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.AddNpgsqlDbContext<CatalogDbContext>(ResourceNames.Db.Catalog);
builder.Services.AddHostedService<CatalogDbInitializer>();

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

app.MapGet("/api/products", async (CatalogDbContext db, CancellationToken cancellationToken) =>
    {
        var products = await db.Products
            .AsNoTracking()
            .Select(p => ProductDto.FromEntity(p))
            .ToListAsync(cancellationToken);

        return Results.Ok(products);
    })
    .RequireAuthorization();

app.MapGet("/api/products/{id:guid}", async (Guid id, CatalogDbContext db, CancellationToken cancellationToken) =>
    {
        var product = await db.Products.AsNoTracking()
            .Where(p => p.ExternalId == id)
            .Select(p => ProductDto.FromEntity(p))
            .FirstOrDefaultAsync(cancellationToken);

        return product is null ? Results.NotFound() : Results.Ok(product);
    })
    .RequireAuthorization();

app.MapPost("/api/products", async Task<IResult> (CreateProductRequest request, CatalogDbContext db, CancellationToken cancellationToken) =>
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Price <= 0)
        {
            return Results.BadRequest("Name and positive price are required.");
        }

        var entity = new Product
        {
            ExternalId = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Description = request.Description?.Trim() ?? string.Empty,
            Price = request.Price
        };

        db.Products.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/products/{entity.ExternalId}", ProductDto.FromEntity(entity));
    })
    .RequireAuthorization();

app.MapDefaultEndpoints();

app.Run();
