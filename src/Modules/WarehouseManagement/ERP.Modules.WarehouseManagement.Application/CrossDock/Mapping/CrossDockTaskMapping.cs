using ERP.Modules.WarehouseManagement.Application.CrossDock.Dtos;
using ERP.Modules.WarehouseManagement.Domain.CrossDock;

namespace ERP.Modules.WarehouseManagement.Application.CrossDock.Mapping;

public static class CrossDockTaskMapping
{
    public static CrossDockTaskDto ToDto(this CrossDockTask task) => new(
        task.Id, task.WarehouseTaskId, task.SourceBinId, task.DestinationBinId, task.Status.ToString(), task.IsSourceBinConfirmed,
        task.IsItemConfirmed, task.IsDestinationBinConfirmed, task.ConfirmedLotNumber, task.ConfirmedBatchNumber,
        task.ConfirmedSerialNumbers, task.ExceptionReason, task.SourceReferenceType, task.SourceReferenceId, task.DemandReferenceType,
        task.DemandReferenceId, task.Remark);
}
