namespace ERP.Modules.Finance.Domain.Closing;

/// <summary>Draft (readiness computed, not yet submitted) -> PendingApproval -> Approved/Rejected;
/// Approved -> Executed (docs/specifications/usecases/finance/FinancialClosing.md, Lifecycle). Executed and
/// Rejected are both terminal for that specific attempt row (Business Rule 3) - a new attempt is always a new
/// row.</summary>
public enum ClosingStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Executed = 4
}
