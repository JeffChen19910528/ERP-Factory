namespace ERP.Modules.Finance.Application.Common.Ports;

public sealed record InvoiceRequestValidationResult(bool Exists, Guid? CustomerId, string? Status, decimal RequestedAmount);

/// <summary>Read-only HTTP access to Sales' own Invoice Request for Invoice Request Matching (docs/
/// specifications/usecases/finance/AccountsReceivable.md, Business Rule 3) - a Finance-local port, no
/// compile-time dependency on ERP.Modules.Sales.* anywhere, mirroring IPurchaseDocumentValidationService's
/// own pattern.</summary>
public interface ISalesDocumentValidationService
{
    Task<InvoiceRequestValidationResult> GetInvoiceRequestAsync(Guid invoiceRequestId, CancellationToken cancellationToken = default);
}
