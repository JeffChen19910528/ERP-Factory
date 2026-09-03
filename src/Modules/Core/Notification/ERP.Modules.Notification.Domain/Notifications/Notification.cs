using ERP.Modules.Notification.Domain.Notifications.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Notification.Domain.Notifications;

/// <summary>
/// Aggregate Root. Notification owns notification (module-boundary-standard.md) - other modules
/// request delivery through the generic NotificationRequested event/command, never by writing to
/// this module's tables. Failed sends retry up to <see cref="MaxAttempts"/> before being dead-lettered
/// (api-standard.md: "Notification Failure -> Retry Async").
/// </summary>
public sealed class Notification : TenantOwnedAggregateRoot<Guid>
{
    public const int MaxAttempts = 3;

    public string Recipient { get; private set; } = null!;

    public NotificationChannel Channel { get; private set; }

    public string Subject { get; private set; } = null!;

    public string Body { get; private set; } = null!;

    public NotificationStatus Status { get; private set; }

    public int Attempts { get; private set; }

    public string? LastError { get; private set; }

    public DateTimeOffset? SentAt { get; private set; }

    private Notification()
    {
    }

    private Notification(Guid id, Guid tenantId, string recipient, NotificationChannel channel, string subject, string body, Guid createdBy)
        : base(id, tenantId)
    {
        Recipient = recipient;
        Channel = channel;
        Subject = subject;
        Body = body;
        Status = NotificationStatus.Pending;
        MarkCreated(createdBy);
    }

    public static Notification Create(Guid tenantId, string recipient, NotificationChannel channel, string subject, string body, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(recipient))
        {
            throw new DomainException("NOTIFICATION_RECIPIENT_REQUIRED", "Recipient is required.");
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            throw new DomainException("NOTIFICATION_BODY_REQUIRED", "Body is required.");
        }

        var notification = new Notification(Guid.NewGuid(), tenantId, recipient.Trim(), channel, subject?.Trim() ?? string.Empty, body, createdBy);
        notification.RaiseDomainEvent(new NotificationCreated(notification.Id, notification.TenantId, notification.Recipient));
        return notification;
    }

    public void MarkSent()
    {
        if (Status != NotificationStatus.Pending)
        {
            throw new BusinessRuleViolationException("NOTIFICATION_INVALID_TRANSITION", "Only a Pending notification can be marked sent.");
        }

        Status = NotificationStatus.Sent;
        SentAt = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new NotificationSent(Id));
    }

    public void MarkFailed(string error)
    {
        if (Status != NotificationStatus.Pending)
        {
            throw new BusinessRuleViolationException("NOTIFICATION_INVALID_TRANSITION", "Only a Pending notification can be marked failed.");
        }

        Attempts++;
        LastError = error;

        if (Attempts >= MaxAttempts)
        {
            Status = NotificationStatus.DeadLettered;
            RaiseDomainEvent(new NotificationDeadLettered(Id));
        }
        else
        {
            Status = NotificationStatus.Pending;
            RaiseDomainEvent(new NotificationFailed(Id, error, Attempts));
        }
    }

    public bool CanRetry() => Status == NotificationStatus.Pending && Attempts < MaxAttempts;
}
