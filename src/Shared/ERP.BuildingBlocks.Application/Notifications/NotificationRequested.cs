using MediatR;

namespace ERP.BuildingBlocks.Application.Notifications;

/// <summary>
/// Published by any module that needs a notification delivered. The Notification module subscribes
/// and owns persistence/dispatch - no module writes to Notification's tables directly
/// (module-boundary-standard.md).
/// </summary>
public sealed record NotificationRequested(
    Guid TenantId,
    string Recipient,
    string Channel,
    string Subject,
    string Body) : INotification;
