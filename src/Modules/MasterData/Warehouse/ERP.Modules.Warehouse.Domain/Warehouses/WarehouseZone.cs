using ERP.SharedKernel.Domain;

namespace ERP.Modules.Warehouse.Domain.Warehouses;

/// <summary>Child entity - a lightweight nod to sub-warehouse zoning (MODULES.md "Bin Location") without taking on full WMS scope in Master Data.</summary>
public sealed class WarehouseZone : Entity<Guid>
{
    public Guid WarehouseId { get; private set; }

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    private WarehouseZone()
    {
    }

    internal WarehouseZone(Guid warehouseId, string code, string name)
        : base(Guid.NewGuid())
    {
        WarehouseId = warehouseId;
        Code = code;
        Name = name;
    }
}
