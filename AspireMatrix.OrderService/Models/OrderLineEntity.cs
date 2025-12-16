namespace AspireMatrix.OrderService.Models;

public class OrderLineEntity
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public Guid ProductExternalId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public OrderEntity? Order { get; set; }
}
