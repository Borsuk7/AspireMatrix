namespace AspireMatrix.CatalogService.Models;

public record ProductDto(Guid Id, string Name, string Description, decimal Price)
{
    public static ProductDto FromEntity(Product product) =>
        new(product.ExternalId, product.Name, product.Description, product.Price);
}
