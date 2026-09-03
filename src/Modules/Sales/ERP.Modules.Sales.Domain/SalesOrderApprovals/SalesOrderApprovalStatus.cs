namespace ERP.Modules.Sales.Domain.SalesOrderApprovals;

/// <summary>Never a boolean flag (docs/standards/database-standard.md).</summary>
public enum SalesOrderApprovalStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Recalled = 3
}
