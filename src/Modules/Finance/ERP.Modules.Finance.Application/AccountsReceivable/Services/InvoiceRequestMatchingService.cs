using ERP.Modules.Finance.Application.Common.Ports;
using MatchStatus = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoiceMatchStatus;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Services;

/// <summary>Invoice Request Matching, run once at Submit (docs/specifications/usecases/finance/
/// AccountsReceivable.md, Business Rule 3) - not a three-way match like Accounts Payable's own
/// PurchaseOrder+GoodsReceipt pattern, since Sales' InvoiceRequest is already a purpose-built, single AR
/// source document combining SalesOrderId+ShipmentId+CustomerId at its own Approved gate. Never blocks
/// Submit - a Variance is a flag for the human Approver, not an automatic rejection. Sales being
/// unreachable or the reference being stale never fails Submit - it degrades to Variance, mirroring the
/// platform's own "documented gap, never propagate the failure" discipline.</summary>
public sealed class InvoiceRequestMatchingService(ISalesDocumentValidationService salesDocumentValidationService)
{
    private const decimal Tolerance = 0.01m;

    public async Task<MatchStatus> MatchAsync(
        Guid? invoiceRequestId, Guid customerId, decimal invoiceTotalAmount, CancellationToken cancellationToken)
    {
        if (invoiceRequestId is null)
        {
            return MatchStatus.NotMatched;
        }

        var invoiceRequest = await salesDocumentValidationService.GetInvoiceRequestAsync(invoiceRequestId.Value, cancellationToken);

        if (!invoiceRequest.Exists
            || !string.Equals(invoiceRequest.Status, "Approved", StringComparison.OrdinalIgnoreCase)
            || invoiceRequest.CustomerId != customerId
            || Math.Abs(invoiceRequest.RequestedAmount - invoiceTotalAmount) > Tolerance)
        {
            return MatchStatus.Variance;
        }

        return MatchStatus.Matched;
    }
}
