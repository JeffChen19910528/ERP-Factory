using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Finance.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Finance.Infrastructure.ExternalServices;

/// <summary>Validates Purchase Order/Goods Receipt references against Purchase's own public REST API for
/// Three-Way Matching - mirrors HttpCurrencyValidationService's own try/catch/404 pattern exactly. Finance
/// never references ERP.Modules.Purchase.* anywhere (docs/specifications/usecases/finance/AccountsPayable.md,
/// Business Rule 3).</summary>
public sealed class HttpPurchaseDocumentValidationService(HttpClient httpClient, ILogger<HttpPurchaseDocumentValidationService> logger)
    : IPurchaseDocumentValidationService
{
    private sealed record PurchaseOrderEnvelope(bool Success, PurchaseOrderPayload? Data);

    private sealed record PurchaseOrderPayload(Guid Id, Guid SupplierId, string Status, IReadOnlyList<PurchaseOrderLinePayload> Lines);

    private sealed record PurchaseOrderLinePayload(decimal LineTotal);

    private sealed record GoodsReceiptEnvelope(bool Success, GoodsReceiptPayload? Data);

    private sealed record GoodsReceiptPayload(Guid Id, Guid PurchaseOrderId, string Status);

    public async Task<PurchaseOrderValidationResult> GetPurchaseOrderAsync(Guid purchaseOrderId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync($"/api/v1/purchase/purchase-orders/{purchaseOrderId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new PurchaseOrderValidationResult(Exists: false, SupplierId: null, Status: null, TotalAmount: 0m);
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<PurchaseOrderEnvelope>(cancellationToken);
            if (envelope?.Data is null)
            {
                return new PurchaseOrderValidationResult(Exists: false, SupplierId: null, Status: null, TotalAmount: 0m);
            }

            var totalAmount = envelope.Data.Lines.Sum(l => l.LineTotal);
            return new PurchaseOrderValidationResult(Exists: true, SupplierId: envelope.Data.SupplierId, Status: envelope.Data.Status, TotalAmount: totalAmount);
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to validate Purchase Order {PurchaseOrderId} against the Purchase module", purchaseOrderId);
            return new PurchaseOrderValidationResult(Exists: false, SupplierId: null, Status: null, TotalAmount: 0m);
        }
    }

    public async Task<GoodsReceiptValidationResult> GetGoodsReceiptAsync(Guid goodsReceiptId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync($"/api/v1/purchase/goods-receipts/{goodsReceiptId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new GoodsReceiptValidationResult(Exists: false, PurchaseOrderId: null, Status: null);
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<GoodsReceiptEnvelope>(cancellationToken);
            return envelope?.Data is null
                ? new GoodsReceiptValidationResult(Exists: false, PurchaseOrderId: null, Status: null)
                : new GoodsReceiptValidationResult(Exists: true, PurchaseOrderId: envelope.Data.PurchaseOrderId, Status: envelope.Data.Status);
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to validate Goods Receipt {GoodsReceiptId} against the Purchase module", goodsReceiptId);
            return new GoodsReceiptValidationResult(Exists: false, PurchaseOrderId: null, Status: null);
        }
    }
}
