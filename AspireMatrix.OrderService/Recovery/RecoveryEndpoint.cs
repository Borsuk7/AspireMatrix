using System.Security.Claims;
using AspireMatrix.OrderService.Data;
using AspireMatrix.OrderService.Models;
using AspireMatrix.OrderService.Services;
using AspireMatrix.Shared;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using OpenAI.Chat;

namespace AspireMatrix.OrderService.Recovery;

public static class RecoveryEndpoint
{
    public static void AddOrderRecovery(this IServiceCollection services, IConfiguration config)
    {
        var model = config["Recovery:Model"]?.Trim();
        var key = config["Recovery:ApiKey"];
        if (!string.IsNullOrWhiteSpace(model) && !string.IsNullOrWhiteSpace(key))
        {
            if (model.StartsWith("gemini-", StringComparison.OrdinalIgnoreCase))
            {
                services.AddSingleton(_ => new Google.GenAI.Client(vertexAI: false, apiKey: key,
                    httpOptions: new Google.GenAI.Types.HttpOptions
                    {
                        RetryOptions = new Google.GenAI.Types.HttpRetryOptions
                        {
                            Attempts = 2,
                            HttpStatusCodes = [500, 502, 503, 504]
                        }
                    }));
                services.AddSingleton<IChatClient>(sp => sp.GetRequiredService<Google.GenAI.Client>().AsIChatClient(model));
            }
            else
            {
                services.AddSingleton<IChatClient>(_ => new ChatClient(model, key).AsIChatClient());
            }
        }

        services.AddHttpClient<PaymentLookup>(client =>
            client.BaseAddress = new Uri($"https+http://{ResourceNames.Payments}"));
        services.AddScoped<RecoveryAgent>();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddConcurrencyLimiter("order-recovery", limit => limit.PermitLimit = 8);
        });
    }

    public static void MapOrderRecovery(this WebApplication app) =>
        app.MapPost("/api/orders/{orderId:guid}/recover", RecoverAsync)
            .RequireAuthorization().RequireRateLimiting("order-recovery");

    public static async Task<IResult> RecoverAsync(Guid orderId, ClaimsPrincipal user, UserTokenAccessor tokens,
        OrderDbContext db, RecoveryAgent agent, ILogger<RecoveryAgent> logger, CancellationToken cancellationToken)
    {
        var owner = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        var bearer = tokens.GetTokenFromCurrentRequest();
        if (string.IsNullOrEmpty(owner) || string.IsNullOrEmpty(bearer))
            return Results.Unauthorized();

        var owned = db.Orders.AsNoTracking().Where(o => o.ExternalId == orderId && o.CustomerExternalId == owner);
        var order = await owned.Select(o => new { o.Status, o.Total }).SingleOrDefaultAsync(cancellationToken);
        if (order is null)
            return Results.NotFound();
        if (order.Status != OrderStatus.Pending)
            return Results.Ok(new { order.Status });

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(30));
        PaymentEvidence? evidence;
        try
        {
            evidence = await agent.AssessAsync(orderId, order.Total, bearer, deadline.Token);
            deadline.Token.ThrowIfCancellationRequested();
        }
        catch (Google.GenAI.ServerError ex) when (!deadline.IsCancellationRequested)
        {
            logger.LogWarning("Gemini failed during recovery for {OrderId} with HTTP {ProviderStatus}",
                orderId, ex.StatusCode);
            return Results.Problem(statusCode: 503, type: "urn:aspirematrix:recovery:provider-unavailable",
                title: "The model provider is temporarily unavailable.");
        }
        catch (Exception ex)
        {
            cancellationToken.ThrowIfCancellationRequested();
            logger.LogWarning("Recovery dependency failed for {OrderId} ({ErrorType}, deadline exceeded: {TimedOut})",
                orderId, ex.GetType().Name, deadline.IsCancellationRequested);
            return Results.Problem(statusCode: 503, title: "Order recovery is temporarily unavailable.");
        }

        if (evidence is not null)
        {
            var updated = await db.CompletePendingAsync(orderId, evidence.Status == "Succeeded",
                evidence.CompletedAt!.Value.ToUniversalTime(), evidence.FailureReason, cancellationToken);
            logger.LogInformation("Order recovery for {OrderId} updated {Rows} rows", orderId, updated);
        }

        var status = await owned.Select(o => o.Status).SingleAsync(cancellationToken);
        if (status != OrderStatus.Pending)
            return Results.Ok(new { Status = status });

        logger.LogInformation("Order recovery deferred for {OrderId}", orderId);
        return Results.Problem(statusCode: 409, title: "Payment could not be confirmed.");
    }
}
