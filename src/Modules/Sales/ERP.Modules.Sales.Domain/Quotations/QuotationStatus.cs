namespace ERP.Modules.Sales.Domain.Quotations;

/// <summary>
/// docs/knowledge/sales/sales-domain-knowledge.md: "A quotation is not a legal commitment. It may
/// expire. It does not reserve inventory." Never a boolean flag (docs/standards/database-standard.md).
/// </summary>
public enum QuotationStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Rejected = 3,
    Converted = 4,
    Cancelled = 5,
    Expired = 6
}
