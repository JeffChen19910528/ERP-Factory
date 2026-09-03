using ERP.BuildingBlocks.Application.Events;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Queries.GetCrossDockTaskHistory;
using ERP.Modules.WarehouseManagement.Domain.CrossDock.Events;
using MediatR;

namespace ERP.Modules.WarehouseManagement.Application.CrossDock.EventHandlers;

/// <summary>
/// Writes one Cross Dock History row per domain event CrossDockTask raises (Business Rule 10,
/// docs/specifications/usecases/warehouse/CrossDock.md) - mirrors WaveHistoryEventHandler exactly, the only
/// way "Cross Dock History" can be answered truthfully, since MediatR domain events are otherwise ephemeral
/// (published once, then cleared).
/// </summary>
public sealed class CrossDockHistoryEventHandler(ICrossDockHistoryWriter historyWriter) :
    INotificationHandler<DomainEventNotification<CrossDockTaskCreated>>,
    INotificationHandler<DomainEventNotification<CrossDockSourceBinConfirmed>>,
    INotificationHandler<DomainEventNotification<CrossDockItemConfirmed>>,
    INotificationHandler<DomainEventNotification<CrossDockDestinationBinConfirmed>>,
    INotificationHandler<DomainEventNotification<CrossDockExceptionFlagged>>,
    INotificationHandler<DomainEventNotification<CrossDockExceptionResolved>>,
    INotificationHandler<DomainEventNotification<CrossDockTaskConfirmed>>,
    INotificationHandler<DomainEventNotification<CrossDockTaskCompleted>>,
    INotificationHandler<DomainEventNotification<CrossDockTaskCancelled>>
{
    public Task Handle(DomainEventNotification<CrossDockTaskCreated> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(
            e.CrossDockTaskId, "Created",
            $"Cross Dock Task created for Warehouse Task {e.WarehouseTaskId}: Source Bin {e.SourceBinId} -> Destination Bin {e.DestinationBinId}.",
            e.OccurredAt, null, cancellationToken);
    }

    public Task Handle(DomainEventNotification<CrossDockSourceBinConfirmed> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(e.CrossDockTaskId, "SourceBinConfirmed", "Source Bin confirmed.", e.OccurredAt, null, cancellationToken);
    }

    public Task Handle(DomainEventNotification<CrossDockItemConfirmed> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(e.CrossDockTaskId, "ItemConfirmed", "Item (Product/Lot/Batch/Serial) confirmed.", e.OccurredAt, null, cancellationToken);
    }

    public Task Handle(DomainEventNotification<CrossDockDestinationBinConfirmed> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(e.CrossDockTaskId, "DestinationBinConfirmed", "Destination Bin confirmed.", e.OccurredAt, null, cancellationToken);
    }

    public Task Handle(DomainEventNotification<CrossDockExceptionFlagged> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(e.CrossDockTaskId, "ExceptionFlagged", $"Exception flagged: {e.Reason}.", e.OccurredAt, null, cancellationToken);
    }

    public Task Handle(DomainEventNotification<CrossDockExceptionResolved> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(e.CrossDockTaskId, "ExceptionResolved", "Exception resolved; all three confirmations cleared.", e.OccurredAt, null, cancellationToken);
    }

    public Task Handle(DomainEventNotification<CrossDockTaskConfirmed> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(e.CrossDockTaskId, "Confirmed", "Cross Dock Task confirmed - all three facts recorded without mismatch.", e.OccurredAt, null, cancellationToken);
    }

    public Task Handle(DomainEventNotification<CrossDockTaskCompleted> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(e.CrossDockTaskId, "Completed", "Cross Dock Task completed.", e.OccurredAt, null, cancellationToken);
    }

    public Task Handle(DomainEventNotification<CrossDockTaskCancelled> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(e.CrossDockTaskId, "Cancelled", "Cross Dock Task cancelled.", e.OccurredAt, null, cancellationToken);
    }
}
