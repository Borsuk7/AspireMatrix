using AspireMatrix.OrderService.Data;
using AspireMatrix.OrderService.Models;
using AspireMatrix.Shared.Messaging;

using Microsoft.EntityFrameworkCore;

namespace AspireMatrix.OrderService.Messaging;

public class PaymentCompletedHandler(OrderDbContext db, ILogger<PaymentCompletedHandler> logger)
{
    public async Task Handle(PaymentCompleted message, CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.ExternalId == message.OrderExternalId, cancellationToken);

        if (order is null)
        {
            logger.LogWarning("Order with external id {OrderExternalId} not found when applying payment status", message.OrderExternalId);
            return;
        }

        if (message.Succeeded)
        {
            order.Status = OrderStatus.Paid;
            order.CompletedAt = DateTimeOffset.UtcNow;
            order.FailureReason = null;
        }
        else
        {
            order.Status = OrderStatus.Failed;
            order.CompletedAt = DateTimeOffset.UtcNow;
            order.FailureReason = message.Reason;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
