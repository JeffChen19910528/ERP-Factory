using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.Modules.ImportExport.Domain.ExportBatches.Events;
using MediatR;

namespace ERP.Modules.ImportExport.Application.ExportBatches.EventHandlers;

/// <summary>Notifies the requester only for async/background export runs, never for a synchronous RunExportCommand caller who already has the bytes - mirrors ReportExecutionCompletedNotificationHandler exactly.</summary>
public sealed class ExportBatchCompletedNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<ExportBatchCompleted>>
{
    public Task Handle(DomainEventNotification<ExportBatchCompleted> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        if (!domainEvent.IsAsync || string.IsNullOrWhiteSpace(domainEvent.NotificationRecipient))
        {
            return Task.CompletedTask;
        }

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.NotificationRecipient,
                "Email",
                "Export completed",
                $"Your export {domainEvent.ExportBatchId} has completed and its result is ready to download."),
            cancellationToken);
    }
}

public sealed class ExportBatchFailedNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<ExportBatchFailed>>
{
    public Task Handle(DomainEventNotification<ExportBatchFailed> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        if (!domainEvent.IsAsync || string.IsNullOrWhiteSpace(domainEvent.NotificationRecipient))
        {
            return Task.CompletedTask;
        }

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.NotificationRecipient,
                "Email",
                "Export failed",
                $"Your export {domainEvent.ExportBatchId} failed: {domainEvent.ErrorMessage}"),
            cancellationToken);
    }
}
