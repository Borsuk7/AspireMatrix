using AspireMatrix.NotificationService.Data;
using AspireMatrix.NotificationService.Models;
using AspireMatrix.Shared.Messaging;

using Microsoft.EntityFrameworkCore;

namespace AspireMatrix.NotificationService.Messaging;

public class PaymentNotificationHandler(NotificationDbContext db, ILogger<PaymentNotificationHandler> logger)
{
    public async Task Handle(PaymentCompleted message, CancellationToken cancellationToken)
    {
        var exists = await db.Notifications.AnyAsync(n => n.OrderExternalId == message.OrderExternalId, cancellationToken);
        if (exists)
        {
            return;
        }

        var text = message.Succeeded
            ? $"Order {message.OrderExternalId} payment succeeded."
            : $"Order {message.OrderExternalId} payment failed: {message.Reason ?? "unknown"}";

        db.Notifications.Add(new NotificationEntity
        {
            OrderExternalId = message.OrderExternalId,
            Message = text,
            CreatedAt = DateTimeOffset.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Notification recorded for order {OrderId}", message.OrderExternalId);
    }
}
