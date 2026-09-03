namespace ERP.Modules.Finance.Domain.AccountsReceivable;

/// <summary>Credit Note reduces the receivable; Debit Note increases it - structural mirror images, and
/// themselves the structural mirror image of SupplierNoteType's own Credit/Debit shapes (docs/
/// specifications/usecases/finance/AccountsReceivable.md, Business Rule 8).</summary>
public enum CustomerNoteType
{
    Credit = 0,
    Debit = 1
}
