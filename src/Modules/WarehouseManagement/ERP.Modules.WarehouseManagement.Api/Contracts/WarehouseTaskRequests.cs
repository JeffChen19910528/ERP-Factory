using WarehouseTaskPriority = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskPriority;
using WarehouseTaskType = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskType;

namespace ERP.Modules.WarehouseManagement.Api.Contracts;

public sealed record CreateWarehouseTaskRequest(
    WarehouseTaskType TaskType, Guid WarehouseId, Guid ProductId, decimal Quantity, string? LotNumber,
    string? BatchNumber, string? SerialNumbers, Guid? SourceBinId, Guid? DestinationBinId,
    WarehouseTaskPriority Priority, string? SourceReferenceType, Guid? SourceReferenceId, string? Remark);

public sealed record AssignWarehouseTaskRequest(Guid AssignedToUserId, string AssignedToUserName);

public sealed record ChangeWarehouseTaskPriorityRequest(WarehouseTaskPriority Priority);
