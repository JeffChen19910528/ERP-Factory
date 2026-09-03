namespace ERP.Modules.Finance.Domain.JournalEntries;

/// <summary>Journal classification, orthogonal to Status - General (default for manual and automatic
/// entries) / Adjustment / Opening / Closing are caller-selectable at Create; Reversal is system-reserved,
/// assigned exclusively by JournalEntry.CreateReversal and never accepted as a caller-supplied value at
/// Create (JOURNAL_ENTRY_TYPE_REVERSAL_RESERVED, docs/specifications/usecases/finance/Journal.md).</summary>
public enum JournalEntryType
{
    General = 0,
    Adjustment = 1,
    Opening = 2,
    Closing = 3,
    Reversal = 4
}
