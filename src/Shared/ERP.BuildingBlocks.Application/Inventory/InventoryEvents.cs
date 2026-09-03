using MediatR;

namespace ERP.BuildingBlocks.Application.Inventory;

/// <summary>
/// Shared, cross-module mirror of Inventory-Domain-local <c>InventoryTransactionPosted</c>
/// (ERP.Modules.Inventory.Domain.Transactions.Events) - field-for-field identical, hosted here so General
/// Ledger (or any future module) can react to a stock movement without taking a compile-time dependency on
/// ERP.Modules.Inventory.Domain, mirroring RfScanCommandDispatched's own placement rationale exactly (see
/// docs/specifications/usecases/finance/GeneralLedger.md's Business Rule 10). Published by
/// InventoryPostingService, additively, alongside the unchanged internal domain event, after
/// SaveChangesAsync.
/// </summary>
public sealed record InventoryTransactionPosted(
    Guid InventoryTransactionId,
    Guid TenantId,
    Guid CompanyId,
    Guid ProductId,
    Guid WarehouseId,
    string TransactionType,
    string Direction,
    decimal Quantity,
    string ReferenceType,
    Guid ReferenceId,
    decimal? UnitCost = null) : INotification;

/// <summary>
/// Shared, cross-module mirror of Inventory-Domain-local <c>InventoryValuePosted</c>
/// (ERP.Modules.Inventory.Domain.Costing.Events) - field-for-field identical. Published by
/// RecalculateCostCommandHandler, additively, alongside the unchanged internal domain event, after
/// SaveChangesAsync. Never raised for Standard Cost (never replayed/persisted).
/// </summary>
public sealed record InventoryValuePosted(
    Guid CostingPolicyId,
    Guid TenantId,
    Guid CompanyId,
    Guid ProductId,
    Guid WarehouseId,
    string Method,
    decimal OnHandQuantity,
    decimal AverageCost,
    decimal TotalValue,
    Guid? CurrencyId,
    DateTimeOffset RecalculatedAt) : INotification;

/// <summary>
/// Shared, cross-module mirror of Inventory-Domain-local <c>InventoryCostAdjusted</c>
/// (ERP.Modules.Inventory.Domain.Costing.Events) - field-for-field identical. Published by
/// CreateCostAdjustmentCommandHandler, additively, alongside the unchanged internal domain event, after
/// SaveChangesAsync.
/// </summary>
public sealed record InventoryCostAdjusted(
    Guid CostAdjustmentId,
    Guid TenantId,
    Guid CompanyId,
    Guid ProductId,
    Guid WarehouseId,
    decimal Amount,
    Guid? CurrencyId,
    string Reason,
    DateTimeOffset AdjustedAt) : INotification;
