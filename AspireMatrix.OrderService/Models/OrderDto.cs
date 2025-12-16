namespace AspireMatrix.OrderService.Models;

public record OrderDto(
    Guid Id,
    string CustomerExternalId,
    IReadOnlyList<OrderLineDto> Items,
    decimal Total,
    OrderStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    string? FailureReason)
{
    public static OrderDto FromEntity(OrderEntity entity) =>
        new(
            entity.ExternalId,
            entity.CustomerExternalId,
            entity.Lines.Select(OrderLineDto.FromEntity).ToArray(),
            entity.Total,
            entity.Status,
            entity.CreatedAt,
            entity.CompletedAt,
            entity.FailureReason);
}
