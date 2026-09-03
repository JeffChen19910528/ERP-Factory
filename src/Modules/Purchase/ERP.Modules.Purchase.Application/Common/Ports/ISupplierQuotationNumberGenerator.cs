namespace ERP.Modules.Purchase.Application.Common.Ports;

/// <summary>
/// Generates the next Supplier Quotation Code for a Company. Same in-module numbering decision as RFQ's own
/// IRfqNumberGenerator (no Document Number module exists - see that interface's doc comment for the full
/// rationale) - a separate sequence from RFQ's own, since these are two different document series with two
/// different code prefixes ("SQ-" vs "RFQ-").
/// </summary>
public interface ISupplierQuotationNumberGenerator
{
    Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default);
}
