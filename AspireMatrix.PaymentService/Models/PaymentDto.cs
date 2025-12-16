namespace AspireMatrix.PaymentService.Models;

public record PaymentDto(
    Guid OrderId,
    decimal Amount,
    PaymentStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    string? FailureReason)
{
    public static PaymentDto FromEntity(PaymentEntity entity) =>
        new(entity.OrderExternalId, entity.Amount, entity.Status, entity.CreatedAt, entity.CompletedAt, entity.FailureReason);
}
