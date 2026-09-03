using ERP.Modules.Finance.Domain.Closing.Events;
using ERP.Modules.Finance.Domain.FiscalYears;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Closing;

/// <summary>
/// Aggregate Root. Company-owned, header + owned <see cref="ClosingChecklistItem"/>[] - one row per attempt to
/// Close or Reopen one FiscalPeriodId, never a single mutable "the period's own closing state" record
/// (docs/specifications/usecases/finance/FinancialClosing.md, Domain Model). Neither this aggregate nor
/// YearEndClosing owns a Journal Entry, a Voucher, or a balance - both only ever reference a FiscalPeriod/
/// FiscalYear by id and, once Approved, the *existing* FiscalYear methods are called by
/// PeriodClosingWorkflowOutcomeHandler exclusively (this aggregate's own Execute only marks its own record,
/// it never calls FiscalYear itself). Operator/Timestamp are not separate fields - CreatedBy/UpdatedBy and
/// CreatedAt/UpdatedAt (already provided by CompanyOwnedAggregateRoot) are the Closing Operator/Timestamp per
/// this platform's own audit-column convention.
/// </summary>
public sealed class PeriodClosing : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<ClosingChecklistItem> _checklist = [];

    public Guid FiscalPeriodId { get; private set; }

    public Guid FiscalYearId { get; private set; }

    public ClosingType ClosingType { get; private set; }

    public ClosingStatus Status { get; private set; }

    public string Reason { get; private set; } = null!;

    public Guid? WorkflowInstanceId { get; private set; }

    public string? RejectionReason { get; private set; }

    public IReadOnlyCollection<ClosingChecklistItem> Checklist => _checklist.AsReadOnly();

    /// <summary>Computed: any owned Checklist item with Result = Failed and OverrideJustification set
    /// (Business Rule 4) - flags an override on every read so an Approver/Auditor never has to open the full
    /// Checklist to notice one exists.</summary>
    public bool HasExceptions => _checklist.Any(i => i.Result == ClosingChecklistResult.Failed && i.OverrideJustification is not null);

    private PeriodClosing()
    {
    }

    private PeriodClosing(
        Guid id, Guid tenantId, Guid companyId, Guid fiscalPeriodId, Guid fiscalYearId, ClosingType closingType, string reason, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        FiscalPeriodId = fiscalPeriodId;
        FiscalYearId = fiscalYearId;
        ClosingType = closingType;
        Reason = reason;
        Status = ClosingStatus.Draft;
        MarkCreated(createdBy);
    }

    /// <summary>Persists the Draft snapshot with its Checklist items - the Checklist itself is computed by the
    /// Application layer's ClosingReadinessService and passed in as already-built (ItemType, Result, Detail)
    /// tuples, since this Domain layer cannot query repositories (Lifecycle - Draft).</summary>
    public static PeriodClosing Create(
        Guid tenantId, Guid companyId, Guid fiscalPeriodId, Guid fiscalYearId, ClosingType closingType, string reason,
        IReadOnlyList<(ClosingChecklistItemType ItemType, ClosingChecklistResult Result, string Detail)> checklistItems, Guid createdBy)
    {
        if (closingType is not (ClosingType.PeriodClose or ClosingType.PeriodReopen))
        {
            throw new DomainException("PERIOD_CLOSING_TYPE_INVALID", "A Period Closing's own Closing Type must be PeriodClose or PeriodReopen.");
        }

        if (fiscalPeriodId == Guid.Empty)
        {
            throw new DomainException("PERIOD_CLOSING_FISCAL_PERIOD_REQUIRED", "A Fiscal Period is required.");
        }

        if (fiscalYearId == Guid.Empty)
        {
            throw new DomainException("PERIOD_CLOSING_FISCAL_YEAR_REQUIRED", "A Fiscal Year is required.");
        }

        RequireField(reason, "PERIOD_CLOSING_REASON_REQUIRED", "A Closing/Reopen Reason is required.");

        var periodClosing = new PeriodClosing(
            Guid.NewGuid(), tenantId, companyId, fiscalPeriodId, fiscalYearId, closingType, reason.Trim(), createdBy);

        foreach (var item in checklistItems)
        {
            periodClosing._checklist.Add(new ClosingChecklistItem(periodClosing.Id, item.ItemType, item.Result, item.Detail));
        }

        periodClosing.RaiseDomainEvent(new PeriodClosingCreated(periodClosing.Id, tenantId, companyId, fiscalPeriodId, closingType));

        return periodClosing;
    }

    /// <summary>PERIOD_CLOSING_OVERRIDE_ON_NON_FAILED_ITEM guarded by the owned item itself - only callable
    /// while Draft, before Submit locks the snapshot (Domain Model, "never recomputed after
    /// PendingApproval").</summary>
    public void ApplyChecklistOverride(Guid checklistItemId, string overrideJustification, Guid actorId)
    {
        if (Status != ClosingStatus.Draft)
        {
            throw new BusinessRuleViolationException(
                "PERIOD_CLOSING_INVALID_TRANSITION", "A Checklist Override can only be applied while the Period Closing is Draft.");
        }

        var item = _checklist.FirstOrDefault(i => i.Id == checklistItemId)
            ?? throw new EntityNotFoundException("ClosingChecklistItem", checklistItemId);

        item.ApplyOverride(overrideJustification);
        MarkUpdated(actorId);
    }

    /// <summary>Draft -> PendingApproval (Lifecycle). Requires every Checklist item Passed/NotApplicable, or
    /// Failed with an explicit OverrideJustification (Business Rule 4, PERIOD_CLOSING_UNRESOLVED_EXCEPTIONS).
    /// <paramref name="currentFiscalPeriodStatus"/> is the Application layer's own resolved, current status of
    /// the targeted FiscalPeriod (via IFiscalYearRepository) - Business Rule 5/Edge Cases: Open or Locked are
    /// both valid predecessors for a PeriodClose attempt (only already-Closed is rejected,
    /// FISCAL_PERIOD_NOT_OPEN_FOR_CLOSING, mirroring FiscalPeriod.Close's own guard exactly); Closed or Locked
    /// are both valid predecessors for a PeriodReopen attempt (only already-Open is rejected,
    /// FISCAL_PERIOD_NOT_CLOSED_FOR_REOPENING, mirroring FiscalPeriod.Reopen's own guard exactly).
    /// PERIOD_CLOSING_ALREADY_PENDING is the Application layer's own responsibility (it alone can query sibling
    /// PeriodClosing rows via IPeriodClosingRepository, Business Rule 2/9).</summary>
    public void Submit(FiscalPeriodStatus currentFiscalPeriodStatus, Guid actorId)
    {
        if (Status != ClosingStatus.Draft)
        {
            throw new BusinessRuleViolationException("PERIOD_CLOSING_INVALID_TRANSITION", "Only a Draft Period Closing can be Submitted.");
        }

        if (_checklist.Any(i => i.Result == ClosingChecklistResult.Failed && i.OverrideJustification is null))
        {
            throw new BusinessRuleViolationException(
                "PERIOD_CLOSING_UNRESOLVED_EXCEPTIONS",
                "Every Checklist item must be Passed/NotApplicable, or Failed with an explicit Override Justification, before Submit.");
        }

        if (ClosingType == ClosingType.PeriodClose && currentFiscalPeriodStatus == FiscalPeriodStatus.Closed)
        {
            throw new BusinessRuleViolationException(
                "FISCAL_PERIOD_NOT_OPEN_FOR_CLOSING", "The targeted Fiscal Period is already Closed - a new PeriodClose attempt is not valid.");
        }

        if (ClosingType == ClosingType.PeriodReopen && currentFiscalPeriodStatus == FiscalPeriodStatus.Open)
        {
            throw new BusinessRuleViolationException(
                "FISCAL_PERIOD_NOT_CLOSED_FOR_REOPENING", "The targeted Fiscal Period is already Open - a PeriodReopen attempt is not valid.");
        }

        Status = ClosingStatus.PendingApproval;
        MarkUpdated(actorId);
    }

    /// <summary>Shared by both PeriodClose Submit and PeriodReopen Submit - a new WorkflowInstanceId each time
    /// (Domain Model, mirrors FixedAsset.AttachWorkflowInstance).</summary>
    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != ClosingStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "PERIOD_CLOSING_INVALID_TRANSITION", "A Workflow Instance can only be attached while PendingApproval.");
        }

        if (workflowInstanceId == Guid.Empty)
        {
            throw new DomainException("PERIOD_CLOSING_WORKFLOW_INSTANCE_REQUIRED", "A Workflow Instance reference is required.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PeriodClosingSubmitted(Id, workflowInstanceId));
    }

    /// <summary>PendingApproval -> Approved - an intermediate marker set by
    /// PeriodClosingWorkflowOutcomeHandler immediately before it calls the actual FiscalYear.CloseFiscalPeriod/
    /// ReopenFiscalPeriod, then Execute (Lifecycle).</summary>
    public void Approve(Guid actorId)
    {
        if (Status != ClosingStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("PERIOD_CLOSING_INVALID_TRANSITION", "Only a PendingApproval Period Closing can be Approved.");
        }

        Status = ClosingStatus.Approved;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PeriodClosingApproved(Id));
    }

    /// <summary>Approved -> Executed (Business Rule 3: terminal for this row) - called only by
    /// PeriodClosingWorkflowOutcomeHandler after it has already performed the actual
    /// FiscalYear.CloseFiscalPeriod/ReopenFiscalPeriod call; this method itself never calls FiscalYear
    /// (Lifecycle - Execute).</summary>
    public void Execute(Guid actorId)
    {
        if (Status != ClosingStatus.Approved)
        {
            throw new BusinessRuleViolationException("PERIOD_CLOSING_INVALID_TRANSITION", "Only an Approved Period Closing can be Executed.");
        }

        Status = ClosingStatus.Executed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PeriodClosingExecuted(Id, FiscalPeriodId, ClosingType));
    }

    /// <summary>PendingApproval -> Rejected (terminal, Business Rule 3) - a no-op on FiscalPeriod/FiscalYear,
    /// nothing was ever mutated before Executed (Lifecycle).</summary>
    public void Reject(string reason, Guid actorId)
    {
        if (Status != ClosingStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("PERIOD_CLOSING_INVALID_TRANSITION", "Only a PendingApproval Period Closing can be Rejected.");
        }

        RequireField(reason, "PERIOD_CLOSING_REJECTION_REASON_REQUIRED", "A Rejection Reason is required.");

        RejectionReason = reason.Trim();
        Status = ClosingStatus.Rejected;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PeriodClosingRejected(Id, RejectionReason));
    }

    private static void RequireField(string value, string errorCode, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(errorCode, message);
        }
    }
}
