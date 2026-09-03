using ERP.SharedKernel.Domain;

namespace ERP.Modules.Workflow.Domain.Definitions;

/// <summary>
/// Child entity of WorkflowDefinition - one approval Level (specifications/workflows/ApprovalWorkflow.md
/// "Approval Levels": Level 1 -> Level 2 -> Level 3 -> Final Approval, unlimited levels supported).
/// Exactly one of ApproverRoleId/ApproverUserId is set - Role-based or User-based approval.
/// </summary>
public sealed class WorkflowStepDefinition : Entity<Guid>
{
    public Guid WorkflowDefinitionId { get; private set; }

    public int Level { get; private set; }

    public Guid? ApproverRoleId { get; private set; }

    public Guid? ApproverUserId { get; private set; }

    public int? TimeoutHours { get; private set; }

    private WorkflowStepDefinition()
    {
    }

    internal WorkflowStepDefinition(Guid workflowDefinitionId, int level, Guid? approverRoleId, Guid? approverUserId, int? timeoutHours)
        : base(Guid.NewGuid())
    {
        WorkflowDefinitionId = workflowDefinitionId;
        Level = level;
        ApproverRoleId = approverRoleId;
        ApproverUserId = approverUserId;
        TimeoutHours = timeoutHours;
    }
}
