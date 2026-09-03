using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Purchase.Domain.PurchaseOrders;

/// <summary>
/// Child entity. Line pricing follows the platform's existing fixed order (Price -> Discount -> Tax ->
/// Total, mirroring SupplierQuotationLine), Tax omitted from LineTotal itself - TaxProfileId is a frozen
/// reference resolved to an actual rate only at read time, never baked into this stored value. Populated
/// only at Create time (or Revision replay) - never mutated afterward, matching SupplierQuotationLine's own
/// "only ever added at Create" precedent. `ReceivedQuantity` is reserved schema for a future Goods Receipt
/// feature - no command in this pass ever changes it away from its default of zero.
/// </summary>
public sealed class PurchaseOrderLine : Entity<Guid>
{
    public Guid PurchaseOrderId { get; private set; }

    /// <summary>Null on a Manual Purchase Order's lines - only set when this line was derived from an
    /// Accepted Supplier Quotation's own line, and is the join key GetOutstandingQuantityAsync sums
    /// against.</summary>
    public Guid? SourceSupplierQuotationLineId { get; private set; }

    public Guid ProductId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public decimal Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public decimal DiscountPercentage { get; private set; }

    public Guid? TaxProfileId { get; private set; }

    public decimal LineTotal { get; private set; }

    public decimal ReceivedQuantity { get; private set; }

    private PurchaseOrderLine()
    {
    }

    internal PurchaseOrderLine(
        Guid purchaseOrderId, Guid? sourceSupplierQuotationLineId, Guid productId, Guid warehouseId, decimal quantity,
        decimal unitPrice, decimal discountPercentage, Guid? taxProfileId)
        : base(Guid.NewGuid())
    {
        if (warehouseId == Guid.Empty)
        {
            throw new DomainException("PURCHASE_ORDER_LINE_WAREHOUSE_REQUIRED", "Warehouse is required.");
        }

        if (quantity <= 0)
        {
            throw new DomainException("PURCHASE_ORDER_LINE_QUANTITY_INVALID", "Quantity must be greater than zero.");
        }

        if (unitPrice < 0)
        {
            throw new DomainException("PURCHASE_ORDER_LINE_PRICE_INVALID", "Unit price cannot be negative.");
        }

        if (discountPercentage is < 0 or > 100)
        {
            throw new DomainException("PURCHASE_ORDER_LINE_DISCOUNT_INVALID", "Discount must be between 0 and 100.");
        }

        PurchaseOrderId = purchaseOrderId;
        SourceSupplierQuotationLineId = sourceSupplierQuotationLineId;
        ProductId = productId;
        WarehouseId = warehouseId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        DiscountPercentage = discountPercentage;
        TaxProfileId = taxProfileId;
        LineTotal = Quantity * UnitPrice * (1 - DiscountPercentage / 100m);
        ReceivedQuantity = 0;
    }

    /// <summary>Method, not a property, so EF Core never attempts to map it as a column - a computed,
    /// never-persisted view for the future Goods Receipt feature to read.</summary>
    public decimal GetOutstandingQuantity() => Quantity - ReceivedQuantity;
}
