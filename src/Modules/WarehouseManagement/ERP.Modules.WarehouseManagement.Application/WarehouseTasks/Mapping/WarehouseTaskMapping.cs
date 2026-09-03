using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Dtos;
using WarehouseTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTask;

namespace ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Mapping;

public static class WarehouseTaskMapping
{
    public static WarehouseTaskDto ToDto(this WarehouseTaskAggregate task) => new(
        task.Id,
        task.TaskType.ToString(),
        task.WarehouseId,
        task.ProductId,
        task.Quantity,
        task.LotNumber,
        task.BatchNumber,
        task.SerialNumbers,
        task.SourceBinId,
        task.DestinationBinId,
        task.Priority.ToString(),
        task.Status.ToString(),
        task.AssignedToUserId,
        task.AssignedToUserName,
        task.SourceReferenceType,
        task.SourceReferenceId,
        task.Remark);
}
