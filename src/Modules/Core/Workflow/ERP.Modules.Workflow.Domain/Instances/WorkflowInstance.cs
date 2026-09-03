using ERP.Modules.Workflow.Domain.Instances.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Workflow.Domain.Instances;

/// <summary>
/// Aggregate Root per specifications/workflows/ApprovalWorkflow.md. Represents one running approval
/// for a single business document (e.g. a SalesOrder). Business modules submit a WorkflowInstance and
/// react to its Domain Events - they never implement approval state transitions themselves.
/// </summary>
public sealed class WorkflowInstance : TenantOwnedAggregateRoot<Guid>
{
    private readonly List<WorkflowHistoryEntry> _history = [];

    public Guid WorkflowDefinitionId { get; private set; }

    public string TargetModule { get; private set; } = null!;

    public string TargetEntityId { get; private set; } = null!;

    public WorkflowState State { get; private set; }

    public int CurrentLevel { get; private set; }

    public int MaxLevel { get; private set; }

    public IReadOnlyCollection<WorkflowHistoryEntry> History => _history.AsReadOnly();

    private WorkflowInstance()
    {
    }

    private WorkflowInstance(Guid id, Guid tenantId, Guid workflowDefinitionId, string targetModule, string targetEntityId, int maxLevel, Guid createdBy)
        : base(id, tenantId)
    {
        WorkflowDefinitionId = workflowDefinitionId;
        TargetModule = targetModule;
        TargetEntityId = targetEntityId;
        MaxLevel = maxLevel;
        CurrentLevel = 0;
        State = WorkflowState.Draft;
        MarkCreated(createdBy);
    }

    public static WorkflowInstance Create(
        Guid tenantId, Guid workflowDefinitionId, string targetModule, string targetEntityId, int maxLevel, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(targetModule))
        {
            throw new DomainException("WORKFLOW_TARGET_MODULE_REQUIRED", "Target module is required.");
        }

        if (string.IsNullOrWhiteSpace(targetEntityId))
        {
            throw new DomainException("WORKFLOW_TARGET_ENTITY_REQUIRED", "Target entity id is required.");
        }

        var instance = new WorkflowInstance(Guid.NewGuid(), tenantId, workflowDefinitionId, targetModule, targetEntityId, maxLevel, createdBy);
        instance.RaiseDomainEvent(new WorkflowInstanceCreated(instance.Id, workflowDefinitionId, targetModule, targetEntityId));
        return instance;
    }

    public void Submit(Guid actorId)
    {
        EnsureTransition(WorkflowState.Draft, WorkflowState.Submitted);

        RecordTransition(WorkflowState.Submitted, "Submit", actorId, null);
        CurrentLevel = MaxLevel > 0 ? 1 : 0;
        State = WorkflowState.PendingApproval;
        RecordTransition(WorkflowState.PendingApproval, "EnterApproval", actorId, null);
        MarkUpdated(actorId);
        RaiseDomainEvent(new WorkflowInstanceSubmitted(Id));
    }

    public void Approve(Guid actorId, string? comment = null)
    {
        if (State != WorkflowState.PendingApproval)
        {
            throw new BusinessRuleViolationException("WORKFLOW_INVALID_TRANSITION", "Only a PendingApproval instance can be approved.");
        }

        var isFinal = CurrentLevel >= MaxLevel;

        if (isFinal)
        {
            RecordTransition(WorkflowState.Approved, "Approve", actorId, comment);
            State = WorkflowState.Approved;
        }
        else
        {
            CurrentLevel++;
            RecordTransition(WorkflowState.PendingApproval, "ApproveLevel", actorId, comment);
        }

        MarkUpdated(actorId);
        RaiseDomainEvent(new WorkflowInstanceApproved(Id, CurrentLevel, isFinal));
    }

    public void Reject(Guid actorId, string? reason)
    {
        EnsureTransition(WorkflowState.PendingApproval, WorkflowState.Rejected);

        RecordTransition(WorkflowState.Rejected, "Reject", actorId, reason);
        MarkUpdated(actorId);
        RaiseDomainEvent(new WorkflowInstanceRejected(Id, reason));
    }

    public void Return(Guid actorId, string? reason)
    {
        EnsureTransition(WorkflowState.PendingApproval, WorkflowState.Returned);

        RecordTransition(WorkflowState.Returned, "Return", actorId, reason);
        MarkUpdated(actorId);
        RaiseDomainEvent(new WorkflowInstanceReturned(Id, reason));
    }

    /// <summary>Rejected/Returned instances go back to Draft for resubmission (ApprovalWorkflow.md).</summary>
    public void Resubmit(Guid actorId)
    {
        if (State is not (WorkflowState.Rejected or WorkflowState.Returned))
        {
            throw new BusinessRuleViolationException("WORKFLOW_INVALID_TRANSITION", "Only a Rejected or Returned instance can be resubmitted to Draft.");
        }

        RecordTransition(WorkflowState.Draft, "Resubmit", actorId, null);
        State = WorkflowState.Draft;
        CurrentLevel = 0;
        MarkUpdated(actorId);
    }

    public void Cancel(Guid actorId)
    {
        if (State is WorkflowState.Cancelled or WorkflowState.Completed)
        {
            throw new BusinessRuleViolationException("WORKFLOW_INVALID_TRANSITION", $"A {State} instance cannot be cancelled.");
        }

        RecordTransition(WorkflowState.Cancelled, "Cancel", actorId, null);
        MarkUpdated(actorId);
        RaiseDomainEvent(new WorkflowInstanceCancelled(Id));
    }

    public void Complete(Guid actorId)
    {
        EnsureTransition(WorkflowState.Approved, WorkflowState.Completed);

        RecordTransition(WorkflowState.Completed, "Complete", actorId, null);
        MarkUpdated(actorId);
        RaiseDomainEvent(new WorkflowInstanceCompleted(Id));
    }

    private void EnsureTransition(WorkflowState requiredFrom, WorkflowState to)
    {
        if (State != requiredFrom)
        {
            throw new BusinessRuleViolationException(
                "WORKFLOW_INVALID_TRANSITION", $"Cannot transition from {State} to {to}; expected current state {requiredFrom}.");
        }

        State = to;
    }

    private void RecordTransition(WorkflowState to, string action, Guid actorId, string? comment)
    {
        var from = _history.Count == 0 ? WorkflowState.Draft : _history[^1].ToState;
        _history.Add(new WorkflowHistoryEntry(Id, from, to, action, actorId, comment));
    }
}
