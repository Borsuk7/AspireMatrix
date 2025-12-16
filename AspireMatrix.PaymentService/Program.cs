using System.Text.Json.Serialization;

using AspireMatrix.PaymentService.Data;
using AspireMatrix.PaymentService.Models;
using AspireMatrix.PaymentService.Services;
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

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.AddNpgsqlDbContext<PaymentDbContext>(ResourceNames.Db.Payments);
builder.Services.AddHostedService<PaymentDbInitializer>();

builder.Host.UseWolverine(o =>
{
    o.UseRabbitMqUsingNamedConnection(ResourceNames.RabbitMq)
        .AutoProvision();

    o.ListenToRabbitQueue("order-events");

    o.PublishMessage<PaymentCompleted>()
        .ToRabbitQueue("payment-events")
        .UseDurableOutbox();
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

app.MapGet("/api/payments/{orderId:guid}", async (Guid orderId, PaymentDbContext db, CancellationToken cancellationToken) =>
    {
        var payment = await db.Payments
            .AsNoTracking()
            .Where(p => p.OrderExternalId == orderId)
            .Select(p => PaymentDto.FromEntity(p))
            .FirstOrDefaultAsync(cancellationToken);

        return payment is null ? Results.NotFound() : Results.Ok(payment);
    })
    .RequireAuthorization();

app.MapPost("/api/payments/{orderId:guid}/complete", async Task<IResult> (
        Guid orderId,
        CompletePaymentRequest request,
        PaymentDbContext db,
        IMessageBus bus,
        CancellationToken cancellationToken) =>
    {
        var payment = await db.Payments.FirstOrDefaultAsync(p => p.OrderExternalId == orderId, cancellationToken);
        if (payment is null)
        {
            return Results.NotFound();
        }

        if (payment.Status is PaymentStatus.Succeeded or PaymentStatus.Failed)
        {
            return Results.BadRequest("Payment already completed.");
        }

        payment.Status = request.Succeeded ? PaymentStatus.Succeeded : PaymentStatus.Failed;
        payment.CompletedAt = DateTimeOffset.UtcNow;
        payment.FailureReason = request.Succeeded ? null : request.Reason;

        await db.SaveChangesAsync(cancellationToken);

        var evt = new PaymentCompleted(orderId, request.Succeeded, request.Reason);
        await bus.PublishAsync(evt);

        return Results.Ok(PaymentDto.FromEntity(payment));
    })
    .RequireAuthorization();

app.MapDefaultEndpoints();

app.Run();
