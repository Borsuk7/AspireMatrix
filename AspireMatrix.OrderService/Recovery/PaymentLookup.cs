using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Serialization;

namespace AspireMatrix.OrderService.Recovery;

public sealed record PaymentEvidence([property: JsonRequired] Guid OrderId, [property: JsonRequired] decimal Amount,
    [property: JsonRequired] string Status, DateTimeOffset? CompletedAt,
    string? FailureReason)
{
    public bool CanReconcile(Guid orderId, decimal total) =>
        OrderId == orderId && Amount == total && CompletedAt.HasValue &&
        (Status == "Succeeded" || (Status == "Failed" && FailureReason?.Length is null or <= 500));
}

public sealed class PaymentLookup(HttpClient http)
{
    public async Task<PaymentEvidence?> GetAsync(Guid orderId, string bearer, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/payments/{orderId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        using var response = await http.SendAsync(request, token);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PaymentEvidence>(token)
            ?? throw new InvalidDataException("Empty payment response.");
    }
}
