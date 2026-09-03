namespace ERP.Modules.Finance.Application.Common.Ports;

public sealed record PurchaseOrderValidationResult(bool Exists, Guid? SupplierId, string? Status, decimal TotalAmount);

public sealed record GoodsReceiptValidationResult(bool Exists, Guid? PurchaseOrderId, string? Status);

/// <summary>Read-only HTTP access to Purchase's own Purchase Order/Goods Receipt for Three-Way Matching
/// (docs/specifications/usecases/finance/AccountsPayable.md, Business Rule 3) - a Finance-local port, no
/// compile-time dependency on ERP.Modules.Purchase.* anywhere, mirroring ICurrencyValidationService's own
/// pattern.</summary>
public interface IPurchaseDocumentValidationService
{
    Task<PurchaseOrderValidationResult> GetPurchaseOrderAsync(Guid purchaseOrderId, CancellationToken cancellationToken = default);

    Task<GoodsReceiptValidationResult> GetGoodsReceiptAsync(Guid goodsReceiptId, CancellationToken cancellationToken = default);
}
