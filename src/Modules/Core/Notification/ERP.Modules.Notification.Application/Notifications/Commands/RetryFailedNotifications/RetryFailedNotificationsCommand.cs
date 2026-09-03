using ERP.Modules.Notification.Application.Notifications.Contracts;
using ERP.Modules.Notification.Domain.Notifications;
using ERP.SharedKernel.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Notification.Application.Notifications.Commands.RetryFailedNotifications;

/// <summary>
/// Re-attempts every retryable (Pending, Attempts &lt; MaxAttempts) notification. Intended to be
/// invoked by a scheduled background job (performance-standard.md: notifications must not block HTTP
/// requests) - no such scheduler is wired up yet in this Phase 1 pass (see module README).
/// </summary>
public sealed record RetryFailedNotificationsCommand : IRequest<int>;

public sealed class RetryFailedNotificationsCommandHandler(
    INotificationRepository repository,
    INotificationDispatcher dispatcher,
    IUnitOfWork unitOfWork,
    ILogger<RetryFailedNotificationsCommandHandler> logger) : IRequestHandler<RetryFailedNotificationsCommand, int>
{
    public async Task<int> Handle(RetryFailedNotificationsCommand request, CancellationToken cancellationToken)
    {
        var retryable = await repository.GetRetryableAsync(cancellationToken);
        var succeeded = 0;

        foreach (var notification in retryable)
        {
            try
            {
                await dispatcher.DispatchAsync(notification, cancellationToken);
                notification.MarkSent();
                succeeded++;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Retry failed for Notification {NotificationId}", notification.Id);
                notification.MarkFailed(ex.Message);
            }

            repository.Update(notification);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return succeeded;
    }
}
