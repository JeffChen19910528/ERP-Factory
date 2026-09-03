namespace ERP.Modules.Warehouse.Application.Warehouses.Dtos;

public sealed record WarehouseZoneDto(Guid Id, string Code, string Name);

public sealed record WarehouseDto(
    Guid Id,
    string Code,
    string Name,
    string Type,
    string Status,
    bool IsDefault,
    string? Line1,
    string? City,
    string? PostalCode,
    string? CountryCode,
    IReadOnlyCollection<WarehouseZoneDto> Zones);
