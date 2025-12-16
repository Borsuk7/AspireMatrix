using AspireMatrix.NotificationService.Data;
using AspireMatrix.NotificationService.Models;
using AspireMatrix.NotificationService.Services;
using AspireMatrix.Shared;
using AspireMatrix.Shared.Messaging;

using Microsoft.EntityFrameworkCore;

using Wolverine;
using Wolverine.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.AddNpgsqlDbContext<NotificationDbContext>(ResourceNames.Db.Notifications);
builder.Services.AddHostedService<NotificationDbInitializer>();

builder.Host.UseWolverine(o =>
{
    o.UseRabbitMqUsingNamedConnection(ResourceNames.RabbitMq)
        .AutoProvision();

    o.ListenToRabbitQueue("payment-events");
});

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

app.MapGet("/api/notifications", async (NotificationDbContext db, CancellationToken cancellationToken) =>
    {
        var items = await db.Notifications
            .AsNoTracking()
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => NotificationDto.FromEntity(n))
            .ToListAsync(cancellationToken);

        return Results.Ok(items);
    })
    .RequireAuthorization();

app.MapDefaultEndpoints();

app.Run();
