using ERP.SharedKernel.Domain;

namespace ERP.Modules.Notification.Domain.Notifications.Events;

public sealed record NotificationCreated(Guid NotificationId, Guid TenantId, string Recipient) : DomainEvent;

public sealed record NotificationSent(Guid NotificationId) : DomainEvent;

public sealed record NotificationFailed(Guid NotificationId, string Error, int Attempts) : DomainEvent;

public sealed record NotificationDeadLettered(Guid NotificationId) : DomainEvent;
