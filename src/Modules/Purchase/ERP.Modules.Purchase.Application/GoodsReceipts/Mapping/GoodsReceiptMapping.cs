using ERP.Modules.Purchase.Application.GoodsReceipts.Dtos;
using GoodsReceiptEntity = global::ERP.Modules.Purchase.Domain.GoodsReceipts.GoodsReceipt;

namespace ERP.Modules.Purchase.Application.GoodsReceipts.Mapping;

public static class GoodsReceiptMapping
{
    public static GoodsReceiptDto ToDto(this GoodsReceiptEntity receipt) => new(
        receipt.Id,
        receipt.Code,
        receipt.PurchaseOrderId,
        receipt.ReceiverId,
        receipt.ReceiverName,
        receipt.ReceiptDate,
        receipt.InspectionStatus.ToString(),
        receipt.Remark,
        receipt.Status.ToString(),
        receipt.WorkflowInstanceId,
        receipt.Lines.Select(l => new GoodsReceiptLineDto(
            l.Id, l.SourcePurchaseOrderLineId, l.ProductId, l.WarehouseId, l.Quantity, l.LotNumber, l.BatchNumber,
            l.SerialNumbers, l.Remark)).ToArray());
}
