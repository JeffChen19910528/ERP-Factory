namespace ERP.Modules.Sales.Domain.SalesOrderApprovals;

/// <summary>What an ApprovalHistoryEntry records - broader than ApprovalStepStatus because history
/// also records process-level events (Recalled) alongside step-level ones.</summary>
public enum ApprovalDecision
{
    Approved = 0,
    Rejected = 1,
    Delegated = 2,
    Escalated = 3,
    TimedOut = 4,
    Recalled = 5,
    Resubmitted = 6,
    Overridden = 7
}
