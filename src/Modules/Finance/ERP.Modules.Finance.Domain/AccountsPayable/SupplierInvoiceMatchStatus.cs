namespace ERP.Modules.Finance.Domain.AccountsPayable;

/// <summary>Recorded once at Submit time by ThreeWayMatchingService (docs/specifications/usecases/finance/
/// AccountsPayable.md, Business Rule 3). NotMatched means no Purchase Order is linked at all - a legitimate,
/// common standalone-invoice scenario, never an error. Variance never blocks Submit - it is a flag for the
/// human Approver, not an automatic rejection.</summary>
public enum SupplierInvoiceMatchStatus
{
    NotMatched = 0,
    Matched = 1,
    Variance = 2
}
