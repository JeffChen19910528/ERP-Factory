namespace ERP.Modules.Finance.Domain.JournalEntries;

/// <summary>Draft -> Posted -> Reversed, or Draft -> nothing else - a Draft may only be Posted or left as-is,
/// never silently discarded (Business Rule 5, docs/specifications/usecases/finance/GeneralLedger.md).</summary>
public enum JournalEntryStatus
{
    Draft = 0,
    Posted = 1,
    Reversed = 2
}
