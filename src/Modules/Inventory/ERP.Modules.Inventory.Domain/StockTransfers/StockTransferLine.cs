using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.StockTransfers;

/// <summary>Create-time input for one Stock Transfer line.</summary>
public sealed record StockTransferLineInput(
    Guid ProductId, string? LotNumber, string? BatchNumber, string? SourceZoneCode, string? DestinationZoneCode,
    decimal Quantity, string? Remark);

/// <summary>
/// Child entity. One requested movement of a Product/Lot from the header's SourceWarehouseId to its
/// DestinationWarehouseId. Populated only at Create time - never mutated afterward, matching every prior
/// owned-line entity's own "only ever added at Create" precedent. Never touches StockItem itself - the
/// actual posting (one Issue + one Receipt) is orchestrated by the Application layer's
/// CompleteStockTransferCommandHandler via IInventoryPostingService.
/// </summary>
public sealed class StockTransferLine : Entity<Guid>
{
    public Guid StockTransferId { get; private set; }

    public Guid ProductId { get; private set; }

    public string? LotNumber { get; private set; }

    public string? BatchNumber { get; private set; }

    /// <summary>Optional, purely descriptive - see docs/specifications/usecases/inventory/StockTransfer.md's
    /// "Bin to Bin transfer (if bins are enabled)" rule. Never validated against WarehouseZone, never
    /// affects StockItem, which remains Warehouse-scoped only.</summary>
    public string? SourceZoneCode { get; private set; }

    public string? DestinationZoneCode { get; private set; }

    public decimal Quantity { get; private set; }

    public string? Remark { get; private set; }

    private StockTransferLine()
    {
    }

    internal StockTransferLine(
        Guid stockTransferId, Guid productId, string? lotNumber, string? batchNumber, string? sourceZoneCode,
        string? destinationZoneCode, decimal quantity, string? remark)
        : base(Guid.NewGuid())
    {
        if (productId == Guid.Empty)
        {
            throw new DomainException("STOCK_TRANSFER_LINE_PRODUCT_REQUIRED", "Product is required.");
        }

        if (quantity <= 0)
        {
            throw new DomainException("STOCK_TRANSFER_LINE_QUANTITY_INVALID", "Quantity must be greater than zero.");
        }

        StockTransferId = stockTransferId;
        ProductId = productId;
        LotNumber = lotNumber;
        BatchNumber = batchNumber;
        SourceZoneCode = sourceZoneCode;
        DestinationZoneCode = destinationZoneCode;
        Quantity = quantity;
        Remark = remark;
    }
}
