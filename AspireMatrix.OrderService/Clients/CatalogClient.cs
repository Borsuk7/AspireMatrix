using System.Net.Http.Headers;

using AspireMatrix.OrderService.Models;

namespace AspireMatrix.OrderService.Clients;

public class CatalogClient(HttpClient httpClient)
{
    private readonly HttpClient _httpClient = httpClient;

    public async Task<CatalogProduct?> GetProductAsync(Guid productId, string? bearerToken, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/products/{productId}");
        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<CatalogProduct>(cancellationToken: cancellationToken);
    }
}

public record CatalogProduct(Guid Id, string Name, decimal Price);
