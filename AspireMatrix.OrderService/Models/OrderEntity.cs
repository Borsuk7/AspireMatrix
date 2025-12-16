namespace AspireMatrix.OrderService.Models;

public class OrderEntity
{
    public int Id { get; set; }

    public Guid ExternalId { get; set; }

    public string CustomerExternalId { get; set; } = string.Empty;

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public decimal Total { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public string? FailureReason { get; set; }

    public List<OrderLineEntity> Lines { get; set; } = [];
}
