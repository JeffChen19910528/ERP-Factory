using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Purchase.Domain.PurchaseReturns;

/// <summary>
/// Child entity. Records the quantity being returned against one Goods Receipt line - Product/Warehouse/
/// Lot/Batch are all copied from the source line, never independently supplied (a return departs from
/// wherever the goods actually were, not a re-selected location). Populated only at Create time - never
/// mutated afterward, matching GoodsReceiptLine's own "only ever added at Create" precedent.
/// </summary>
public sealed class PurchaseReturnLine : Entity<Guid>
{
    public Guid PurchaseReturnId { get; private set; }

    public Guid SourceGoodsReceiptLineId { get; private set; }

    public Guid ProductId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public decimal Quantity { get; private set; }

    public string? LotNumber { get; private set; }

    public string? BatchNumber { get; private set; }

    public string? Remark { get; private set; }

    private PurchaseReturnLine()
    {
    }

    internal PurchaseReturnLine(
        Guid purchaseReturnId, Guid sourceGoodsReceiptLineId, Guid productId, Guid warehouseId, decimal quantity,
        string? lotNumber, string? batchNumber, string? remark)
        : base(Guid.NewGuid())
    {
        if (warehouseId == Guid.Empty)
        {
            throw new DomainException("PURCHASE_RETURN_LINE_WAREHOUSE_REQUIRED", "Warehouse is required.");
        }

        if (quantity <= 0)
        {
            throw new DomainException("PURCHASE_RETURN_LINE_QUANTITY_INVALID", "Quantity must be greater than zero.");
        }

        PurchaseReturnId = purchaseReturnId;
        SourceGoodsReceiptLineId = sourceGoodsReceiptLineId;
        ProductId = productId;
        WarehouseId = warehouseId;
        Quantity = quantity;
        LotNumber = lotNumber;
        BatchNumber = batchNumber;
        Remark = remark;
    }
}
