namespace ERP.Modules.Workflow.Domain.Definitions;

/// <summary>Per specifications/workflows/ApprovalWorkflow.md "Workflow Types".</summary>
public enum WorkflowType
{
    Sequential = 1,
    Parallel = 2,
    Conditional = 3,
    Department = 4,
    Role = 5,
    User = 6,
    Amount = 7,
    Dynamic = 8,
    Matrix = 9,
    Mixed = 10
}
