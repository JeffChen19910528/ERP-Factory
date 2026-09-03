namespace ERP.Modules.Inventory.Api.Contracts;

/// <summary>Minimal "receive stock" entry point - see ReceiveStockCommand's doc comment for why this
/// is a placeholder for a real Goods Receipt workflow.</summary>
public sealed record ReceiveStockRequest(
    Guid ProductId, Guid WarehouseId, string? LotNumber, string? BatchNumber, DateOnly? ExpirationDate,
    DateOnly ReceivedDate, decimal Quantity);
