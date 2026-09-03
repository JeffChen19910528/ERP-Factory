namespace ERP.Modules.Workflow.Domain.Instances;

/// <summary>Per specifications/workflows/ApprovalWorkflow.md "Workflow States".</summary>
public enum WorkflowState
{
    Draft = 1,
    Submitted = 2,
    PendingApproval = 3,
    Approved = 4,
    Rejected = 5,
    Returned = 6,
    Cancelled = 7,
    Completed = 8
}
