using ERP.Modules.Notification.Domain.Notifications;
using Microsoft.EntityFrameworkCore;
using NotificationEntity = global::ERP.Modules.Notification.Domain.Notifications.Notification;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Notification.Infrastructure.Persistence.Repositories;

public sealed class NotificationRepository(NotificationDbContext dbContext) : EfRepository<NotificationEntity, Guid>(dbContext), INotificationRepository
{
    public async Task<IReadOnlyCollection<NotificationEntity>> GetRetryableAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Notifications
            .Where(n => n.Status == NotificationStatus.Pending && n.Attempts < NotificationEntity.MaxAttempts)
            .ToListAsync(cancellationToken);

}
