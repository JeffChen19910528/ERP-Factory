using ERP.Modules.Inventory.Domain.Costing.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.Costing;

/// <summary>
/// Aggregate Root. Records which Costing Method applies to a (CompanyId, ProductId, WarehouseId) - Fifo,
/// Average, or Standard - plus the snapshot from the last Cost Recalculation. The snapshot fields
/// (LastRecalculated*) are write-once-per-recalculation, set exclusively by ApplyRecalculationSnapshot,
/// called only by RecalculateCostCommandHandler - no other command mutates them, satisfying "Cost shall
/// never be manually modified" for every method's own actual computed value. StandardCost is the one field
/// a user may set directly (UpdateStandardCost) - a Standard Cost is by definition a manually-chosen target
/// cost, not a computed actual cost, which is exactly what distinguishes it from Fifo/Average (see
/// docs/specifications/usecases/inventory/InventoryCosting.md's Business Rule 1).
/// </summary>
public sealed class CostingPolicy : CompanyOwnedAggregateRoot<Guid>
{
    public Guid ProductId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public CostingMethod Method { get; private set; }

    public decimal? StandardCost { get; private set; }

    /// <summary>Optional - which currency this Product/Warehouse's cost is denominated in. Nullable and
    /// additive (Phase 5.8 Inventory Finance Readiness) so existing CostingPolicy rows/call sites remain
    /// valid without a currency; a future Finance module needs this to post a Journal Entry in the correct
    /// currency once it subscribes to InventoryValuePosted/InventoryCostAdjusted.</summary>
    public Guid? CurrencyId { get; private set; }

    public decimal LastRecalculatedOnHandQuantity { get; private set; }

    public decimal LastRecalculatedAverageCost { get; private set; }

    public decimal LastRecalculatedTotalValue { get; private set; }

    public DateTimeOffset? LastRecalculatedAt { get; private set; }

    private CostingPolicy()
    {
    }

    private CostingPolicy(
        Guid id, Guid tenantId, Guid companyId, Guid productId, Guid warehouseId, CostingMethod method,
        decimal? standardCost, Guid? currencyId, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        ProductId = productId;
        WarehouseId = warehouseId;
        Method = method;
        StandardCost = standardCost;
        CurrencyId = currencyId;
        MarkCreated(createdBy);
    }

    public static CostingPolicy Create(
        Guid tenantId, Guid companyId, Guid productId, Guid warehouseId, CostingMethod method, decimal? standardCost,
        Guid createdBy, Guid? currencyId = null)
    {
        if (productId == Guid.Empty)
        {
            throw new DomainException("COSTING_POLICY_PRODUCT_REQUIRED", "Product is required.");
        }

        if (warehouseId == Guid.Empty)
        {
            throw new DomainException("COSTING_POLICY_WAREHOUSE_REQUIRED", "Warehouse is required.");
        }

        if (method == CostingMethod.Standard && standardCost is null)
        {
            throw new DomainException("COSTING_POLICY_STANDARD_COST_REQUIRED", "Standard Cost is required when the Costing Method is Standard.");
        }

        var policy = new CostingPolicy(Guid.NewGuid(), tenantId, companyId, productId, warehouseId, method, standardCost, currencyId, createdBy);

        policy.RaiseDomainEvent(new CostingPolicyCreated(policy.Id, tenantId, companyId, productId, warehouseId));

        return policy;
    }

    /// <summary>Switching method never retroactively recomputes anything by itself - a Recalculate call is
    /// required afterward (explicit, not implicit).</summary>
    public void ChangeMethod(CostingMethod newMethod, decimal? standardCost, Guid actorId)
    {
        if (newMethod == CostingMethod.Standard && standardCost is null)
        {
            throw new DomainException("COSTING_POLICY_STANDARD_COST_REQUIRED", "Standard Cost is required when the Costing Method is Standard.");
        }

        Method = newMethod;
        StandardCost = newMethod == CostingMethod.Standard ? standardCost : null;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CostingPolicyMethodChanged(Id));
    }

    /// <summary>Only valid when Method = Standard - the one manually-settable cost value (Business Rule
    /// 1).</summary>
    public void UpdateStandardCost(decimal standardCost, Guid actorId)
    {
        if (Method != CostingMethod.Standard)
        {
            throw new BusinessRuleViolationException("COSTING_POLICY_NOT_STANDARD_METHOD", "Standard Cost can only be updated when the Costing Method is Standard.");
        }

        if (standardCost < 0)
        {
            throw new DomainException("COSTING_POLICY_STANDARD_COST_INVALID", "Standard Cost cannot be negative.");
        }

        StandardCost = standardCost;
        MarkUpdated(actorId);
    }

    /// <summary>Called only by RecalculateCostCommandHandler, after it has replayed InventoryTransaction
    /// history via CostRecalculationService - the only write path for these fields, for any method (see
    /// docs/specifications/usecases/inventory/InventoryCosting.md's "Cost Recalculation" rule).</summary>
    public void ApplyRecalculationSnapshot(decimal onHandQuantity, decimal averageCost, decimal totalValue, DateTimeOffset recalculatedAt, Guid actorId)
    {
        LastRecalculatedOnHandQuantity = onHandQuantity;
        LastRecalculatedAverageCost = averageCost;
        LastRecalculatedTotalValue = totalValue;
        LastRecalculatedAt = recalculatedAt;
        MarkUpdated(actorId);
        RaiseDomainEvent(new InventoryValuePosted(
            Id, TenantId, CompanyId, ProductId, WarehouseId, Method, onHandQuantity, averageCost, totalValue, CurrencyId, recalculatedAt));
    }
}
