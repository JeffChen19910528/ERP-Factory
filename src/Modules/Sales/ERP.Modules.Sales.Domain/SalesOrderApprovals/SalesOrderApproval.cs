using ERP.Modules.Sales.Domain.SalesOrderApprovals.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Domain.SalesOrderApprovals;

/// <summary>
/// Aggregate Root - the rich, Sales-owned approval process for one SalesOrder. Built because the
/// generic Workflow module (Phase 1) only models a single linear "CurrentLevel/MaxLevel" counter and
/// cannot express parallel groups, delegation, or escalation; per this feature's explicit requirement
/// list, those richer semantics live here instead, while the Workflow module is still integrated with
/// (see IWorkflowService) purely for cross-cutting visibility/audit of "this order is in approval" -
/// docs/specifications/workflows/ApprovalWorkflow.md's "never implement approval logic internally" is
/// honored in spirit (Sales does not invent its own bespoke, undocumented approval concept - it models
/// the same Step/History/Decision shape Workflow itself uses), while acknowledging Workflow's own
/// engine cannot yet support what this feature needs. See the module README's Workflow Review section
/// for the full architectural rationale.
///
/// One Aggregate, one transaction (module-boundary-standard.md) - this aggregate and SalesOrder are
/// both owned by the Sales module/DbContext, so a single command handler may load and save both in one
/// SaveChangesAsync call without violating the cross-module rule (same precedent as
/// ConvertQuotationToSalesOrderCommand).
/// </summary>
public sealed class SalesOrderApproval : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<ApprovalStep> _steps = [];
    private readonly List<ApprovalHistoryEntry> _history = [];

    public Guid SalesOrderId { get; private set; }

    public SalesOrderApprovalStatus Status { get; private set; }

    public int CurrentLevel { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public IReadOnlyCollection<ApprovalStep> Steps => _steps.AsReadOnly();

    public IReadOnlyCollection<ApprovalHistoryEntry> History => _history.AsReadOnly();

    private SalesOrderApproval()
    {
    }

    private SalesOrderApproval(Guid id, Guid tenantId, Guid companyId, Guid salesOrderId, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        SalesOrderId = salesOrderId;
        Status = SalesOrderApprovalStatus.Pending;
        MarkCreated(createdBy);
    }

    public static SalesOrderApproval Create(
        Guid tenantId, Guid companyId, Guid salesOrderId, IReadOnlyCollection<ApprovalStepDefinition> stepDefinitions, Guid createdBy)
    {
        if (stepDefinitions.Count == 0)
        {
            throw new DomainException("APPROVAL_CHAIN_EMPTY", "An approval chain requires at least one step.");
        }

        var approval = new SalesOrderApproval(Guid.NewGuid(), tenantId, companyId, salesOrderId, createdBy);
        approval.BuildSteps(stepDefinitions);
        approval.CurrentLevel = approval._steps.Min(s => s.Level);

        approval.RaiseDomainEvent(new SalesOrderApprovalCreated(approval.Id, tenantId, companyId, salesOrderId));
        return approval;
    }

    private void BuildSteps(IReadOnlyCollection<ApprovalStepDefinition> stepDefinitions)
    {
        var stepNumber = 1;
        foreach (var definition in stepDefinitions.OrderBy(d => d.Level))
        {
            _steps.Add(new ApprovalStep(Id, stepNumber, definition.Level, definition.ApproverRole, dueAt: null));
            stepNumber++;
        }
    }

    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
    }

    /// <summary>
    /// Records an Approve/Reject decision for one step. A Rejected decision at any step, in any
    /// parallel group, immediately rejects the whole approval (a deliberate simplification over a
    /// full N-of-M partial-rejection model - documented in the module README). An Approved decision
    /// only advances the chain once every step sharing the current Level is Approved.
    /// </summary>
    public void RecordDecision(int stepNumber, Guid approverId, bool approved, string? reason, Guid actorId)
    {
        EnsurePending();
        var step = GetActionableStep(stepNumber);

        var previousStatus = Status;

        if (!approved)
        {
            step.Reject(approverId);
            Status = SalesOrderApprovalStatus.Rejected;
            _history.Add(new ApprovalHistoryEntry(Id, stepNumber, approverId, ApprovalDecision.Rejected, reason, previousStatus, Status));
            MarkUpdated(actorId);
            RaiseDomainEvent(new ApprovalStepDecided(Id, stepNumber, ApprovalDecision.Rejected, approverId));
            RaiseDomainEvent(new SalesOrderApprovalRejected(Id, SalesOrderId, reason ?? "Rejected."));
            return;
        }

        step.Approve(approverId);
        RaiseDomainEvent(new ApprovalStepDecided(Id, stepNumber, ApprovalDecision.Approved, approverId));

        var currentLevelSteps = _steps.Where(s => s.Level == CurrentLevel).ToList();
        if (currentLevelSteps.Any(s => s.Status != ApprovalStepStatus.Approved))
        {
            _history.Add(new ApprovalHistoryEntry(Id, stepNumber, approverId, ApprovalDecision.Approved, reason, previousStatus, previousStatus));
            MarkUpdated(actorId);
            return;
        }

        var nextLevel = _steps.Where(s => s.Level > CurrentLevel).Select(s => (int?)s.Level).Min();
        if (nextLevel is { } level)
        {
            CurrentLevel = level;
            _history.Add(new ApprovalHistoryEntry(Id, stepNumber, approverId, ApprovalDecision.Approved, reason, previousStatus, previousStatus));
            MarkUpdated(actorId);
            RaiseDomainEvent(new SalesOrderApprovalLevelAdvanced(Id, level));
            return;
        }

        Status = SalesOrderApprovalStatus.Approved;
        _history.Add(new ApprovalHistoryEntry(Id, stepNumber, approverId, ApprovalDecision.Approved, reason, previousStatus, Status));
        MarkUpdated(actorId);
        RaiseDomainEvent(new SalesOrderApprovalCompleted(Id, SalesOrderId));
    }

    public void Delegate(int stepNumber, Guid fromApproverId, Guid toApproverId, Guid actorId)
    {
        EnsurePending();
        var step = GetActionableStep(stepNumber);

        step.Delegate(toApproverId);
        _history.Add(new ApprovalHistoryEntry(Id, stepNumber, fromApproverId, ApprovalDecision.Delegated, $"Delegated to {toApproverId}", Status, Status));
        MarkUpdated(actorId);
        RaiseDomainEvent(new ApprovalStepDelegated(Id, stepNumber, fromApproverId, toApproverId));
    }

    /// <summary>Records an escalation notification only - there is no organization-hierarchy service to
    /// compute "the next level up" and no scheduler in this platform to trigger it automatically (same
    /// documented gap as Workflow module's own timeout/escalation processor from Phase 1). An
    /// authorized user/administrator triggers this manually today.</summary>
    public void Escalate(int stepNumber, string? reason, Guid actorId)
    {
        EnsurePending();
        var step = GetActionableStep(stepNumber);

        _history.Add(new ApprovalHistoryEntry(Id, stepNumber, actorId, ApprovalDecision.Escalated, reason, Status, Status));
        MarkUpdated(actorId);
        RaiseDomainEvent(new ApprovalStepEscalated(Id, stepNumber, reason));
        _ = step;
    }

    /// <summary>Manually-triggered (no scheduler exists) - see Escalate's doc comment.</summary>
    public void MarkStepTimedOut(int stepNumber, Guid actorId)
    {
        EnsurePending();
        var step = GetActionableStep(stepNumber);

        _history.Add(new ApprovalHistoryEntry(Id, stepNumber, actorId, ApprovalDecision.TimedOut, "Step timed out.", Status, Status));
        MarkUpdated(actorId);
        RaiseDomainEvent(new ApprovalStepTimedOut(Id, stepNumber));
        _ = step;
    }

    public void Recall(Guid actorId)
    {
        EnsurePending();

        var previousStatus = Status;
        Status = SalesOrderApprovalStatus.Recalled;
        _history.Add(new ApprovalHistoryEntry(Id, null, actorId, ApprovalDecision.Recalled, "Recalled by submitter.", previousStatus, Status));
        MarkUpdated(actorId);
        RaiseDomainEvent(new SalesOrderApprovalRecalled(Id, SalesOrderId));
    }

    /// <summary>"Re-approval after modification" - a Rejected or Recalled approval can be resubmitted
    /// with a freshly-resolved chain (routing may differ if the order's amount/department changed while
    /// it was back in Draft). History from the previous cycle is preserved, not cleared, so the
    /// Approval Timeline shows one continuous story across cycles.</summary>
    public void Resubmit(IReadOnlyCollection<ApprovalStepDefinition> stepDefinitions, Guid actorId)
    {
        if (Status is not (SalesOrderApprovalStatus.Rejected or SalesOrderApprovalStatus.Recalled))
        {
            throw new BusinessRuleViolationException("APPROVAL_INVALID_TRANSITION", "Only a Rejected or Recalled approval can be resubmitted.");
        }

        var previousStatus = Status;
        _steps.Clear();
        BuildSteps(stepDefinitions);
        CurrentLevel = _steps.Min(s => s.Level);
        Status = SalesOrderApprovalStatus.Pending;
        WorkflowInstanceId = null;

        _history.Add(new ApprovalHistoryEntry(Id, null, actorId, ApprovalDecision.Resubmitted, "Resubmitted for approval.", previousStatus, Status));
        MarkUpdated(actorId);
        RaiseDomainEvent(new SalesOrderApprovalResubmitted(Id, SalesOrderId));
    }

    /// <summary>Administrative bypass gated by the `Sales.Order.Override` permission at the API layer -
    /// skips every remaining Pending step and force-concludes the approval.</summary>
    public void Override(bool approved, string reason, Guid actorId)
    {
        EnsurePending();

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("APPROVAL_OVERRIDE_REASON_REQUIRED", "A reason is required to override an approval.");
        }

        foreach (var step in _steps.Where(s => s.Status == ApprovalStepStatus.Pending || s.Status == ApprovalStepStatus.Delegated))
        {
            if (approved)
            {
                step.Approve(actorId);
            }
        }

        var previousStatus = Status;
        Status = approved ? SalesOrderApprovalStatus.Approved : SalesOrderApprovalStatus.Rejected;
        _history.Add(new ApprovalHistoryEntry(Id, null, actorId, ApprovalDecision.Overridden, reason, previousStatus, Status));
        MarkUpdated(actorId);
        RaiseDomainEvent(new SalesOrderApprovalOverridden(Id, SalesOrderId, approved, reason));

        if (approved)
        {
            RaiseDomainEvent(new SalesOrderApprovalCompleted(Id, SalesOrderId));
        }
        else
        {
            RaiseDomainEvent(new SalesOrderApprovalRejected(Id, SalesOrderId, reason));
        }
    }

    private ApprovalStep GetActionableStep(int stepNumber)
    {
        var step = _steps.FirstOrDefault(s => s.StepNumber == stepNumber)
            ?? throw new EntityNotFoundException("ApprovalStep", stepNumber);

        if (step.Level != CurrentLevel)
        {
            throw new BusinessRuleViolationException("APPROVAL_STEP_NOT_ACTIONABLE", $"Step {stepNumber} is not at the current approval level ({CurrentLevel}).");
        }

        if (step.Status is not (ApprovalStepStatus.Pending or ApprovalStepStatus.Delegated))
        {
            throw new BusinessRuleViolationException("APPROVAL_STEP_ALREADY_DECIDED", $"Step {stepNumber} has already been decided.");
        }

        return step;
    }

    private void EnsurePending()
    {
        if (Status != SalesOrderApprovalStatus.Pending)
        {
            throw new BusinessRuleViolationException("APPROVAL_NOT_PENDING", "This approval is no longer pending a decision.");
        }
    }
}
