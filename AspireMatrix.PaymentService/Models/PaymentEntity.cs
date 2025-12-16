namespace AspireMatrix.PaymentService.Models;

public class PaymentEntity
{
    public int Id { get; set; }

    public Guid OrderExternalId { get; set; }

    public decimal Amount { get; set; }

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public string? FailureReason { get; set; }
}
