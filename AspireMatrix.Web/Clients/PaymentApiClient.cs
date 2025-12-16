using System.Net.Http.Json;

namespace AspireMatrix.Web.Clients;

public sealed class PaymentApiClient(HttpClient httpClient)
{
    public Task<PaymentDto?> GetAsync(Guid orderId, CancellationToken cancellationToken)
    {
        return httpClient.GetFromJsonAsync<PaymentDto>($"/api/payments/{orderId}", cancellationToken);
    }

    public async Task<PaymentDto?> CompleteAsync(Guid orderId, bool succeeded, string? reason, CancellationToken cancellationToken)
    {
        var response = await httpClient.PostAsJsonAsync(
            $"/api/payments/{orderId}/complete",
            new CompletePaymentRequest(succeeded, reason),
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<PaymentDto>(cancellationToken: cancellationToken);
    }
}

public record CompletePaymentRequest(bool Succeeded, string? Reason);

public record PaymentDto(Guid OrderId, decimal Amount, string Status, DateTimeOffset CreatedAt, DateTimeOffset? CompletedAt, string? FailureReason);
