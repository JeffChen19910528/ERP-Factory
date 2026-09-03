namespace ERP.Modules.Purchase.Application.Common.Ports;

/// <summary>
/// Posts a Goods Receipt line as a real stock movement through Inventory's own Stock Ledger Foundation
/// (Phase 4.5) - implemented in Infrastructure as an HTTP call to Inventory's public
/// `POST /api/v1/inventory/transactions/receipts` endpoint, never a direct repository/DbContext reference
/// (module-boundary-standard.md: "Purchase must never directly modify inventory tables. Purchase must
/// consume Inventory through application interfaces."). A separate local copy of Inventory's own
/// identically-named Application-layer interface, per the established no-shared-library convention every
/// prior cross-module port in this platform already follows - Purchase never references Inventory's
/// Domain/Application/Infrastructure projects.
/// </summary>
public interface IInventoryPostingService
{
    Task<Guid> PostReceiptAsync(PostGoodsReceiptLineRequest request, CancellationToken cancellationToken = default);

    /// <summary>Activated for Purchase Return's own "Return shall create Inventory Issue transactions"
    /// requirement (docs/specifications/usecases/purchase/PurchaseReturn.md) - calls Inventory's
    /// `POST /api/v1/inventory/transactions/issues` endpoint.</summary>
    Task<Guid> PostIssueAsync(PostPurchaseReturnLineRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// One request per GoodsReceiptLine, not per GoodsReceipt - ReferenceId is that line's own Id, since
/// Inventory's own idempotency key is (ReferenceType, ReferenceId, ProductId, WarehouseId) and two lines
/// can legitimately share the same Product/Warehouse with different lots (see
/// docs/specifications/usecases/purchase/GoodsReceipt.md's "Inventory Posting" section).
/// </summary>
public sealed record PostGoodsReceiptLineRequest(
    Guid ProductId, Guid WarehouseId, decimal Quantity, string? LotNumber, string? BatchNumber,
    DateOnly TransactionDate, Guid ReferenceId, string? Remark);

/// <summary>One request per PurchaseReturnLine, not per PurchaseReturn - same "per-line, not per-document"
/// reasoning as PostGoodsReceiptLineRequest, since two lines can share a Product/Warehouse with different
/// lots.</summary>
public sealed record PostPurchaseReturnLineRequest(
    Guid ProductId, Guid WarehouseId, decimal Quantity, string? LotNumber, DateOnly TransactionDate,
    Guid ReferenceId, string? Remark);
