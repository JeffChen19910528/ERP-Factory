namespace ERP.Modules.Purchase.Application.Common.Ports;

/// <summary>
/// Generates the next Goods Receipt Code for a Company. Same in-module numbering decision as every prior
/// Purchase document's own number generator (no Document Number module exists) - a separate sequence, a
/// fourth document series with its own code prefix ("GR-" vs "RFQ-"/"SQ-"/"PO-").
/// </summary>
public interface IGoodsReceiptNumberGenerator
{
    Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default);
}
