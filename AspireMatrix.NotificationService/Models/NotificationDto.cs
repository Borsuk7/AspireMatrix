namespace AspireMatrix.NotificationService.Models;

public record NotificationDto(Guid OrderId, string Message, DateTimeOffset CreatedAt)
{
    public static NotificationDto FromEntity(NotificationEntity entity) =>
        new(entity.OrderExternalId, entity.Message, entity.CreatedAt);
}
