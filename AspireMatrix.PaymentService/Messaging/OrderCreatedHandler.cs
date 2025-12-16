using AspireMatrix.PaymentService.Data;
using AspireMatrix.PaymentService.Models;
using AspireMatrix.Shared.Messaging;

using Microsoft.EntityFrameworkCore;

namespace AspireMatrix.PaymentService.Messaging;

public class OrderCreatedHandler(PaymentDbContext db, ILogger<OrderCreatedHandler> logger)
{
    public async Task Handle(OrderCreated message, CancellationToken cancellationToken)
    {
        var existing = await db.Payments.FirstOrDefaultAsync(p => p.OrderExternalId == message.OrderExternalId, cancellationToken);
        if (existing is not null)
        {
            logger.LogInformation("Payment already exists for order {OrderId}", message.OrderExternalId);
            return;
        }

        var payment = new PaymentEntity
        {
            OrderExternalId = message.OrderExternalId,
            Amount = message.Total,
            Status = PaymentStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.Payments.Add(payment);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Payment created for order {OrderExternalId} and awaiting completion", message.OrderExternalId);
    }
}
