namespace ERP.Modules.Purchase.Domain.PurchaseRequests;

/// <summary>Never a boolean flag (docs/standards/database-standard.md). Mirrors QuotationStatus minus Converted/Expired - those only apply once RFQ/PO exist to convert into.</summary>
public enum PurchaseRequestStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}
