namespace ERP.Modules.Inventory.Application.Stock.Dtos;

public sealed record StockItemDto(
    Guid Id, Guid ProductId, Guid WarehouseId, string? LotNumber, string? BatchNumber, DateOnly? ExpirationDate,
    DateOnly ReceivedDate, decimal OnHandQuantity, decimal ReservedQuantity, decimal AvailableQuantity);
