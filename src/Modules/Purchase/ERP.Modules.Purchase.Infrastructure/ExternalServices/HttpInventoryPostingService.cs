using System.Net.Http.Json;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Purchase.Infrastructure.ExternalServices;

/// <summary>
/// Posts a Goods Receipt line as a real stock movement by calling Inventory's own public REST API
/// (`POST /api/v1/inventory/transactions/receipts`) - see IInventoryPostingService for the rationale.
/// ReferenceType is always "Purchase.GoodsReceiptLine" (a plain string, no code dependency on Inventory -
/// the same "consuming module passes a string, owning module never references it back" convention
/// Attachment Foundation's own EntityType already established).
/// </summary>
public sealed class HttpInventoryPostingService(HttpClient httpClient) : IInventoryPostingService
{
    private sealed record PostGoodsReceiptRequest(
        Guid ProductId, Guid WarehouseId, decimal Quantity, string? LotNumber, string? BatchNumber,
        DateOnly? ExpirationDate, DateOnly TransactionDate, string ReferenceType, Guid ReferenceId, string? Remark);

    private sealed record PostGoodsIssueRequest(
        Guid ProductId, Guid WarehouseId, decimal Quantity, string? LotNumber, DateOnly TransactionDate,
        string ReferenceType, Guid ReferenceId, string? Remark);

    private sealed record InventoryTransactionEnvelope(bool Success, Guid? Data);

    public async Task<Guid> PostReceiptAsync(PostGoodsReceiptLineRequest request, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PostAsJsonAsync(
            "/api/v1/inventory/transactions/receipts",
            new PostGoodsReceiptRequest(
                request.ProductId, request.WarehouseId, request.Quantity, request.LotNumber, request.BatchNumber,
                ExpirationDate: null, request.TransactionDate, "Purchase.GoodsReceiptLine", request.ReferenceId, request.Remark),
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<InventoryTransactionEnvelope>(cancellationToken);
        return envelope?.Data ?? throw new DomainException("INVENTORY_POSTING_FAILED", "Inventory did not return an InventoryTransaction id.");
    }

    /// <summary>Activated for Purchase Return's own "Return shall create Inventory Issue transactions"
    /// requirement - calls Inventory's `POST /api/v1/inventory/transactions/issues` endpoint.
    /// ReferenceType is always "Purchase.PurchaseReturnLine".</summary>
    public async Task<Guid> PostIssueAsync(PostPurchaseReturnLineRequest request, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PostAsJsonAsync(
            "/api/v1/inventory/transactions/issues",
            new PostGoodsIssueRequest(
                request.ProductId, request.WarehouseId, request.Quantity, request.LotNumber, request.TransactionDate,
                "Purchase.PurchaseReturnLine", request.ReferenceId, request.Remark),
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<InventoryTransactionEnvelope>(cancellationToken);
        return envelope?.Data ?? throw new DomainException("INVENTORY_POSTING_FAILED", "Inventory did not return an InventoryTransaction id.");
    }
}
