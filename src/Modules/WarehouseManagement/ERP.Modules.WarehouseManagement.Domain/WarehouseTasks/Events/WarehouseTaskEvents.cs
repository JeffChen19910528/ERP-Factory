using ERP.SharedKernel.Domain;

namespace ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.Events;

public sealed record WarehouseTaskCreated(
    Guid WarehouseTaskId, Guid TenantId, Guid CompanyId, WarehouseTaskType TaskType, Guid WarehouseId, Guid ProductId,
    decimal Quantity) : DomainEvent;

public sealed record WarehouseTaskAssigned(Guid WarehouseTaskId, Guid AssignedToUserId, string AssignedToUserName) : DomainEvent;

public sealed record WarehouseTaskPriorityChanged(Guid WarehouseTaskId, WarehouseTaskPriority PreviousPriority, WarehouseTaskPriority NewPriority) : DomainEvent;

public sealed record WarehouseTaskStarted(Guid WarehouseTaskId) : DomainEvent;

public sealed record WarehouseTaskCompleted(Guid WarehouseTaskId) : DomainEvent;

public sealed record WarehouseTaskCancelled(Guid WarehouseTaskId) : DomainEvent;
