using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.Costing;

/// <summary>
/// Aggregate Root. One FIFO cost layer - created from a Direction.In InventoryTransaction (Receipt, or an
/// Adjustment that discovers new stock), consumed (RemainingQuantity decremented) by later Direction.Out
/// transactions, oldest layer first. Only ever created or consumed by RecalculateCostCommandHandler's own
/// replay (via CostRecalculationService) - no other command touches a CostLayer, and existing layers for a
/// Product/Warehouse are entirely replaced on every recalculation, which is what makes the result
/// reproducible rather than incrementally drifting (see
/// docs/specifications/usecases/inventory/InventoryCosting.md's "Cost Layer" rule).
/// </summary>
public sealed class CostLayer : CompanyOwnedAggregateRoot<Guid>
{
    public Guid ProductId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public string? LotNumber { get; private set; }

    public decimal Quantity { get; private set; }

    public decimal RemainingQuantity { get; private set; }

    public decimal UnitCost { get; private set; }

    /// <summary>Optional - the currency UnitCost is denominated in. Nullable and additive (Phase 5.8
    /// Inventory Finance Readiness); populated from the owning CostingPolicy's own CurrencyId at
    /// recalculation time.</summary>
    public Guid? CurrencyId { get; private set; }

    public DateOnly ReceivedDate { get; private set; }

    public string ReferenceType { get; private set; } = null!;

    public Guid ReferenceId { get; private set; }

    private CostLayer()
    {
    }

    private CostLayer(
        Guid id, Guid tenantId, Guid companyId, Guid productId, Guid warehouseId, string? lotNumber, decimal quantity,
        decimal unitCost, DateOnly receivedDate, string referenceType, Guid referenceId, Guid createdBy, Guid? currencyId)
        : base(id, tenantId, companyId)
    {
        ProductId = productId;
        WarehouseId = warehouseId;
        LotNumber = lotNumber;
        Quantity = quantity;
        RemainingQuantity = quantity;
        UnitCost = unitCost;
        CurrencyId = currencyId;
        ReceivedDate = receivedDate;
        ReferenceType = referenceType;
        ReferenceId = referenceId;
        MarkCreated(createdBy);
    }

    public static CostLayer Create(
        Guid tenantId, Guid companyId, Guid productId, Guid warehouseId, string? lotNumber, decimal quantity,
        decimal unitCost, DateOnly receivedDate, string referenceType, Guid referenceId, Guid createdBy, Guid? currencyId = null)
    {
        if (quantity <= 0)
        {
            throw new DomainException("COST_LAYER_QUANTITY_INVALID", "Cost Layer quantity must be greater than zero.");
        }

        if (unitCost < 0)
        {
            throw new DomainException("COST_LAYER_UNIT_COST_INVALID", "Cost Layer unit cost cannot be negative.");
        }

        return new CostLayer(Guid.NewGuid(), tenantId, companyId, productId, warehouseId, lotNumber, quantity, unitCost, receivedDate, referenceType, referenceId, createdBy, currencyId);
    }

    /// <summary>Decrements RemainingQuantity - called by CostRecalculationService's own FIFO consumption
    /// loop, never by any other caller.</summary>
    public void Consume(decimal quantity, Guid actorId)
    {
        if (quantity <= 0)
        {
            throw new DomainException("COST_LAYER_CONSUME_QUANTITY_INVALID", "Consumed quantity must be greater than zero.");
        }

        if (quantity > RemainingQuantity)
        {
            throw new BusinessRuleViolationException(
                "COST_LAYER_INSUFFICIENT_REMAINING", $"Only {RemainingQuantity} remains in this Cost Layer; {quantity} was requested.");
        }

        RemainingQuantity -= quantity;
        MarkUpdated(actorId);
    }
}
