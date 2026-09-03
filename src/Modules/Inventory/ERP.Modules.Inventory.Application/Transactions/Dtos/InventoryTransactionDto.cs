namespace ERP.Modules.Inventory.Application.Transactions.Dtos;

public sealed record InventoryTransactionDto(
    Guid Id,
    Guid ProductId,
    Guid WarehouseId,
    string TransactionType,
    string Direction,
    decimal Quantity,
    string? LotNumber,
    string? BatchNumber,
    DateOnly? ExpirationDate,
    DateOnly TransactionDate,
    string ReferenceType,
    Guid ReferenceId,
    string? Remark,
    DateTimeOffset CreatedAt);

public sealed record StockBalanceDto(Guid ProductId, Guid WarehouseId, decimal OnHandQuantity, decimal ReservedQuantity, decimal AvailableQuantity);
