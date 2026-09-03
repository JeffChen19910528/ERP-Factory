using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Purchase.Domain.GoodsReceipts;

/// <summary>
/// Child entity. Records physical quantity received against one Purchase Order line, into one selected
/// Warehouse - never a price (that already lives, frozen, on the source PurchaseOrderLine). Populated only
/// at Create time - never mutated afterward, matching PurchaseOrderLine's own "only ever added at Create"
/// precedent. SerialNumbers is a placeholder-only field this pass - not forwarded to Inventory's own
/// posting call (see the BA spec's "Lot / Batch / Serial placeholder integration" section).
/// </summary>
public sealed class GoodsReceiptLine : Entity<Guid>
{
    public Guid GoodsReceiptId { get; private set; }

    public Guid SourcePurchaseOrderLineId { get; private set; }

    public Guid ProductId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public decimal Quantity { get; private set; }

    public string? LotNumber { get; private set; }

    public string? BatchNumber { get; private set; }

    private readonly List<string> _serialNumbers = [];

    public IReadOnlyCollection<string> SerialNumbers => _serialNumbers.AsReadOnly();

    public string? Remark { get; private set; }

    private GoodsReceiptLine()
    {
    }

    internal GoodsReceiptLine(
        Guid goodsReceiptId, Guid sourcePurchaseOrderLineId, Guid productId, Guid warehouseId, decimal quantity,
        string? lotNumber, string? batchNumber, IReadOnlyCollection<string>? serialNumbers, string? remark)
        : base(Guid.NewGuid())
    {
        if (warehouseId == Guid.Empty)
        {
            throw new DomainException("GOODS_RECEIPT_LINE_WAREHOUSE_REQUIRED", "Warehouse is required.");
        }

        if (quantity <= 0)
        {
            throw new DomainException("GOODS_RECEIPT_LINE_QUANTITY_INVALID", "Quantity must be greater than zero.");
        }

        GoodsReceiptId = goodsReceiptId;
        SourcePurchaseOrderLineId = sourcePurchaseOrderLineId;
        ProductId = productId;
        WarehouseId = warehouseId;
        Quantity = quantity;
        LotNumber = lotNumber;
        BatchNumber = batchNumber;
        Remark = remark;

        if (serialNumbers is not null)
        {
            _serialNumbers.AddRange(serialNumbers);
        }
    }
}
