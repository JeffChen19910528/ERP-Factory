namespace ERP.Modules.Finance.Domain.AccountsPayable;

/// <summary>Credit Note reduces the payable; Debit Note increases it - structural mirror images, like a
/// Journal Entry reversal swaps Debit/Credit (docs/specifications/usecases/finance/AccountsPayable.md,
/// Business Rule 8).</summary>
public enum SupplierNoteType
{
    Credit = 0,
    Debit = 1
}
