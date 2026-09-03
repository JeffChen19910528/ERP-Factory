namespace ERP.Modules.Finance.Domain.AccountsPayable;

/// <summary>Identical lifecycle shape to SupplierInvoiceStatus (docs/specifications/usecases/finance/
/// AccountsPayable.md, Business Rule 7).</summary>
public enum SupplierNoteStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}
