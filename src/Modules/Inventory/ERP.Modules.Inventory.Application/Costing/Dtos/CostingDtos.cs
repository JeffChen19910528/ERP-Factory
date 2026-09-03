namespace ERP.Modules.Inventory.Application.Costing.Dtos;

public sealed record CostingPolicyDto(
    Guid Id,
    Guid ProductId,
    Guid WarehouseId,
    string Method,
    decimal? StandardCost,
    Guid? CurrencyId,
    decimal LastRecalculatedOnHandQuantity,
    decimal LastRecalculatedAverageCost,
    decimal LastRecalculatedTotalValue,
    DateTimeOffset? LastRecalculatedAt);

public sealed record CostLayerDto(
    Guid Id,
    Guid ProductId,
    Guid WarehouseId,
    string? LotNumber,
    decimal Quantity,
    decimal RemainingQuantity,
    decimal UnitCost,
    Guid? CurrencyId,
    DateOnly ReceivedDate,
    string ReferenceType,
    Guid ReferenceId);

public sealed record CostAdjustmentDto(
    Guid Id,
    Guid ProductId,
    Guid WarehouseId,
    decimal Amount,
    Guid? CurrencyId,
    string Reason,
    DateTimeOffset AdjustedAt);

/// <summary>Cost Inquiry's own answer - the current valuation for one Product/Warehouse, computed live for
/// Standard (on-hand quantity x StandardCost) or read from CostingPolicy's own last-recalculation snapshot
/// for Fifo/Average (see docs/specifications/usecases/inventory/InventoryCosting.md's "Cost Inquiry" and
/// "Inventory Valuation" rules).</summary>
public sealed record InventoryValuationDto(
    Guid ProductId,
    Guid WarehouseId,
    string Method,
    decimal OnHandQuantity,
    decimal AverageCost,
    decimal TotalValue,
    Guid? CurrencyId,
    DateTimeOffset? AsOf);

/// <summary>One row of Inventory Value History - a pure read-time replay projection, not a persisted ledger
/// (mirrors Lot/Batch/Serial's own History queries, which never independently store what the ledger already
/// implies).</summary>
public sealed record InventoryValueHistoryEntryDto(
    DateOnly TransactionDate,
    string TransactionType,
    string Direction,
    decimal Quantity,
    decimal? UnitCost,
    decimal RunningOnHandQuantity,
    decimal RunningTotalValue);
