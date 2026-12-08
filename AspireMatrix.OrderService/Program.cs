using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json.Serialization;

using AspireMatrix.OrderService.Clients;
using AspireMatrix.OrderService.Data;
using AspireMatrix.OrderService.Models;
using AspireMatrix.OrderService.Messaging;
using AspireMatrix.OrderService.Recovery;
using AspireMatrix.OrderService.Services;
using AspireMatrix.Shared;
using AspireMatrix.Shared.Messaging;

using Microsoft.EntityFrameworkCore;

using Wolverine;
using Wolverine.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddOrderRecovery(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddHttpContextAccessor();

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.AddNpgsqlDbContext<OrderDbContext>(ResourceNames.Db.Orders);
builder.Services.AddHostedService<OrderDbInitializer>();

builder.Host.UseWolverine(o =>
{
    o.UseRabbitMqUsingNamedConnection(ResourceNames.RabbitMq)
        .AutoProvision();

    o.PublishMessage<OrderCreated>()
        .ToRabbitQueue("order-events")
        .UseDurableOutbox();

    o.ListenToRabbitQueue("payment-events");
});

builder.Services.AddHttpClient<CatalogClient>(client =>
{
    client.BaseAddress = new Uri($"https+http://{ResourceNames.Catalog}");
});

builder.Services.AddSingleton<UserTokenAccessor>();

var app = builder.Build();

app.UseExceptionHandler();

app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapOrderRecovery();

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

app.MapPost("/api/orders", async Task<IResult> (
        CreateOrderRequest request,
        CatalogClient catalogClient,
        OrderDbContext db,
        IMessageBus bus,
        ClaimsPrincipal user,
        UserTokenAccessor tokenAccessor,
        CancellationToken cancellationToken) =>
    {
        if (request.Quantity <= 0)
        {
            return Results.BadRequest("Quantity must be greater than zero.");
        }

        var bearer = tokenAccessor.GetTokenFromCurrentRequest();
        var product = await catalogClient.GetProductAsync(request.ProductId, bearer, cancellationToken);
        if (product is null)
        {
            return Results.NotFound($"Product {request.ProductId} was not found.");
        }

        var customerId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                         ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub)
                         ?? user.FindFirstValue(ClaimTypes.Name)
                         ?? "anonymous";

        var now = DateTimeOffset.UtcNow;
        var order = new OrderEntity
        {
            ExternalId = Guid.NewGuid(),
            CustomerExternalId = customerId,
            Status = OrderStatus.Pending,
            CreatedAt = now,
            Total = product.Price * request.Quantity,
            Lines =
            [
                new OrderLineEntity
                {
                    ProductExternalId = product.Id,
                    ProductName = product.Name,
                    Quantity = request.Quantity,
                    UnitPrice = product.Price
                }
            ]
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        var evt = new OrderCreated(
            order.ExternalId,
            order.CustomerExternalId,
            [new OrderItem(product.Id, request.Quantity, product.Price)],
            order.Total);

        await bus.PublishAsync(evt);

        return Results.Created($"/api/orders/{order.ExternalId}", OrderDto.FromEntity(order));
    })
    .RequireAuthorization();

app.MapGet("/api/orders", async (OrderDbContext db, CancellationToken cancellationToken) =>
    {
        var orders = await db.Orders
            .Include(o => o.Lines)
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => OrderDto.FromEntity(o))
            .ToListAsync(cancellationToken);

        return Results.Ok(orders);
    })
    .RequireAuthorization();

app.MapGet("/api/orders/{orderId:guid}", async (Guid orderId, OrderDbContext db, CancellationToken cancellationToken) =>
    {
        var order = await db.Orders
            .Include(o => o.Lines)
            .AsNoTracking()
            .Where(o => o.ExternalId == orderId)
            .Select(o => OrderDto.FromEntity(o))
            .FirstOrDefaultAsync(cancellationToken);

        return order is null ? Results.NotFound() : Results.Ok(order);
    })
    .RequireAuthorization();

app.MapDefaultEndpoints();

app.Run();
