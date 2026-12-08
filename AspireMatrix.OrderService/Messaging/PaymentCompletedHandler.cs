using AspireMatrix.OrderService.Data;
using AspireMatrix.Shared.Messaging;

namespace AspireMatrix.OrderService.Messaging;

public class PaymentCompletedHandler(OrderDbContext db, ILogger<PaymentCompletedHandler> logger)
{
    public async Task Handle(PaymentCompleted message, CancellationToken cancellationToken)
    {
        var updated = await db.CompletePendingAsync(message.OrderExternalId, message.Succeeded,
            DateTimeOffset.UtcNow, message.Reason, cancellationToken);
        if (updated == 0)
            logger.LogInformation("No pending order matched payment completion for {OrderId}", message.OrderExternalId);
    }
}
