using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.Modules.ImportExport.Domain.ImportBatches.Events;
using MediatR;

namespace ERP.Modules.ImportExport.Application.ImportBatches.EventHandlers;

/// <summary>Import Commit/Rollback always run synchronously in this pass (no async/Hangfire commit path - see README's known gaps), so these notify unconditionally rather than only for scheduled runs, unlike Reporting/Export's IsScheduled-gated handlers.</summary>
public sealed class ImportBatchCommittedNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<ImportBatchCommitted>>
{
    public Task Handle(DomainEventNotification<ImportBatchCommitted> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.NotificationRecipient,
                "Email",
                "Import completed",
                $"Import batch {domainEvent.ImportBatchId} committed {domainEvent.CommittedRowCount} row(s); {domainEvent.FailedRowCount} row(s) failed."),
            cancellationToken);
    }
}

public sealed class ImportBatchRolledBackNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<ImportBatchRolledBack>>
{
    public Task Handle(DomainEventNotification<ImportBatchRolledBack> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.NotificationRecipient,
                "Email",
                "Import rolled back",
                $"Import batch {domainEvent.ImportBatchId} was rolled back ({domainEvent.RolledBackRowCount} row(s) reversed)."),
            cancellationToken);
    }
}
