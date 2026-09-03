using ERP.Modules.Finance.Domain.Closing.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Closing;

/// <summary>
/// Aggregate Root. Company-owned, flat - the Year-level structural mirror of <see cref="PeriodClosing"/>,
/// without a per-item checklist collection of its own (docs/specifications/usecases/finance/
/// FinancialClosing.md, Domain Model): Year-End Closing's own readiness is "every Period already went through
/// a PeriodClosing's own Executed PeriodClose," not a second, independent set of checks. One row per attempt
/// to Close or Reopen one FiscalYearId. Reopening a Fiscal Year does not reopen its own Periods (Business
/// Rule 7) - <see cref="FiscalYears.FiscalYear.ReopenYear"/> only ever changes FiscalYearStatus back to Open,
/// every FiscalPeriod's own Status is left exactly as it was.
/// </summary>
public sealed class YearEndClosing : CompanyOwnedAggregateRoot<Guid>
{
    public Guid FiscalYearId { get; private set; }

    public ClosingType ClosingType { get; private set; }

    public ClosingStatus Status { get; private set; }

    public string Reason { get; private set; } = null!;

    public Guid? WorkflowInstanceId { get; private set; }

    public string? RejectionReason { get; private set; }

    private YearEndClosing()
    {
    }

    private YearEndClosing(Guid id, Guid tenantId, Guid companyId, Guid fiscalYearId, ClosingType closingType, string reason, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        FiscalYearId = fiscalYearId;
        ClosingType = closingType;
        Reason = reason;
        Status = ClosingStatus.Draft;
        MarkCreated(createdBy);
    }

    /// <summary>Persists the Draft row - readiness (every Period already Executed a PeriodClose) is validated
    /// by the Application layer at Create time (RunClosingReadinessQuery-equivalent for the Year level); this
    /// factory only enforces its own internal invariants (Lifecycle - Draft).</summary>
    public static YearEndClosing Create(Guid tenantId, Guid companyId, Guid fiscalYearId, ClosingType closingType, string reason, Guid createdBy)
    {
        if (closingType is not (ClosingType.YearClose or ClosingType.YearReopen))
        {
            throw new DomainException("YEAR_END_CLOSING_TYPE_INVALID", "A Year-End Closing's own Closing Type must be YearClose or YearReopen.");
        }

        if (fiscalYearId == Guid.Empty)
        {
            throw new DomainException("YEAR_END_CLOSING_FISCAL_YEAR_REQUIRED", "A Fiscal Year is required.");
        }

        RequireField(reason, "YEAR_END_CLOSING_REASON_REQUIRED", "A Closing/Reopen Reason is required.");

        var yearEndClosing = new YearEndClosing(Guid.NewGuid(), tenantId, companyId, fiscalYearId, closingType, reason.Trim(), createdBy);

        yearEndClosing.RaiseDomainEvent(new YearEndClosingCreated(yearEndClosing.Id, tenantId, companyId, fiscalYearId, closingType));

        return yearEndClosing;
    }

    /// <summary>Draft -> PendingApproval. Business Rule 6: FiscalYear.PrepareClosing's own guards
    /// (FISCAL_YEAR_HAS_OPEN_PERIODS/FISCAL_YEAR_HAS_DRAFT_ENTRIES) are re-checked at Execute, not duplicated
    /// here - Periods can still change state between Submit and Approval. YEAR_END_CLOSING_ALREADY_PENDING is
    /// the Application layer's own responsibility (IYearEndClosingRepository sibling-row check).</summary>
    public void Submit(Guid actorId)
    {
        if (Status != ClosingStatus.Draft)
        {
            throw new BusinessRuleViolationException("YEAR_END_CLOSING_INVALID_TRANSITION", "Only a Draft Year-End Closing can be Submitted.");
        }

        Status = ClosingStatus.PendingApproval;
        MarkUpdated(actorId);
    }

    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != ClosingStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "YEAR_END_CLOSING_INVALID_TRANSITION", "A Workflow Instance can only be attached while PendingApproval.");
        }

        if (workflowInstanceId == Guid.Empty)
        {
            throw new DomainException("YEAR_END_CLOSING_WORKFLOW_INSTANCE_REQUIRED", "A Workflow Instance reference is required.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new YearEndClosingSubmitted(Id, workflowInstanceId));
    }

    public void Approve(Guid actorId)
    {
        if (Status != ClosingStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "YEAR_END_CLOSING_INVALID_TRANSITION", "Only a PendingApproval Year-End Closing can be Approved.");
        }

        Status = ClosingStatus.Approved;
        MarkUpdated(actorId);
        RaiseDomainEvent(new YearEndClosingApproved(Id));
    }

    /// <summary>Approved -> Executed (terminal, Business Rule 3) - called only by
    /// YearEndClosingWorkflowOutcomeHandler after it has already called FiscalYear.PrepareClosing +
    /// CompleteYearEndClosing (YearClose) or ReopenYear (YearReopen); this method itself never calls
    /// FiscalYear.</summary>
    public void Execute(Guid actorId)
    {
        if (Status != ClosingStatus.Approved)
        {
            throw new BusinessRuleViolationException("YEAR_END_CLOSING_INVALID_TRANSITION", "Only an Approved Year-End Closing can be Executed.");
        }

        Status = ClosingStatus.Executed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new YearEndClosingExecuted(Id, FiscalYearId, ClosingType));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != ClosingStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "YEAR_END_CLOSING_INVALID_TRANSITION", "Only a PendingApproval Year-End Closing can be Rejected.");
        }

        RequireField(reason, "YEAR_END_CLOSING_REJECTION_REASON_REQUIRED", "A Rejection Reason is required.");

        RejectionReason = reason.Trim();
        Status = ClosingStatus.Rejected;
        MarkUpdated(actorId);
        RaiseDomainEvent(new YearEndClosingRejected(Id, RejectionReason));
    }

    private static void RequireField(string value, string errorCode, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(errorCode, message);
        }
    }
}
