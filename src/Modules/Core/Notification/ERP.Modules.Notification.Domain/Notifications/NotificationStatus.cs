namespace ERP.Modules.Notification.Domain.Notifications;

public enum NotificationStatus
{
    Pending = 1,
    Sent = 2,
    Failed = 3,
    DeadLettered = 4
}
