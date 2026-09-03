using ERP.SharedKernel.Domain;

namespace ERP.Modules.Workflow.Domain.Instances;

/// <summary>Child entity - immutable audit trail of every state transition (ApprovalWorkflow.md: "Workflow history is immutable").</summary>
public sealed class WorkflowHistoryEntry : Entity<Guid>
{
    public Guid WorkflowInstanceId { get; private set; }

    public WorkflowState FromState { get; private set; }

    public WorkflowState ToState { get; private set; }

    public string Action { get; private set; } = null!;

    public Guid ActorId { get; private set; }

    public string? Comment { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    private WorkflowHistoryEntry()
    {
    }

    internal WorkflowHistoryEntry(Guid workflowInstanceId, WorkflowState fromState, WorkflowState toState, string action, Guid actorId, string? comment)
        : base(Guid.NewGuid())
    {
        WorkflowInstanceId = workflowInstanceId;
        FromState = fromState;
        ToState = toState;
        Action = action;
        ActorId = actorId;
        Comment = comment;
        OccurredAt = DateTimeOffset.UtcNow;
    }
}
