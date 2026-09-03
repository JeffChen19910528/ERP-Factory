using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.StockAdjustments;

/// <summary>Create-time input for one Stock Adjustment line.</summary>
public sealed record StockAdjustmentLineInput(
    Guid ProductId, Guid WarehouseId, string? LotNumber, string? BatchNumber, StockAdjustmentDirection Direction,
    decimal Quantity, string? Remark);

/// <summary>
/// Child entity. One requested correction to a Product's on-hand quantity at a Warehouse/Lot. Populated
/// only at Create time - never mutated afterward, matching every prior owned-line entity's own "only ever
/// added at Create" precedent (PurchaseReturnLine, CycleCountTask's own SystemQuantity/ProductId/Lot
/// fields). Never touches StockItem itself - the actual posting is orchestrated by the Application layer's
/// CompleteStockAdjustmentCommandHandler via IInventoryPostingService.PostAdjustmentAsync.
/// </summary>
public sealed class StockAdjustmentLine : Entity<Guid>
{
    public Guid StockAdjustmentId { get; private set; }

    public Guid ProductId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public string? LotNumber { get; private set; }

    public string? BatchNumber { get; private set; }

    public StockAdjustmentDirection Direction { get; private set; }

    public decimal Quantity { get; private set; }

    public string? Remark { get; private set; }

    private StockAdjustmentLine()
    {
    }

    internal StockAdjustmentLine(
        Guid stockAdjustmentId, Guid productId, Guid warehouseId, string? lotNumber, string? batchNumber,
        StockAdjustmentDirection direction, decimal quantity, string? remark)
        : base(Guid.NewGuid())
    {
        if (productId == Guid.Empty)
        {
            throw new DomainException("STOCK_ADJUSTMENT_LINE_PRODUCT_REQUIRED", "Product is required.");
        }

        if (warehouseId == Guid.Empty)
        {
            throw new DomainException("STOCK_ADJUSTMENT_LINE_WAREHOUSE_REQUIRED", "Warehouse is required.");
        }

        if (quantity <= 0)
        {
            throw new DomainException("STOCK_ADJUSTMENT_LINE_QUANTITY_INVALID", "Quantity must be greater than zero.");
        }

        StockAdjustmentId = stockAdjustmentId;
        ProductId = productId;
        WarehouseId = warehouseId;
        LotNumber = lotNumber;
        BatchNumber = batchNumber;
        Direction = direction;
        Quantity = quantity;
        Remark = remark;
    }
}
