using ERP.Modules.WarehouseManagement.Application.PutAway.Dtos;
using ERP.Modules.WarehouseManagement.Domain.PutAway;

namespace ERP.Modules.WarehouseManagement.Application.PutAway.Mapping;

public static class PutAwayTaskMapping
{
    public static PutAwayTaskDto ToDto(this PutAwayTask task) => new(
        task.Id, task.WarehouseTaskId, task.Strategy.ToString(), task.SuggestedBinId, task.IsDirected, task.Status.ToString(),
        task.ConfirmedBinId, task.IsItemConfirmed, task.ConfirmedLotNumber, task.ConfirmedBatchNumber, task.ConfirmedSerialNumbers,
        task.ExceptionReason);
}
