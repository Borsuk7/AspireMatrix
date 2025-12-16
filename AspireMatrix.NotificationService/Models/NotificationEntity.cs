namespace AspireMatrix.NotificationService.Models;

public class NotificationEntity
{
    public int Id { get; set; }

    public Guid OrderExternalId { get; set; }

    public string Message { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
}
