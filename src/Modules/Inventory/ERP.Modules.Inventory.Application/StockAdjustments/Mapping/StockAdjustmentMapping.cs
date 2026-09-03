using ERP.Modules.Inventory.Application.StockAdjustments.Dtos;
using StockAdjustmentAggregate = global::ERP.Modules.Inventory.Domain.StockAdjustments.StockAdjustment;

namespace ERP.Modules.Inventory.Application.StockAdjustments.Mapping;

public static class StockAdjustmentMapping
{
    public static StockAdjustmentDto ToDto(this StockAdjustmentAggregate adjustment) => new(
        adjustment.Id,
        adjustment.Code,
        adjustment.Reason,
        adjustment.ReferenceDocumentType,
        adjustment.ReferenceDocumentId,
        adjustment.RequestedBy,
        adjustment.RequestedByName,
        adjustment.Remark,
        adjustment.Status.ToString(),
        adjustment.WorkflowInstanceId,
        adjustment.Lines.Select(l => new StockAdjustmentLineDto(
            l.Id, l.ProductId, l.WarehouseId, l.LotNumber, l.BatchNumber, l.Direction.ToString(), l.Quantity, l.Remark)).ToArray());
}
