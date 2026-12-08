using System.Net.Http.Json;
using AspireMatrix.Web.Clients;
using AspireMatrix.Web.Components.Pages;
using Bunit;
using Microsoft.AspNetCore.Components.Web;

namespace AspireMatrix.Tests;

public class RecoveryUiTests
{
    // REC-08: drive the rendered page and its HTTP client through a real button click.
    [Theory]
    [InlineData(HttpStatusCode.OK, "Paid", "Order status: Paid")]
    [InlineData(HttpStatusCode.OK, "Failed", "Order status: Failed")]
    [InlineData(HttpStatusCode.Conflict, "Pending", "could not be confirmed")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Pending", "Recovery is unavailable")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Pending", "Gemini is temporarily unavailable", true)]
    [InlineData(HttpStatusCode.TooManyRequests, "Pending", "Recovery is busy")]
    public async Task PendingRowDisplaysRecoveryOutcome(HttpStatusCode code, string status, string message,
        bool providerUnavailable = false)
    {
        await using var context = new BunitContext();
        var orderId = Guid.NewGuid();
        var handler = new OrderPageApi(orderId);
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://example.test") };
        context.Services.AddSingleton(new OrderApiClient(http));
        context.Services.AddSingleton(new PaymentApiClient(http));
        context.Services.AddSingleton(new CatalogApiClient(http));
        context.Services.AddSingleton(new OrderRecoveryClient(http));

        var page = context.Render<Orders>();
        var button = page.FindAll("button").Single(b => b.TextContent == "Recover order");
        var click = button.TriggerEventAsync("onclick", new MouseEventArgs());
        await page.WaitForAssertionAsync(() =>
        {
            Assert.Contains("Checking payment", page.Find("[role=status]").TextContent);
            Assert.All(page.FindAll("button"), b => Assert.True(b.HasAttribute("disabled")));
        });
        var content = providerUnavailable
            ? JsonContent.Create(new { type = "urn:aspirematrix:recovery:provider-unavailable" },
                new System.Net.Http.Headers.MediaTypeHeaderValue("application/problem+json"))
            : JsonContent.Create(new { status });
        handler.Reply.SetResult(new HttpResponseMessage(code) { Content = content });
        await click;

        Assert.Contains(message, page.Find("[role=status]").TextContent);
        Assert.Equal(status, page.Find("tbody tr td:nth-child(3)").TextContent);
        Assert.Equal(status == "Pending", page.FindAll("button").Any(b => b.TextContent == "Recover order"));
        Assert.DoesNotContain(page.FindAll("button"), b => b.HasAttribute("disabled"));
        Assert.Equal(1, handler.Submissions);
    }

    private sealed class OrderPageApi(Guid orderId) : HttpMessageHandler
    {
        public TaskCompletionSource<HttpResponseMessage> Reply { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Submissions { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var path = request.RequestUri!.AbsolutePath;
            if (request.Method == HttpMethod.Post && path == $"/api/orders/{orderId}/recover")
            {
                Submissions++;
                return Reply.Task.WaitAsync(token);
            }

            var content = path switch
            {
                "/api/products" => JsonContent.Create(Array.Empty<ProductDto>()),
                "/api/orders" => JsonContent.Create(new[] { new OrderDto(orderId, "customer", [], 5, "Pending",
                    DateTimeOffset.UtcNow, null, null) }),
                _ => throw new InvalidOperationException($"Unexpected request to {path}")
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }
}
