namespace ERP.Modules.Finance.Domain.AccountsReceivable;

/// <summary>Draft -> PendingApproval -> Approved/Rejected; Draft/Rejected -> Cancelled (docs/specifications/
/// usecases/finance/AccountsReceivable.md, Business Rule 1) - mirrors SupplierInvoiceStatus exactly.
/// Approved is deliberately not named "Posted" - that vocabulary stays exclusive to Voucher/JournalEntry's
/// own ledger-posting lifecycle.</summary>
public enum CustomerInvoiceStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}
