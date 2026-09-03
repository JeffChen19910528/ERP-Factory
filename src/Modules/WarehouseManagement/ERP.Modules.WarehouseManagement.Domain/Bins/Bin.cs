using ERP.Modules.WarehouseManagement.Domain.Bins.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.WarehouseManagement.Domain.Bins;

/// <summary>
/// Aggregate Root. A physical storage location inside a Warehouse, identified by a four-level location
/// path (Zone/Aisle/Rack/Shelf) plus its own Code (see
/// docs/specifications/usecases/warehouse/BinLocationManagement.md, Business Rule 1). Zone/Aisle/Rack/Shelf
/// are deliberately NOT separate aggregates - none of them need an independent lifecycle/status/capacity of
/// their own this sprint, so they are structured, independently-indexed string fields on Bin instead of
/// four extra tables.
///
/// Bin never owns inventory quantities (hard architecture constraint) - it has no on-hand/reserved/
/// available-quantity field of any kind. Inventory's Stock Ledger remains the sole source of truth for
/// quantities; this module does not reference Inventory at all this sprint (see the spec's "Integration
/// Points" - Foundation-first, mirroring Attachment Foundation/Inventory Stock Ledger Foundation).
/// </summary>
public sealed class Bin : CompanyOwnedAggregateRoot<Guid>
{
    public Guid WarehouseId { get; private set; }

    public string Code { get; private set; } = null!;

    public string ZoneCode { get; private set; } = null!;

    public string AisleCode { get; private set; } = null!;

    public string RackCode { get; private set; } = null!;

    public string ShelfCode { get; private set; } = null!;

    public BinType BinType { get; private set; }

    public BinStatus Status { get; private set; }

    public decimal? CapacityMaxQuantity { get; private set; }

    public string? CapacityUnitOfMeasure { get; private set; }

    public string? Remark { get; private set; }

    /// <summary>Status-derived only (Business Rule 6) - a quantity-aware Availability cannot be built
    /// truthfully until Inventory references Bin, which this sprint does not add.</summary>
    public bool IsAvailable => Status == BinStatus.Active;

    private Bin()
    {
    }

    private Bin(
        Guid id, Guid tenantId, Guid companyId, Guid warehouseId, string code, string zoneCode, string aisleCode,
        string rackCode, string shelfCode, BinType binType, decimal? capacityMaxQuantity, string? capacityUnitOfMeasure,
        string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        WarehouseId = warehouseId;
        Code = code;
        ZoneCode = zoneCode;
        AisleCode = aisleCode;
        RackCode = rackCode;
        ShelfCode = shelfCode;
        BinType = binType;
        Status = BinStatus.Active;
        CapacityMaxQuantity = capacityMaxQuantity;
        CapacityUnitOfMeasure = capacityUnitOfMeasure;
        Remark = remark;
        MarkCreated(createdBy);
    }

    public static Bin Create(
        Guid tenantId, Guid companyId, Guid warehouseId, string code, string zoneCode, string aisleCode, string rackCode,
        string shelfCode, BinType binType, decimal? capacityMaxQuantity, string? capacityUnitOfMeasure, string? remark,
        Guid createdBy)
    {
        if (warehouseId == Guid.Empty)
        {
            throw new DomainException("BIN_WAREHOUSE_REQUIRED", "A Warehouse is required.");
        }

        RequireField(code, "BIN_CODE_REQUIRED", "Bin Code is required.");
        RequireField(zoneCode, "BIN_ZONE_CODE_REQUIRED", "Zone Code is required.");
        RequireField(aisleCode, "BIN_AISLE_CODE_REQUIRED", "Aisle Code is required.");
        RequireField(rackCode, "BIN_RACK_CODE_REQUIRED", "Rack Code is required.");
        RequireField(shelfCode, "BIN_SHELF_CODE_REQUIRED", "Shelf Code is required.");

        if (capacityMaxQuantity is <= 0)
        {
            throw new DomainException("BIN_CAPACITY_MUST_BE_POSITIVE", "Bin Capacity, if set, must be strictly positive.");
        }

        var bin = new Bin(
            Guid.NewGuid(), tenantId, companyId, warehouseId, code.Trim().ToUpperInvariant(), zoneCode.Trim().ToUpperInvariant(),
            aisleCode.Trim().ToUpperInvariant(), rackCode.Trim().ToUpperInvariant(), shelfCode.Trim().ToUpperInvariant(), binType,
            capacityMaxQuantity, capacityUnitOfMeasure?.Trim(), remark?.Trim(), createdBy);

        bin.RaiseDomainEvent(new BinCreated(bin.Id, tenantId, companyId, warehouseId, bin.Code));

        return bin;
    }

    /// <summary>Type/Capacity/Remark only - WarehouseId, Code, and the Zone/Aisle/Rack/Shelf location path
    /// are immutable after Create (Constraints section - a relocation is Delete-then-Create).</summary>
    public void Update(BinType binType, decimal? capacityMaxQuantity, string? capacityUnitOfMeasure, string? remark, Guid actorId)
    {
        if (capacityMaxQuantity is <= 0)
        {
            throw new DomainException("BIN_CAPACITY_MUST_BE_POSITIVE", "Bin Capacity, if set, must be strictly positive.");
        }

        BinType = binType;
        CapacityMaxQuantity = capacityMaxQuantity;
        CapacityUnitOfMeasure = capacityUnitOfMeasure?.Trim();
        Remark = remark?.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new BinUpdated(Id));
    }

    public void Activate(Guid actorId) => ChangeStatus(BinStatus.Active, actorId);

    public void Block(Guid actorId) => ChangeStatus(BinStatus.Blocked, actorId);

    public void SetUnderMaintenance(Guid actorId) => ChangeStatus(BinStatus.Maintenance, actorId);

    public void MarkFull(Guid actorId) => ChangeStatus(BinStatus.Full, actorId);

    public void Deactivate(Guid actorId) => ChangeStatus(BinStatus.Inactive, actorId);

    private void ChangeStatus(BinStatus newStatus, Guid actorId)
    {
        if (Status == newStatus)
        {
            return;
        }

        var previousStatus = Status;
        Status = newStatus;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BinStatusChanged(Id, previousStatus, newStatus));
    }

    /// <summary>Blocked unless already Inactive (Business Rule 9) - a structural guard only. Once a future
    /// sprint wires Inventory/Purchase to reference BinId, that sprint must add its own cross-module
    /// "still referenced" check before Delete; this sprint cannot add that check because no such reference
    /// exists yet.</summary>
    public void Delete(Guid actorId)
    {
        if (Status != BinStatus.Inactive)
        {
            throw new BusinessRuleViolationException("BIN_MUST_BE_INACTIVE_TO_DELETE", "A Bin must be Inactive before it can be deleted.");
        }

        MarkDeleted(actorId);
        RaiseDomainEvent(new BinDeleted(Id));
    }

    private static void RequireField(string value, string errorCode, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(errorCode, message);
        }
    }
}
