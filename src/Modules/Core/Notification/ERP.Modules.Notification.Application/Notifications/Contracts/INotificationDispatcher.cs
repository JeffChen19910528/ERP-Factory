namespace ERP.Modules.Notification.Application.Notifications.Contracts;

/// <summary>Sends a single Notification through its Channel. Implemented per-channel in Infrastructure.</summary>
public interface INotificationDispatcher
{
    Task DispatchAsync(global::ERP.Modules.Notification.Domain.Notifications.Notification notification, CancellationToken cancellationToken = default);
}
