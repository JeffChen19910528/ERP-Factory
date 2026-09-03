using ERP.Modules.Notification.Application.Notifications.Contracts;
using ERP.Modules.Notification.Domain.Notifications;
using Microsoft.Extensions.Logging;
using NotificationEntity = global::ERP.Modules.Notification.Domain.Notifications.Notification;

namespace ERP.Modules.Notification.Infrastructure.Dispatch;

/// <summary>
/// Routes to a per-channel sender. Email/SMS/Push/Teams/Slack have no real provider credentials
/// configured in this Phase 1 pass - they log at Information level and count as "sent" so the
/// pipeline is exercised end-to-end; only Webhook makes a real HTTP call. Swap in real providers
/// (SendGrid/Twilio/etc.) behind the same IChannelSender interface without touching Application.
/// </summary>
public interface IChannelSender
{
    NotificationChannel Channel { get; }

    Task SendAsync(NotificationEntity notification, CancellationToken cancellationToken);
}

public sealed class ChannelNotificationDispatcher(IEnumerable<IChannelSender> senders, ILogger<ChannelNotificationDispatcher> logger)
    : INotificationDispatcher
{
    public Task DispatchAsync(NotificationEntity notification, CancellationToken cancellationToken = default)
    {
        var sender = senders.FirstOrDefault(s => s.Channel == notification.Channel);

        if (sender is null)
        {
            logger.LogWarning("No sender registered for channel {Channel}; notification {NotificationId} will fail", notification.Channel, notification.Id);
            throw new InvalidOperationException($"No sender registered for channel {notification.Channel}.");
        }

        return sender.SendAsync(notification, cancellationToken);
    }
}
