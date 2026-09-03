using ERP.Modules.Warehouse.Domain.Warehouses.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Warehouse.Domain.Warehouses;

/// <summary>
/// Aggregate Root. Follows the Customer module's reference architecture (see Customer/README.md).
/// </summary>
public sealed class Warehouse : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<WarehouseZone> _zones = [];

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public WarehouseType Type { get; private set; }

    public WarehouseStatus Status { get; private set; }

    public bool IsDefault { get; private set; }

    public string? Line1 { get; private set; }

    public string? City { get; private set; }

    public string? PostalCode { get; private set; }

    public string? CountryCode { get; private set; }

    public IReadOnlyCollection<WarehouseZone> Zones => _zones.AsReadOnly();

    private Warehouse()
    {
    }

    private Warehouse(Guid id, Guid tenantId, Guid companyId, string code, string name, WarehouseType type, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        Name = name;
        Type = type;
        Status = WarehouseStatus.Draft;
        IsDefault = false;
        MarkCreated(createdBy);
    }

    public static Warehouse Create(Guid tenantId, Guid companyId, string code, string name, WarehouseType type, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("WAREHOUSE_CODE_REQUIRED", "Warehouse code is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("WAREHOUSE_NAME_REQUIRED", "Warehouse name is required.");
        }

        var warehouse = new Warehouse(Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), name.Trim(), type, createdBy);
        warehouse.RaiseDomainEvent(new WarehouseCreated(warehouse.Id, warehouse.TenantId, warehouse.CompanyId, warehouse.Code, warehouse.Name));
        return warehouse;
    }

    public void Update(string name, string? line1, string? city, string? postalCode, string? countryCode, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("WAREHOUSE_NAME_REQUIRED", "Warehouse name is required.");
        }

        Name = name.Trim();
        Line1 = line1?.Trim();
        City = city?.Trim();
        PostalCode = postalCode?.Trim();
        CountryCode = countryCode?.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new WarehouseUpdated(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status is not (WarehouseStatus.Draft or WarehouseStatus.Inactive))
        {
            throw new BusinessRuleViolationException("WAREHOUSE_INVALID_TRANSITION", "Only a Draft or Inactive warehouse can become Active.");
        }

        Status = WarehouseStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new WarehouseActivated(Id));
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != WarehouseStatus.Active)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_INVALID_TRANSITION", "Only an Active warehouse can become Inactive.");
        }

        if (IsDefault)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_IS_DEFAULT", "The default warehouse cannot be deactivated. Assign a new default first.");
        }

        Status = WarehouseStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new WarehouseDeactivated(Id));
    }

    public void Archive(Guid actorId)
    {
        if (Status != WarehouseStatus.Inactive)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_INVALID_TRANSITION", "Only an Inactive warehouse can be archived.");
        }

        Status = WarehouseStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new WarehouseArchived(Id));
    }

    public bool CanFulfill() => Status == WarehouseStatus.Active;

    public void MarkAsDefault(Guid actorId)
    {
        if (Status != WarehouseStatus.Active)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_INVALID_TRANSITION", "Only an Active warehouse can be the default.");
        }

        IsDefault = true;
        MarkUpdated(actorId);
        RaiseDomainEvent(new WarehouseSetAsDefault(Id));
    }

    public void ClearDefault(Guid actorId)
    {
        IsDefault = false;
        MarkUpdated(actorId);
    }

    public void AddZone(string code, string name, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("WAREHOUSE_ZONE_CODE_REQUIRED", "Zone code is required.");
        }

        if (_zones.Any(z => z.Code == code))
        {
            throw new BusinessRuleViolationException("WAREHOUSE_ZONE_CODE_DUPLICATE", $"Zone code '{code}' already exists in this warehouse.");
        }

        _zones.Add(new WarehouseZone(Id, code.Trim(), name.Trim()));
        MarkUpdated(actorId);
    }
}
