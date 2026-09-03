using ERP.BuildingBlocks.Application.Events;
using ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveHistory;
using ERP.Modules.WarehouseManagement.Domain.Waves.Events;
using MediatR;

namespace ERP.Modules.WarehouseManagement.Application.Waves.EventHandlers;

/// <summary>
/// Writes one Wave History row per domain event Wave raises (Business Rule 9, docs/specifications/usecases/
/// warehouse/WavePicking.md) - mirrors WarehouseTaskHistoryEventHandler exactly, the only way "Wave History"
/// can be answered truthfully, since MediatR domain events are otherwise ephemeral (published once, then
/// cleared).
/// </summary>
public sealed class WaveHistoryEventHandler(IWaveHistoryWriter historyWriter) :
    INotificationHandler<DomainEventNotification<WaveCreated>>,
    INotificationHandler<DomainEventNotification<WavePriorityChanged>>,
    INotificationHandler<DomainEventNotification<WaveReleased>>,
    INotificationHandler<DomainEventNotification<WaveCompleted>>,
    INotificationHandler<DomainEventNotification<WaveCancelled>>
{
    public Task Handle(DomainEventNotification<WaveCreated> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(
            e.WaveId, "Created", $"Wave created with {e.PickListCount} member Pick List(s) for Warehouse {e.WarehouseId}.", e.OccurredAt,
            null, cancellationToken);
    }

    public Task Handle(DomainEventNotification<WavePriorityChanged> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(
            e.WaveId, "PriorityChanged", $"Priority changed from {e.PreviousPriority} to {e.NewPriority}.", e.OccurredAt, null, cancellationToken);
    }

    public Task Handle(DomainEventNotification<WaveReleased> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(e.WaveId, "Released", "Wave released.", e.OccurredAt, null, cancellationToken);
    }

    public Task Handle(DomainEventNotification<WaveCompleted> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(e.WaveId, "Completed", "Wave completed - every member Pick List reached Completed.", e.OccurredAt, null, cancellationToken);
    }

    public Task Handle(DomainEventNotification<WaveCancelled> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(e.WaveId, "Cancelled", "Wave cancelled.", e.OccurredAt, null, cancellationToken);
    }
}
