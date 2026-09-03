using ERP.Modules.Purchase.Application.PurchaseReturns.Dtos;
using PurchaseReturnEntity = global::ERP.Modules.Purchase.Domain.PurchaseReturns.PurchaseReturn;

namespace ERP.Modules.Purchase.Application.PurchaseReturns.Mapping;

public static class PurchaseReturnMapping
{
    public static PurchaseReturnDto ToDto(this PurchaseReturnEntity purchaseReturn) => new(
        purchaseReturn.Id,
        purchaseReturn.Code,
        purchaseReturn.GoodsReceiptId,
        purchaseReturn.PurchaseOrderId,
        purchaseReturn.SupplierId,
        purchaseReturn.ReturnReason,
        purchaseReturn.ReturnDate,
        purchaseReturn.Remark,
        purchaseReturn.Status.ToString(),
        purchaseReturn.WorkflowInstanceId,
        purchaseReturn.Lines.Select(l => new PurchaseReturnLineDto(
            l.Id, l.SourceGoodsReceiptLineId, l.ProductId, l.WarehouseId, l.Quantity, l.LotNumber, l.BatchNumber, l.Remark)).ToArray());
}
