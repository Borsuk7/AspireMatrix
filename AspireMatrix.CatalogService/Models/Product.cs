namespace AspireMatrix.CatalogService.Models;

public class Product
{
    public int Id { get; set; }

    public Guid ExternalId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal Price { get; set; }
}
