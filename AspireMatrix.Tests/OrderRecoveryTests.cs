using System.Net.Http.Json;
using System.Security.Claims;
using AspireMatrix.OrderService.Data;
using AspireMatrix.OrderService.Messaging;
using AspireMatrix.OrderService.Models;
using AspireMatrix.OrderService.Recovery;
using AspireMatrix.OrderService.Services;
using AspireMatrix.Shared.Messaging;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace AspireMatrix.Tests;

public class OrderRecoveryTests
{
    [Theory]
    [InlineData("gemini-3.1-flash-lite", "gcp.gen_ai")]
    [InlineData("gpt-4o-mini", "openai")]
    public void RecoveryModelSelectsProvider(string modelId, string provider)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Recovery:Model"] = modelId,
            ["Recovery:ApiKey"] = "unit-test-key"
        }).Build();
        var services = new ServiceCollection();
        services.AddOrderRecovery(config);
        using var scope = services.BuildServiceProvider();
        var metadata = scope.GetRequiredService<IChatClient>().GetRequiredService<ChatClientMetadata>();
        Assert.Equal(modelId, metadata.DefaultModelId);
        Assert.Contains(provider, metadata.ProviderName!, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class ScriptedModel(bool inspect, string decision) : IChatClient
    {
        public int Calls { get; private set; }
        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            if (decision == "gemini-error")
                throw new Google.GenAI.ServerError("Unavailable", 503, "UNAVAILABLE", null);
            if (decision == "unreachable")
                throw new HttpRequestException("Provider unavailable.");
            var reply = inspect && Calls == 1
                ? new ChatMessage(ChatRole.Assistant, [new FunctionCallContent("lookup", "inspect_payment")])
                : new ChatMessage(ChatRole.Assistant, decision);
            return Task.FromResult(new ChatResponse(reply));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public object? GetService(Type serviceType, object? serviceKey = null) => null;
        public void Dispose() { }
    }

    private sealed class PaymentApi(HttpStatusCode status, PaymentEvidence evidence) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls++;
            Assert.Equal("Bearer test-token", request.Headers.Authorization?.ToString());
            return Task.FromResult(new HttpResponseMessage(status) { Content = JsonContent.Create(evidence) });
        }
    }

    [Theory]
    [InlineData("paid", 200, OrderStatus.Paid)] // REC-03, REC-06
    [InlineData("failed", 200, OrderStatus.Failed)]
    [InlineData("terminal", 200, OrderStatus.Paid)] // REC-02
    [InlineData("foreign", 404, OrderStatus.Pending)] // REC-01
    [InlineData("no-subject", 401, OrderStatus.Pending)]
    [InlineData("missing", 409, OrderStatus.Pending)] // REC-04
    [InlineData("pending", 409, OrderStatus.Pending)]
    [InlineData("wrong-id", 409, OrderStatus.Pending)]
    [InlineData("wrong-total", 409, OrderStatus.Pending)]
    [InlineData("no-date", 409, OrderStatus.Pending)]
    [InlineData("skip-tool", 409, OrderStatus.Pending)]
    [InlineData("review", 409, OrderStatus.Pending)]
    [InlineData("unconfigured", 503, OrderStatus.Pending)] // REC-05
    [InlineData("unavailable", 503, OrderStatus.Pending)]
    [InlineData("provider-error", 503, OrderStatus.Pending)]
    [InlineData("gemini-error", 503, OrderStatus.Pending)]
    public async Task RecoverOrder(string scenario, int expectedCode, OrderStatus expectedStatus)
    {
        var token = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(token);
        await using var db = new OrderDbContext(new DbContextOptionsBuilder<OrderDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync(token);
        var orderId = Guid.NewGuid();
        var completedAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        db.Add(new OrderEntity { ExternalId = orderId, CustomerExternalId = "customer", Total = 12m,
            Status = scenario == "terminal" ? OrderStatus.Paid : OrderStatus.Pending });
        await db.SaveChangesAsync(token);
        db.ChangeTracker.Clear();

        var payment = new PaymentEvidence(scenario == "wrong-id" ? Guid.NewGuid() : orderId,
            scenario == "wrong-total" ? 14m : 12m,
            scenario switch { "pending" => "Pending", "failed" => "Failed", _ => "Succeeded" },
            scenario == "no-date" ? null : completedAt, "Declined");
        using var api = new PaymentApi(scenario switch { "missing" => HttpStatusCode.NotFound,
            "unavailable" => HttpStatusCode.ServiceUnavailable, _ => HttpStatusCode.OK }, payment);
        using var http = new HttpClient(api) { BaseAddress = new Uri("https://payments.test") };
        var decision = scenario switch { "review" => "REVIEW", "provider-error" => "unreachable",
            "gemini-error" => "gemini-error", _ => "APPLY" };
        using var model = new ScriptedModel(scenario != "skip-tool", decision);
        var agent = new RecoveryAgent(new PaymentLookup(http), scenario == "unconfigured" ? null : model);
        var context = new DefaultHttpContext();
        context.Request.Headers.Authorization = "Bearer test-token";
        var accessor = new UserTokenAccessor(new HttpContextAccessor { HttpContext = context });
        var user = new ClaimsPrincipal(new ClaimsIdentity(scenario == "no-subject" ? [] :
            [new Claim("sub", scenario == "foreign" ? "another-customer" : "customer")], "test"));
        Task<IResult> Recover() => RecoveryEndpoint.RecoverAsync(orderId, user, accessor, db, agent,
            NullLogger<RecoveryAgent>.Instance, token);

        var response = await Recover();
        Assert.Equal(expectedCode, Assert.IsAssignableFrom<IStatusCodeHttpResult>(response).StatusCode);
        if (scenario == "gemini-error")
            Assert.Equal("urn:aspirematrix:recovery:provider-unavailable",
                Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.ProblemHttpResult>(response).ProblemDetails.Type);
        if (scenario is "paid" or "failed")
        {
            await new PaymentCompletedHandler(db, NullLogger<PaymentCompletedHandler>.Instance)
                .Handle(new PaymentCompleted(orderId, scenario == "failed", "late"), token);
            Assert.Equal(200, Assert.IsAssignableFrom<IStatusCodeHttpResult>(await Recover()).StatusCode);
            Assert.Equal(1, api.Calls);
            Assert.Equal(2, model.Calls);
        }
        if (scenario is "terminal" or "foreign" or "no-subject" or "unconfigured")
            Assert.Equal(0, model.Calls);
        var saved = await db.Orders.AsNoTracking().SingleAsync(token);
        Assert.Equal(expectedStatus, saved.Status);
        Assert.Equal(scenario is "paid" or "failed" ? completedAt : null, saved.CompletedAt);
        Assert.Equal(scenario == "failed" ? "Declined" : null, saved.FailureReason);
    }
}
