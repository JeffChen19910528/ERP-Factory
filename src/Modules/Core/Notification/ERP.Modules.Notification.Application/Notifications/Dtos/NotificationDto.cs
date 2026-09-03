namespace ERP.Modules.Notification.Application.Notifications.Dtos;

public sealed record NotificationDto(
    Guid Id,
    string Recipient,
    string Channel,
    string Subject,
    string Status,
    int Attempts,
    string? LastError,
    DateTimeOffset? SentAt);
