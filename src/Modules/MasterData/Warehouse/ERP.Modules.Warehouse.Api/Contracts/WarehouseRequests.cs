using WarehouseType = global::ERP.Modules.Warehouse.Domain.Warehouses.WarehouseType;

namespace ERP.Modules.Warehouse.Api.Contracts;

public sealed record CreateWarehouseRequest(string Code, string Name, WarehouseType Type);

public sealed record UpdateWarehouseRequest(string Name, string? Line1, string? City, string? PostalCode, string? CountryCode);

public sealed record AddWarehouseZoneRequest(string Code, string Name);
