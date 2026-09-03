using ERP.Modules.Notification.Domain.Notifications;
using Microsoft.Extensions.Logging;
using NotificationEntity = global::ERP.Modules.Notification.Domain.Notifications.Notification;

namespace ERP.Modules.Notification.Infrastructure.Dispatch;

/// <summary>Placeholder sender for channels without a configured real provider yet (see module README).</summary>
public sealed class LoggingChannelSender(NotificationChannel channel, ILogger<LoggingChannelSender> logger) : IChannelSender
{
    public NotificationChannel Channel { get; } = channel;

    public Task SendAsync(NotificationEntity notification, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "[{Channel}] Notification {NotificationId} to {Recipient}: {Subject}",
            Channel, notification.Id, notification.Recipient, notification.Subject);

        return Task.CompletedTask;
    }
}
