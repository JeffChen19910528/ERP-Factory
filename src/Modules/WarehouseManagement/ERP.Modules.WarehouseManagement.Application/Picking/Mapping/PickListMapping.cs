using ERP.Modules.WarehouseManagement.Application.Picking.Dtos;
using ERP.Modules.WarehouseManagement.Domain.Picking;

namespace ERP.Modules.WarehouseManagement.Application.Picking.Mapping;

public static class PickListMapping
{
    public static PickListLineDto ToDto(this PickListLine line) => new(
        line.Id, line.ShipmentLineId, line.ProductId, line.RequestedQuantity, line.PickedQuantity, line.SuggestedBinId,
        line.IsDirected, line.WarehouseTaskId, line.LineStatus.ToString(), line.ConfirmedBinId, line.ConfirmedLotNumber,
        line.ConfirmedBatchNumber, line.ConfirmedSerialNumbers, line.ShortPickReason, line.ExceptionReason);

    public static PickListDto ToDto(this PickList pickList) => new(
        pickList.Id, pickList.ShipmentId, pickList.WarehouseId, pickList.PickingStrategy.ToString(), pickList.Status.ToString(),
        pickList.Remark, pickList.Lines.Select(l => l.ToDto()).ToList());
}
