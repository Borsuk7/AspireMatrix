using System.Net.Http.Json;

namespace AspireMatrix.Web.Clients;

public sealed class NotificationApiClient(HttpClient httpClient)
{
    public async Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(CancellationToken cancellationToken)
    {
        var notifications = await httpClient.GetFromJsonAsync<IReadOnlyList<NotificationDto>>("/api/notifications", cancellationToken);
        return notifications ?? Array.Empty<NotificationDto>();
    }
}

public record NotificationDto(Guid OrderId, string Message, DateTimeOffset CreatedAt);
