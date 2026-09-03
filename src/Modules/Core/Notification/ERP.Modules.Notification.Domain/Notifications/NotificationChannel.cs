namespace ERP.Modules.Notification.Domain.Notifications;

/// <summary>Per docs/architecture.md "Notification" section - Email/SMS/Push/Teams/Slack/Webhook now, LINE/WhatsApp future.</summary>
public enum NotificationChannel
{
    Email = 1,
    Sms = 2,
    Push = 3,
    Teams = 4,
    Slack = 5,
    Webhook = 6
}
