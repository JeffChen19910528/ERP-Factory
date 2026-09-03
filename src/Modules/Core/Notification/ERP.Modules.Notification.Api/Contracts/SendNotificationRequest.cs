using ERP.Modules.Notification.Domain.Notifications;

namespace ERP.Modules.Notification.Api.Contracts;

public sealed record SendNotificationRequest(string Recipient, NotificationChannel Channel, string Subject, string Body);
