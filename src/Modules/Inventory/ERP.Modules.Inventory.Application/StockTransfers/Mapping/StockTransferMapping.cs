using ERP.Modules.Inventory.Application.StockTransfers.Dtos;
using StockTransferAggregate = global::ERP.Modules.Inventory.Domain.StockTransfers.StockTransfer;

namespace ERP.Modules.Inventory.Application.StockTransfers.Mapping;

public static class StockTransferMapping
{
    public static StockTransferDto ToDto(this StockTransferAggregate transfer) => new(
        transfer.Id,
        transfer.Code,
        transfer.SourceWarehouseId,
        transfer.DestinationWarehouseId,
        transfer.TransferReason,
        transfer.TransferDate,
        transfer.RequestedBy,
        transfer.RequestedByName,
        transfer.Remark,
        transfer.Status.ToString(),
        transfer.WorkflowInstanceId,
        transfer.Lines.Select(l => new StockTransferLineDto(
            l.Id, l.ProductId, l.LotNumber, l.BatchNumber, l.SourceZoneCode, l.DestinationZoneCode, l.Quantity, l.Remark)).ToArray());
}
