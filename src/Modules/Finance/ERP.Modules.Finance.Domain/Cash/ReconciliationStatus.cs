namespace ERP.Modules.Finance.Domain.Cash;

/// <summary>Draft -> Completed (terminal, docs/specifications/usecases/finance/CashManagement.md, Business
/// Rule 7). A Completed Cash Reconciliation is never re-opened in place - a correction is a new
/// Reconciliation, mirroring this platform's own "never mutate a finalized document, recreate instead"
/// convention.</summary>
public enum ReconciliationStatus
{
    Draft = 0,
    Completed = 1
}
