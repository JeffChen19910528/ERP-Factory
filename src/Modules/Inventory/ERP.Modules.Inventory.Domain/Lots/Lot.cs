using ERP.Modules.Inventory.Domain.Lots.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.Lots;

/// <summary>
/// Aggregate Root. Master-data/traceability record for a Lot - "Lot (as a first-class aggregate, not a
/// string)" per PROGRESS.md's Phase 5 checklist. Deliberately has no owned child collection (a Lot has no
/// lines) and deliberately never references StockItem/InventoryTransaction - correlation with the Stock
/// Ledger is by the natural key (CompanyId, ProductId, LotNumber) only, never a foreign key (see
/// docs/specifications/usecases/inventory/LotManagement.md's Architecture Notes for the full rationale).
/// Status transitions here never touch Inventory - "Lot lifecycle is independent from Inventory
/// Transactions" holds structurally, the same way CycleCountPlan/StockAdjustment/StockTransfer never touch
/// StockItem directly, except here there is no Complete()/posting step at all, since this aggregate has no
/// posting responsibility of its own.
/// </summary>
public sealed class Lot : CompanyOwnedAggregateRoot<Guid>
{
    public Guid ProductId { get; private set; }

    public string LotNumber { get; private set; } = null!;

    public DateOnly? ManufacturingDate { get; private set; }

    public DateOnly? ExpirationDate { get; private set; }

    public string? SupplierLotNumber { get; private set; }

    public LotStatus Status { get; private set; }

    public string? Remark { get; private set; }

    private Lot()
    {
    }

    private Lot(
        Guid id, Guid tenantId, Guid companyId, Guid productId, string lotNumber, DateOnly? manufacturingDate,
        DateOnly? expirationDate, string? supplierLotNumber, string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        ProductId = productId;
        LotNumber = lotNumber;
        ManufacturingDate = manufacturingDate;
        ExpirationDate = expirationDate;
        SupplierLotNumber = supplierLotNumber;
        Remark = remark;
        Status = LotStatus.Active;
        MarkCreated(createdBy);
    }

    public static Lot Create(
        Guid tenantId, Guid companyId, Guid productId, string lotNumber, DateOnly? manufacturingDate,
        DateOnly? expirationDate, string? supplierLotNumber, string? remark, Guid createdBy)
    {
        if (productId == Guid.Empty)
        {
            throw new DomainException("LOT_PRODUCT_REQUIRED", "Product is required.");
        }

        if (string.IsNullOrWhiteSpace(lotNumber))
        {
            throw new DomainException("LOT_NUMBER_REQUIRED", "Lot Number is required.");
        }

        var lot = new Lot(
            Guid.NewGuid(), tenantId, companyId, productId, lotNumber.Trim(), manufacturingDate, expirationDate,
            supplierLotNumber?.Trim(), remark?.Trim(), createdBy);

        lot.RaiseDomainEvent(new LotCreated(lot.Id, tenantId, companyId, productId, lot.LotNumber));

        return lot;
    }

    /// <summary>Corrects master data captured at Create - a Lot's Expiration Date is often not known until
    /// the physical label is inspected, later than the Goods Receipt that first introduced its LotNumber to
    /// the ledger.</summary>
    public void UpdateDetails(DateOnly? manufacturingDate, DateOnly? expirationDate, string? supplierLotNumber, string? remark, Guid actorId)
    {
        ManufacturingDate = manufacturingDate;
        ExpirationDate = expirationDate;
        SupplierLotNumber = supplierLotNumber?.Trim();
        Remark = remark?.Trim();
        MarkUpdated(actorId);
    }

    public void Quarantine(Guid actorId)
    {
        if (Status != LotStatus.Active)
        {
            throw new BusinessRuleViolationException("LOT_INVALID_TRANSITION", "Only an Active Lot can be quarantined.");
        }

        Status = LotStatus.Quarantined;
        MarkUpdated(actorId);
        RaiseDomainEvent(new LotQuarantined(Id));
    }

    public void Release(Guid actorId)
    {
        if (Status != LotStatus.Quarantined)
        {
            throw new BusinessRuleViolationException("LOT_INVALID_TRANSITION", "Only a Quarantined Lot can be released.");
        }

        Status = LotStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new LotReleased(Id));
    }

    public void Recall(Guid actorId)
    {
        if (Status is not (LotStatus.Active or LotStatus.Quarantined))
        {
            throw new BusinessRuleViolationException("LOT_INVALID_TRANSITION", "Only an Active or Quarantined Lot can be recalled.");
        }

        Status = LotStatus.Recalled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new LotRecalled(Id, TenantId, ProductId, LotNumber));
    }

    public void Expire(Guid actorId)
    {
        if (Status is not (LotStatus.Active or LotStatus.Quarantined))
        {
            throw new BusinessRuleViolationException("LOT_INVALID_TRANSITION", "Only an Active or Quarantined Lot can be expired.");
        }

        Status = LotStatus.Expired;
        MarkUpdated(actorId);
        RaiseDomainEvent(new LotExpired(Id));
    }

    /// <summary>Terminal - a Lot's own record-keeping conclusion. Never deletes or archives
    /// StockItem/InventoryTransaction rows sharing this LotNumber (this platform never hard-deletes
    /// business data).</summary>
    public void Close(Guid actorId)
    {
        if (Status is not (LotStatus.Recalled or LotStatus.Expired))
        {
            throw new BusinessRuleViolationException("LOT_INVALID_TRANSITION", "Only a Recalled or Expired Lot can be closed.");
        }

        Status = LotStatus.Closed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new LotClosed(Id));
    }
}
