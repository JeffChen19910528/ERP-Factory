using ERP.Modules.Finance.Application.Common.Ports;
using MatchStatus = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoiceMatchStatus;

namespace ERP.Modules.Finance.Application.AccountsPayable.Services;

/// <summary>Header-total-level Three-Way Matching, run once at Submit (docs/specifications/usecases/finance/
/// AccountsPayable.md, Business Rule 3). Never blocks Submit - a Variance is a flag for the human Approver,
/// not an automatic rejection. Purchase being unreachable or the reference being stale never fails Submit -
/// it degrades to Variance, mirroring the platform's own "documented gap, never propagate the failure"
/// discipline.</summary>
public sealed class ThreeWayMatchingService(IPurchaseDocumentValidationService purchaseDocumentValidationService)
{
    private const decimal Tolerance = 0.01m;

    public async Task<MatchStatus> MatchAsync(
        Guid? purchaseOrderId, Guid? goodsReceiptId, Guid supplierId, decimal invoiceTotalAmount, CancellationToken cancellationToken)
    {
        if (purchaseOrderId is null)
        {
            return MatchStatus.NotMatched;
        }

        var purchaseOrder = await purchaseDocumentValidationService.GetPurchaseOrderAsync(purchaseOrderId.Value, cancellationToken);

        if (!purchaseOrder.Exists
            || !string.Equals(purchaseOrder.Status, "Approved", StringComparison.OrdinalIgnoreCase)
            || purchaseOrder.SupplierId != supplierId
            || Math.Abs(purchaseOrder.TotalAmount - invoiceTotalAmount) > Tolerance)
        {
            return MatchStatus.Variance;
        }

        if (goodsReceiptId is not null)
        {
            var goodsReceipt = await purchaseDocumentValidationService.GetGoodsReceiptAsync(goodsReceiptId.Value, cancellationToken);

            if (!goodsReceipt.Exists
                || !string.Equals(goodsReceipt.Status, "Received", StringComparison.OrdinalIgnoreCase)
                || goodsReceipt.PurchaseOrderId != purchaseOrderId.Value)
            {
                return MatchStatus.Variance;
            }
        }

        return MatchStatus.Matched;
    }
}
