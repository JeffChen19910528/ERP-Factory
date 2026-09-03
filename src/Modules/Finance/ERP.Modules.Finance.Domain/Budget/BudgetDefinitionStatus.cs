namespace ERP.Modules.Finance.Domain.Budget;

/// <summary>
/// Draft -&gt; PendingApproval -&gt; Approved/Rejected; Approved -&gt; Frozen; Frozen -&gt; Revising, which
/// opens a fresh Draft Version cycle (docs/specifications/usecases/finance/BudgetManagement.md, Business
/// Rule 1). The Definition's own Status always tracks its current Version's own Status.
/// </summary>
public enum BudgetDefinitionStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Frozen = 4,
    Revising = 5
}
