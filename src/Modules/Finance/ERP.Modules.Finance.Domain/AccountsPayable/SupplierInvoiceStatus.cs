namespace ERP.Modules.Finance.Domain.AccountsPayable;

/// <summary>Draft -> PendingApproval -> Approved/Rejected; Draft/Rejected -> Cancelled (docs/specifications/
/// usecases/finance/AccountsPayable.md, Business Rule 1). Approved is deliberately not named "Posted" -
/// that vocabulary stays exclusive to Voucher/JournalEntry's own ledger-posting lifecycle.</summary>
public enum SupplierInvoiceStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}
