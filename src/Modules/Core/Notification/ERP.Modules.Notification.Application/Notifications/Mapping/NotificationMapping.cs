using ERP.Modules.Notification.Application.Notifications.Dtos;

namespace ERP.Modules.Notification.Application.Notifications.Mapping;

public static class NotificationMapping
{
    public static NotificationDto ToDto(this global::ERP.Modules.Notification.Domain.Notifications.Notification notification) => new(
        notification.Id,
        notification.Recipient,
        notification.Channel.ToString(),
        notification.Subject,
        notification.Status.ToString(),
        notification.Attempts,
        notification.LastError,
        notification.SentAt);
}
