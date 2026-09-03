using System.Net.Http.Json;
using ERP.Modules.Notification.Domain.Notifications;
using NotificationEntity = global::ERP.Modules.Notification.Domain.Notifications.Notification;

namespace ERP.Modules.Notification.Infrastructure.Dispatch;

/// <summary>The one channel with a real, working delivery mechanism in this Phase 1 pass: an HTTP POST to a configured webhook URL.</summary>
public sealed class WebhookChannelSender(HttpClient httpClient) : IChannelSender
{
    public NotificationChannel Channel => NotificationChannel.Webhook;

    public async Task SendAsync(NotificationEntity notification, CancellationToken cancellationToken)
    {
        var response = await httpClient.PostAsJsonAsync(
            notification.Recipient,
            new { notification.Subject, notification.Body },
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }
}
