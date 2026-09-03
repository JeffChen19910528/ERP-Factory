namespace ERP.Modules.Finance.Domain.AccountsReceivable;

/// <summary>Identical lifecycle shape to CustomerInvoiceStatus (docs/specifications/usecases/finance/
/// AccountsReceivable.md, Business Rule 7).</summary>
public enum CustomerNoteStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}
