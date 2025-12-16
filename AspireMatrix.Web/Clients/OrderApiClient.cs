using System.Net.Http.Json;

namespace AspireMatrix.Web.Clients;

public sealed class OrderApiClient(HttpClient httpClient)
{
    public async Task<OrderDto?> CreateAsync(Guid productId, int quantity, CancellationToken cancellationToken)
    {
        var response = await httpClient.PostAsJsonAsync("/api/orders", new CreateOrderRequest(productId, quantity), cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<OrderDto>(cancellationToken: cancellationToken);
    }

    public Task<OrderDto?> GetAsync(Guid orderId, CancellationToken cancellationToken)
    {
        return httpClient.GetFromJsonAsync<OrderDto>($"/api/orders/{orderId}", cancellationToken);
    }

    public async Task<IReadOnlyList<OrderDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var orders = await httpClient.GetFromJsonAsync<IReadOnlyList<OrderDto>>("/api/orders", cancellationToken);
        return orders ?? Array.Empty<OrderDto>();
    }
}

public record CreateOrderRequest(Guid ProductId, int Quantity);

public record OrderDto(Guid Id, string CustomerExternalId, IReadOnlyList<OrderLineDto> Items, decimal Total, string Status, DateTimeOffset CreatedAt, DateTimeOffset? CompletedAt, string? FailureReason);

public record OrderLineDto(Guid ProductId, string Name, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => UnitPrice * Quantity;
}
