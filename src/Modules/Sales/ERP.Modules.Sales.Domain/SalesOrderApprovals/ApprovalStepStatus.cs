namespace ERP.Modules.Sales.Domain.SalesOrderApprovals;

public enum ApprovalStepStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Delegated = 3,
    Skipped = 4
}
