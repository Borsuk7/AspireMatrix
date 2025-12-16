using System.Net.Http.Json;

namespace AspireMatrix.Web.Clients;

public sealed class CatalogApiClient(HttpClient httpClient)
{
    public async Task<IReadOnlyList<ProductDto>> GetProductsAsync(CancellationToken cancellationToken)
    {
        var products = await httpClient.GetFromJsonAsync<IReadOnlyList<ProductDto>>("/api/products", cancellationToken);
        return products ?? Array.Empty<ProductDto>();
    }

    public Task<ProductDto?> GetProductAsync(Guid productId, CancellationToken cancellationToken)
    {
        return httpClient.GetFromJsonAsync<ProductDto>($"/api/products/{productId}", cancellationToken);
    }

    public async Task<ProductDto?> CreateAsync(string name, string description, decimal price, CancellationToken cancellationToken)
    {
        var response = await httpClient.PostAsJsonAsync("/api/products", new CreateProductRequest(name, description, price), cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<ProductDto>(cancellationToken: cancellationToken);
    }
}

public record ProductDto(Guid Id, string Name, string Description, decimal Price);

public record CreateProductRequest(string Name, string Description, decimal Price);
