using ERP.Modules.Warehouse.Application.Warehouses.Dtos;
using WarehouseEntity = global::ERP.Modules.Warehouse.Domain.Warehouses.Warehouse;

namespace ERP.Modules.Warehouse.Application.Warehouses.Mapping;

public static class WarehouseMapping
{
    public static WarehouseDto ToDto(this WarehouseEntity warehouse) => new(
        warehouse.Id,
        warehouse.Code,
        warehouse.Name,
        warehouse.Type.ToString(),
        warehouse.Status.ToString(),
        warehouse.IsDefault,
        warehouse.Line1,
        warehouse.City,
        warehouse.PostalCode,
        warehouse.CountryCode,
        warehouse.Zones.Select(z => new WarehouseZoneDto(z.Id, z.Code, z.Name)).ToArray());
}
