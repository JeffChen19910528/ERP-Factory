using ERP.BuildingBlocks.Application.Notifications;
using ERP.Modules.Notification.Application.Notifications.Commands.SendNotification;
using ERP.Modules.Notification.Domain.Notifications;
using MediatR;

namespace ERP.Modules.Notification.Application.Notifications.EventHandlers;

/// <summary>
/// Notification module's side of the cross-module contract: any module publishes
/// <see cref="NotificationRequested"/> (a shared, infrastructure-agnostic notification), and only
/// this handler turns it into a persisted, dispatched Notification (module-boundary-standard.md).
/// </summary>
public sealed class NotificationRequestedHandler(ISender sender) : INotificationHandler<NotificationRequested>
{
    public Task Handle(NotificationRequested notification, CancellationToken cancellationToken)
    {
        var channel = Enum.TryParse<NotificationChannel>(notification.Channel, ignoreCase: true, out var parsed)
            ? parsed
            : NotificationChannel.Email;

        return sender.Send(
            new SendNotificationCommand(notification.TenantId, notification.Recipient, channel, notification.Subject, notification.Body),
            cancellationToken);
    }
}
