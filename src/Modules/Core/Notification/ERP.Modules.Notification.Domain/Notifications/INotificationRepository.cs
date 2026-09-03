using ERP.SharedKernel.Domain;

namespace ERP.Modules.Notification.Domain.Notifications;

public interface INotificationRepository : IRepository<Notification, Guid>
{
    Task<IReadOnlyCollection<Notification>> GetRetryableAsync(CancellationToken cancellationToken = default);
}
