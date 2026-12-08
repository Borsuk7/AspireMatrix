using System.Net;

namespace AspireMatrix.Web.Clients;

public sealed class OrderRecoveryClient(HttpClient http)
{
    public async Task<RecoveryOutcome> RecoverAsync(Guid orderId, CancellationToken token)
    {
        using var response = await http.PostAsync($"/api/orders/{orderId}/recover", null, token);
        if (response.StatusCode == HttpStatusCode.OK)
        {
            var result = await response.Content.ReadFromJsonAsync<RecoveryResponse>(token);
            if (result?.Status is "Paid" or "Failed")
                return new($"Payment confirmed. Order status: {result.Status}.", result.Status);

            throw new System.Text.Json.JsonException("Expected a terminal order status.");
        }

        if (response.StatusCode == HttpStatusCode.ServiceUnavailable &&
            response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            var problem = await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>(token);
            if (problem?.Type == "urn:aspirematrix:recovery:provider-unavailable")
                return new("Gemini is temporarily unavailable. Try Recover order again shortly.");
        }

        return new(response.StatusCode switch
        {
            HttpStatusCode.Conflict => "Payment could not be confirmed. Check again after payment completes.",
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "Your session could not authorize recovery.",
            HttpStatusCode.NotFound => "This order is unavailable to the current customer.",
            HttpStatusCode.TooManyRequests => "Recovery is busy. Try again shortly.",
            HttpStatusCode.ServiceUnavailable => "Recovery is unavailable. Check the order service’s model settings or try again later.",
            _ => $"Recovery returned HTTP {(int)response.StatusCode}. Refresh the order before retrying."
        });
    }

    private sealed record RecoveryResponse(string Status);
}

public sealed record RecoveryOutcome(string Message, string? Status = null);
