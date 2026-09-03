namespace ERP.Modules.Finance.Domain.Budget;

/// <summary>
/// A single Budget Version's own lifecycle. Superseded is terminal and reached only through a Revision - a
/// superseded Version is retained forever, never deleted (docs/specifications/usecases/finance/
/// BudgetManagement.md, Business Rule 2/7).
/// </summary>
public enum BudgetVersionStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Frozen = 4,
    Superseded = 5
}
