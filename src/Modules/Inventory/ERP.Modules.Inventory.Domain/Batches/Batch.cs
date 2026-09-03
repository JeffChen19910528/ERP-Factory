using ERP.Modules.Inventory.Domain.Batches.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.Batches;

/// <summary>
/// Aggregate Root. Master-data/traceability record for a Batch - mirrors Lot's own shape exactly (no owned
/// child collection, no posting responsibility, identical five-state status lifecycle), plus one addition:
/// an optional LotId reference to the Lot this Batch belongs to ("Batch references Lot where applicable").
/// Deliberately never references StockItem/InventoryTransaction - correlation with the Stock Ledger is by
/// the natural key (CompanyId, ProductId, BatchNumber) only, never a foreign key (see
/// docs/specifications/usecases/inventory/BatchManagement.md's Architecture Notes for the full rationale,
/// and its "Two different kinds of reference to Lot/Batch" section distinguishing this from the LotId
/// reference, which IS a genuine FK between two Inventory-owned master-data aggregates).
/// </summary>
public sealed class Batch : CompanyOwnedAggregateRoot<Guid>
{
    public Guid ProductId { get; private set; }

    public string BatchNumber { get; private set; } = null!;

    public Guid? LotId { get; private set; }

    public DateOnly? ManufacturingDate { get; private set; }

    public DateOnly? ExpirationDate { get; private set; }

    public string? SupplierBatchNumber { get; private set; }

    public BatchStatus Status { get; private set; }

    public string? Remark { get; private set; }

    private Batch()
    {
    }

    private Batch(
        Guid id, Guid tenantId, Guid companyId, Guid productId, string batchNumber, Guid? lotId,
        DateOnly? manufacturingDate, DateOnly? expirationDate, string? supplierBatchNumber, string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        ProductId = productId;
        BatchNumber = batchNumber;
        LotId = lotId;
        ManufacturingDate = manufacturingDate;
        ExpirationDate = expirationDate;
        SupplierBatchNumber = supplierBatchNumber;
        Remark = remark;
        Status = BatchStatus.Active;
        MarkCreated(createdBy);
    }

    public static Batch Create(
        Guid tenantId, Guid companyId, Guid productId, string batchNumber, Guid? lotId, DateOnly? manufacturingDate,
        DateOnly? expirationDate, string? supplierBatchNumber, string? remark, Guid createdBy)
    {
        if (productId == Guid.Empty)
        {
            throw new DomainException("BATCH_PRODUCT_REQUIRED", "Product is required.");
        }

        if (string.IsNullOrWhiteSpace(batchNumber))
        {
            throw new DomainException("BATCH_NUMBER_REQUIRED", "Batch Number is required.");
        }

        var batch = new Batch(
            Guid.NewGuid(), tenantId, companyId, productId, batchNumber.Trim(), lotId, manufacturingDate, expirationDate,
            supplierBatchNumber?.Trim(), remark?.Trim(), createdBy);

        batch.RaiseDomainEvent(new BatchCreated(batch.Id, tenantId, companyId, productId, batch.BatchNumber));

        return batch;
    }

    /// <summary>Corrects master data captured at Create - including re-linking (or unlinking) LotId, since
    /// which Lot a Batch belongs to may not be known until after receipt.</summary>
    public void UpdateDetails(
        Guid? lotId, DateOnly? manufacturingDate, DateOnly? expirationDate, string? supplierBatchNumber, string? remark, Guid actorId)
    {
        LotId = lotId;
        ManufacturingDate = manufacturingDate;
        ExpirationDate = expirationDate;
        SupplierBatchNumber = supplierBatchNumber?.Trim();
        Remark = remark?.Trim();
        MarkUpdated(actorId);
    }

    public void Quarantine(Guid actorId)
    {
        if (Status != BatchStatus.Active)
        {
            throw new BusinessRuleViolationException("BATCH_INVALID_TRANSITION", "Only an Active Batch can be quarantined.");
        }

        Status = BatchStatus.Quarantined;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BatchQuarantined(Id));
    }

    public void Release(Guid actorId)
    {
        if (Status != BatchStatus.Quarantined)
        {
            throw new BusinessRuleViolationException("BATCH_INVALID_TRANSITION", "Only a Quarantined Batch can be released.");
        }

        Status = BatchStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BatchReleased(Id));
    }

    public void Recall(Guid actorId)
    {
        if (Status is not (BatchStatus.Active or BatchStatus.Quarantined))
        {
            throw new BusinessRuleViolationException("BATCH_INVALID_TRANSITION", "Only an Active or Quarantined Batch can be recalled.");
        }

        Status = BatchStatus.Recalled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BatchRecalled(Id, TenantId, ProductId, BatchNumber));
    }

    public void Expire(Guid actorId)
    {
        if (Status is not (BatchStatus.Active or BatchStatus.Quarantined))
        {
            throw new BusinessRuleViolationException("BATCH_INVALID_TRANSITION", "Only an Active or Quarantined Batch can be expired.");
        }

        Status = BatchStatus.Expired;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BatchExpired(Id));
    }

    /// <summary>Terminal - a Batch's own record-keeping conclusion. Never deletes or archives
    /// StockItem/InventoryTransaction rows sharing this BatchNumber.</summary>
    public void Close(Guid actorId)
    {
        if (Status is not (BatchStatus.Recalled or BatchStatus.Expired))
        {
            throw new BusinessRuleViolationException("BATCH_INVALID_TRANSITION", "Only a Recalled or Expired Batch can be closed.");
        }

        Status = BatchStatus.Closed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BatchClosed(Id));
    }
}
