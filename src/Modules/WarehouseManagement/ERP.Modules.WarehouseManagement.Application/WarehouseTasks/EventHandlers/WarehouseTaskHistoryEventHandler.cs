using ERP.BuildingBlocks.Application.Events;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.GetWarehouseTaskHistory;
using ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.Events;
using MediatR;

namespace ERP.Modules.WarehouseManagement.Application.WarehouseTasks.EventHandlers;

/// <summary>
/// Writes one Task History row per domain event WarehouseTask raises (Business Rule 5,
/// docs/specifications/usecases/warehouse/WarehouseTask.md) - the only way "Task History" can be answered
/// truthfully, since MediatR domain events are otherwise ephemeral (published once, then cleared).
/// </summary>
public sealed class WarehouseTaskHistoryEventHandler(IWarehouseTaskHistoryWriter historyWriter) :
    INotificationHandler<DomainEventNotification<WarehouseTaskCreated>>,
    INotificationHandler<DomainEventNotification<WarehouseTaskAssigned>>,
    INotificationHandler<DomainEventNotification<WarehouseTaskPriorityChanged>>,
    INotificationHandler<DomainEventNotification<WarehouseTaskStarted>>,
    INotificationHandler<DomainEventNotification<WarehouseTaskCompleted>>,
    INotificationHandler<DomainEventNotification<WarehouseTaskCancelled>>
{
    public Task Handle(DomainEventNotification<WarehouseTaskCreated> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(
            e.WarehouseTaskId, "Created", $"Task created ({e.TaskType}, Product {e.ProductId}, Qty {e.Quantity}).", e.OccurredAt, cancellationToken);
    }

    public Task Handle(DomainEventNotification<WarehouseTaskAssigned> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(e.WarehouseTaskId, "Assigned", $"Assigned to {e.AssignedToUserName}.", e.OccurredAt, cancellationToken);
    }

    public Task Handle(DomainEventNotification<WarehouseTaskPriorityChanged> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(
            e.WarehouseTaskId, "PriorityChanged", $"Priority changed from {e.PreviousPriority} to {e.NewPriority}.", e.OccurredAt, cancellationToken);
    }

    public Task Handle(DomainEventNotification<WarehouseTaskStarted> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(e.WarehouseTaskId, "Started", "Task started.", e.OccurredAt, cancellationToken);
    }

    public Task Handle(DomainEventNotification<WarehouseTaskCompleted> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(e.WarehouseTaskId, "Completed", "Task completed.", e.OccurredAt, cancellationToken);
    }

    public Task Handle(DomainEventNotification<WarehouseTaskCancelled> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        return historyWriter.RecordAsync(e.WarehouseTaskId, "Cancelled", "Task cancelled.", e.OccurredAt, cancellationToken);
    }
}
