using ERP.Modules.Inventory.Domain.Serials.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.Serials;

/// <summary>
/// Aggregate Root. Master-data/traceability record for one physical unit - mirrors Lot/Batch's own shape
/// (no owned child collection, no posting responsibility, identical five-state status lifecycle), plus two
/// independent optional references: LotId and BatchId ("Serial references Batch and/or Lot where
/// applicable"). Deliberately narrower than Lot/Batch - no Manufacturing/Expiration Date, no Supplier
/// identifier, since this feature's own Business Requirements name none of those for Serial. Never
/// references StockItem/InventoryTransaction directly - correlation with the Stock Ledger is by the
/// business key InventoryTransaction.SerialNumbers only, never a foreign key (see
/// docs/specifications/usecases/inventory/SerialNumberManagement.md's Architecture Notes).
/// </summary>
public sealed class Serial : CompanyOwnedAggregateRoot<Guid>
{
    public Guid ProductId { get; private set; }

    public string SerialNumber { get; private set; } = null!;

    public Guid? LotId { get; private set; }

    public Guid? BatchId { get; private set; }

    public SerialStatus Status { get; private set; }

    public string? Remark { get; private set; }

    private Serial()
    {
    }

    private Serial(
        Guid id, Guid tenantId, Guid companyId, Guid productId, string serialNumber, Guid? lotId, Guid? batchId,
        string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        ProductId = productId;
        SerialNumber = serialNumber;
        LotId = lotId;
        BatchId = batchId;
        Remark = remark;
        Status = SerialStatus.Active;
        MarkCreated(createdBy);
    }

    public static Serial Create(
        Guid tenantId, Guid companyId, Guid productId, string serialNumber, Guid? lotId, Guid? batchId, string? remark, Guid createdBy)
    {
        if (productId == Guid.Empty)
        {
            throw new DomainException("SERIAL_PRODUCT_REQUIRED", "Product is required.");
        }

        if (string.IsNullOrWhiteSpace(serialNumber))
        {
            throw new DomainException("SERIAL_NUMBER_REQUIRED", "Serial Number is required.");
        }

        var serial = new Serial(Guid.NewGuid(), tenantId, companyId, productId, serialNumber.Trim(), lotId, batchId, remark?.Trim(), createdBy);

        serial.RaiseDomainEvent(new SerialCreated(serial.Id, tenantId, companyId, productId, serial.SerialNumber));

        return serial;
    }

    /// <summary>Corrects master data captured at Create - including re-linking (or unlinking) LotId/
    /// BatchId independently of each other.</summary>
    public void UpdateDetails(Guid? lotId, Guid? batchId, string? remark, Guid actorId)
    {
        LotId = lotId;
        BatchId = batchId;
        Remark = remark?.Trim();
        MarkUpdated(actorId);
    }

    public void Quarantine(Guid actorId)
    {
        if (Status != SerialStatus.Active)
        {
            throw new BusinessRuleViolationException("SERIAL_INVALID_TRANSITION", "Only an Active Serial can be quarantined.");
        }

        Status = SerialStatus.Quarantined;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SerialQuarantined(Id));
    }

    public void Release(Guid actorId)
    {
        if (Status != SerialStatus.Quarantined)
        {
            throw new BusinessRuleViolationException("SERIAL_INVALID_TRANSITION", "Only a Quarantined Serial can be released.");
        }

        Status = SerialStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SerialReleased(Id));
    }

    public void Recall(Guid actorId)
    {
        if (Status is not (SerialStatus.Active or SerialStatus.Quarantined))
        {
            throw new BusinessRuleViolationException("SERIAL_INVALID_TRANSITION", "Only an Active or Quarantined Serial can be recalled.");
        }

        Status = SerialStatus.Recalled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SerialRecalled(Id, TenantId, ProductId, SerialNumber));
    }

    public void Expire(Guid actorId)
    {
        if (Status is not (SerialStatus.Active or SerialStatus.Quarantined))
        {
            throw new BusinessRuleViolationException("SERIAL_INVALID_TRANSITION", "Only an Active or Quarantined Serial can be expired.");
        }

        Status = SerialStatus.Expired;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SerialExpired(Id));
    }

    /// <summary>Terminal - a Serial's own record-keeping conclusion. Never deletes or archives
    /// InventoryTransaction rows referencing this SerialNumber.</summary>
    public void Close(Guid actorId)
    {
        if (Status is not (SerialStatus.Recalled or SerialStatus.Expired))
        {
            throw new BusinessRuleViolationException("SERIAL_INVALID_TRANSITION", "Only a Recalled or Expired Serial can be closed.");
        }

        Status = SerialStatus.Closed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SerialClosed(Id));
    }
}
