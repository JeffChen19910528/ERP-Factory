namespace ERP.Modules.Finance.Domain.AccountsReceivable;

/// <summary>Recorded once at Submit time by InvoiceRequestMatchingService (docs/specifications/usecases/
/// finance/AccountsReceivable.md, Business Rule 3). NotMatched means no Invoice Request is linked at all -
/// a legitimate, common standalone-invoice scenario, never an error. Variance never blocks Submit - it is a
/// flag for the human Approver, not an automatic rejection.</summary>
public enum CustomerInvoiceMatchStatus
{
    NotMatched = 0,
    Matched = 1,
    Variance = 2
}
