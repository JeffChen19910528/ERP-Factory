namespace ERP.Modules.Purchase.Application.Common.Ports;

/// <summary>
/// Generates the next Purchase Order Code for a Company. Same in-module numbering decision as RFQ's/Supplier
/// Quotation's own number generators (no Document Number module exists) - a separate sequence, since this is
/// a third document series with its own code prefix ("PO-" vs "RFQ-"/"SQ-").
/// </summary>
public interface IPurchaseOrderNumberGenerator
{
    Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default);
}
