namespace AspireMatrix.OrderService.Models;

public record OrderLineDto(Guid ProductId, string Name, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => UnitPrice * Quantity;

    public static OrderLineDto FromEntity(OrderLineEntity entity) =>
        new(entity.ProductExternalId, entity.ProductName, entity.Quantity, entity.UnitPrice);
}
