using ERP.Modules.Inventory.Domain.CycleCounts.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.CycleCounts;

/// <summary>
/// Aggregate Root. A planned physical stock count exercise for a single Warehouse - owns a collection of
/// CycleCountTask entities, one per (Product, Lot) pair being counted. See
/// docs/specifications/usecases/inventory/CycleCount.md for the full business-rule source.
///
/// "Cycle Count shall never modify stock directly" is enforced structurally: this aggregate has no
/// knowledge of StockItem at all. Complete() only transitions this aggregate's own Status - the Application
/// layer's CompleteCycleCountPlanCommandHandler is the one place that reads this Plan's Tasks and calls
/// IInventoryPostingService.PostAdjustmentAsync per non-zero-variance Task, exactly mirroring how
/// CompletePurchaseReturnCommandHandler orchestrates PostIssueAsync outside the PurchaseReturn aggregate
/// itself.
///
/// Mirrors PurchaseReturn's own shape (private ctor + Create() factory, one DomainEvent per transition,
/// Tasks populated once at Create) and deliberately separates Workflow approval (Approve()) from physical
/// execution (Complete(), called only by a distinct command, never automatically from the Workflow
/// outcome) - the same structural choice PurchaseReturn already established for exactly the same reason
/// (posting an Inventory-affecting transaction is a distinct, explicit, later action).
/// </summary>
public sealed class CycleCountPlan : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<CycleCountTask> _tasks = [];

    public string Code { get; private set; } = null!;

    public Guid WarehouseId { get; private set; }

    public DateOnly PlanDate { get; private set; }

    public Guid PlannedBy { get; private set; }

    public string PlannedByName { get; private set; } = null!;

    public string? Remark { get; private set; }

    public CycleCountPlanStatus Status { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public IReadOnlyCollection<CycleCountTask> Tasks => _tasks.AsReadOnly();

    private CycleCountPlan()
    {
    }

    private CycleCountPlan(
        Guid id, Guid tenantId, Guid companyId, string code, Guid warehouseId, DateOnly planDate, Guid plannedBy,
        string plannedByName, string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        WarehouseId = warehouseId;
        PlanDate = planDate;
        PlannedBy = plannedBy;
        PlannedByName = plannedByName;
        Remark = remark;
        Status = CycleCountPlanStatus.Draft;
        MarkCreated(createdBy);
    }

    public static CycleCountPlan Create(
        Guid tenantId, Guid companyId, string code, Guid warehouseId, DateOnly planDate, Guid plannedBy,
        string plannedByName, string? remark, IReadOnlyCollection<CycleCountTaskInput> tasks, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("CYCLE_COUNT_PLAN_CODE_REQUIRED", "Cycle Count Plan code is required.");
        }

        if (warehouseId == Guid.Empty)
        {
            throw new DomainException("CYCLE_COUNT_PLAN_WAREHOUSE_REQUIRED", "A Warehouse is required.");
        }

        if (tasks.Count == 0)
        {
            throw new BusinessRuleViolationException("CYCLE_COUNT_PLAN_NO_TASKS", "A Cycle Count Plan requires at least one Task.");
        }

        var plan = new CycleCountPlan(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), warehouseId, planDate, plannedBy,
            plannedByName, remark?.Trim(), createdBy);

        foreach (var task in tasks)
        {
            plan._tasks.Add(new CycleCountTask(plan.Id, task.ProductId, task.LotNumber, task.BatchNumber, task.SystemQuantity, task.Remark));
        }

        plan.RaiseDomainEvent(new CycleCountPlanCreated(plan.Id, tenantId, companyId, plan.Code, warehouseId));

        return plan;
    }

    /// <summary>Only valid while Draft - delegates to the matching Task's own guard.</summary>
    public void RecordTaskCount(Guid taskId, decimal countedQuantity, string? remark)
    {
        EnsureDraft();
        FindTask(taskId).RecordCount(countedQuantity, remark);
    }

    /// <summary>Only valid while Draft - delegates to the matching Task's own guard.</summary>
    public void RequestTaskRecount(Guid taskId)
    {
        EnsureDraft();
        FindTask(taskId).RequestRecount();
    }

    /// <summary>Requires every Task to already be Counted - a Plan with any Pending Task cannot be
    /// submitted.</summary>
    public void Submit(Guid actorId)
    {
        EnsureDraft();

        if (_tasks.Any(t => t.Status != CycleCountTaskStatus.Counted))
        {
            throw new BusinessRuleViolationException("CYCLE_COUNT_TASKS_INCOMPLETE", "Every Task must be counted before the Plan can be submitted.");
        }

        Status = CycleCountPlanStatus.Submitted;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CycleCountPlanSubmitted(Id));
    }

    /// <summary>Called by the Application layer immediately after Submit() once the Workflow module has
    /// accepted the approval request.</summary>
    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != CycleCountPlanStatus.Submitted)
        {
            throw new BusinessRuleViolationException("CYCLE_COUNT_PLAN_INVALID_TRANSITION", "A workflow instance can only be attached to a Submitted Cycle Count Plan.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
    }

    /// <summary>Never invoked directly from the API - applied only by CycleCountWorkflowOutcomeHandler on a
    /// final Approved outcome. Never touches Inventory - purely the authorization decision. Physical
    /// execution (posting Inventory Adjustments) is the distinct, later Complete() action.</summary>
    public void Approve(Guid actorId)
    {
        if (Status != CycleCountPlanStatus.Submitted)
        {
            throw new BusinessRuleViolationException("CYCLE_COUNT_PLAN_INVALID_TRANSITION", "Only a Submitted Cycle Count Plan can be approved.");
        }

        Status = CycleCountPlanStatus.Approved;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CycleCountPlanApproved(Id));
    }

    /// <summary>Called only by CompleteCycleCountPlanCommandHandler, and only after every non-zero-variance
    /// Task has already been successfully posted to Inventory as an Adjustment (Application layer
    /// orchestration - this aggregate has no knowledge of Inventory at all).</summary>
    public void Complete(Guid actorId)
    {
        if (Status != CycleCountPlanStatus.Approved)
        {
            throw new BusinessRuleViolationException("CYCLE_COUNT_PLAN_INVALID_TRANSITION", "Only an Approved Cycle Count Plan can be completed.");
        }

        Status = CycleCountPlanStatus.Completed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CycleCountPlanCompleted(Id, TenantId, PlannedBy));
    }

    /// <summary>Available from Draft, Submitted, or Approved - never once Completed, since stock has
    /// already been adjusted at that point (mirrors PurchaseReturn's own Cancel-through-Approved
    /// reasoning).</summary>
    public void Cancel(Guid actorId)
    {
        if (Status is not (CycleCountPlanStatus.Draft or CycleCountPlanStatus.Submitted or CycleCountPlanStatus.Approved))
        {
            throw new BusinessRuleViolationException("CYCLE_COUNT_PLAN_INVALID_TRANSITION", "Only a Draft, Submitted, or Approved Cycle Count Plan can be cancelled.");
        }

        Status = CycleCountPlanStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CycleCountPlanCancelled(Id, TenantId, PlannedBy));
    }

    private CycleCountTask FindTask(Guid taskId) =>
        _tasks.FirstOrDefault(t => t.Id == taskId)
            ?? throw new EntityNotFoundException("CycleCountTask", taskId);

    private void EnsureDraft()
    {
        if (Status != CycleCountPlanStatus.Draft)
        {
            throw new BusinessRuleViolationException("CYCLE_COUNT_PLAN_NOT_EDITABLE", "Only a Draft Cycle Count Plan can be edited.");
        }
    }
}
