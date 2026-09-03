namespace ERP.Modules.Purchase.Domain.SupplierQuotations;

/// <summary>Never a boolean flag (docs/standards/database-standard.md). Expired is a lazily-applied
/// terminal state (see SupplierQuotation.ApplyExpirationIfDue), same accepted simplification as Rfq's own -
/// see docs/specifications/usecases/purchase/SupplierQuotation.md's "Status Lifecycle" section.</summary>
public enum SupplierQuotationStatus
{
    Draft = 0,
    Submitted = 1,
    Accepted = 2,
    Rejected = 3,
    Expired = 4,
    Cancelled = 5
}
