using ERP.Modules.Inventory.Domain.Costing.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.Costing;

/// <summary>
/// Aggregate Root. An immutable, append-only record of a manual monetary correction to inventory value for a
/// Product/Warehouse - the one deliberate escape hatch the business needs (e.g. a write-down after a
/// physical damage discovery) that is NOT expressed by replaying InventoryTransaction history. Unlike
/// Lot/Batch/Serial, a CostAdjustment has no status lifecycle (no Close/Cancel) - it is simply a fact, once
/// created it is never edited or deleted (see docs/specifications/usecases/inventory/InventoryCosting.md's
/// Business Rule 8 and Constraints section).
/// </summary>
public sealed class CostAdjustment : CompanyOwnedAggregateRoot<Guid>
{
    public Guid ProductId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public decimal Amount { get; private set; }

    /// <summary>Optional - the currency Amount is denominated in. Nullable and additive (Phase 5.8 Inventory
    /// Finance Readiness) so existing rows/call sites remain valid without a currency.</summary>
    public Guid? CurrencyId { get; private set; }

    public string Reason { get; private set; } = null!;

    public DateTimeOffset AdjustedAt { get; private set; }

    private CostAdjustment()
    {
    }

    private CostAdjustment(
        Guid id, Guid tenantId, Guid companyId, Guid productId, Guid warehouseId, decimal amount, string reason,
        DateTimeOffset adjustedAt, Guid createdBy, Guid? currencyId)
        : base(id, tenantId, companyId)
    {
        ProductId = productId;
        WarehouseId = warehouseId;
        Amount = amount;
        CurrencyId = currencyId;
        Reason = reason;
        AdjustedAt = adjustedAt;
        MarkCreated(createdBy);
    }

    public static CostAdjustment Create(
        Guid tenantId, Guid companyId, Guid productId, Guid warehouseId, decimal amount, string reason,
        DateTimeOffset adjustedAt, Guid createdBy, Guid? currencyId = null)
    {
        if (productId == Guid.Empty)
        {
            throw new DomainException("COST_ADJUSTMENT_PRODUCT_REQUIRED", "Product is required.");
        }

        if (warehouseId == Guid.Empty)
        {
            throw new DomainException("COST_ADJUSTMENT_WAREHOUSE_REQUIRED", "Warehouse is required.");
        }

        if (amount == 0)
        {
            throw new DomainException("COST_ADJUSTMENT_AMOUNT_REQUIRED", "Cost Adjustment amount cannot be zero.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("COST_ADJUSTMENT_REASON_REQUIRED", "A reason is required for a Cost Adjustment.");
        }

        var adjustment = new CostAdjustment(Guid.NewGuid(), tenantId, companyId, productId, warehouseId, amount, reason, adjustedAt, createdBy, currencyId);

        adjustment.RaiseDomainEvent(new InventoryCostAdjusted(adjustment.Id, tenantId, companyId, productId, warehouseId, amount, currencyId, reason, adjustedAt));

        return adjustment;
    }
}
