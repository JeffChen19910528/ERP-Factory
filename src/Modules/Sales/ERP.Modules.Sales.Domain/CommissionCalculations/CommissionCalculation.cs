using ERP.Modules.Sales.Domain.CommissionCalculations.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Domain.CommissionCalculations;

/// <summary>
/// Aggregate Root - the computed, one-per-Sales-Order fact of "this Salesperson earned this much
/// commission on this order", per docs/specifications/usecases/sales/Commission.md. Created exclusively
/// by SalesOrderClosedCommissionHandler reacting to SalesOrderClosed (never created directly by an
/// administrator/API caller - there is deliberately no "Create" command/endpoint) once Rule Engine's
/// EvaluateRulesQuery (via ICommissionRuleEngineService, Category "Sales.Commission") has resolved a
/// winning CommissionPlan/tier set for the order's SalespersonId/OrderTotal. If no CommissionPlan
/// matches, no CommissionCalculation is created at all - this is the expected "no commission earned"
/// case, not an error (see SalesOrderClosedCommissionHandler's own doc comment).
///
/// Deliberately a separate Aggregate Root from CommissionPlan (not a child entity) because the two have
/// genuinely independent lifecycles: a Plan is long-lived administrative configuration edited over
/// months, while a Calculation is an immutable-except-for-its-own-Status fact created once per order and
/// never edited, only approved/rejected/settled/voided - see Sales/README.md's Commission section for
/// the full two-aggregate rationale.
/// </summary>
public sealed class CommissionCalculation : CompanyOwnedAggregateRoot<Guid>
{
    public Guid SalesOrderId { get; private set; }

    /// <summary>Opaque identifier - no existence validation, see CommissionPlan.cs's own doc comment
    /// (HR/Employee does not exist yet, Phase 9).</summary>
    public Guid SalespersonId { get; private set; }

    public Guid CommissionPlanId { get; private set; }

    /// <summary>Snapshot of the Sales Order's TotalAmount at calculation time (the order itself may
    /// still change after Close in ways unrelated to Commission's own scope - this Calculation's
    /// ComputedAmount must never silently drift if that ever happened).</summary>
    public decimal OrderTotal { get; private set; }

    public decimal ComputedAmount { get; private set; }

    public CommissionCalculationStatus Status { get; private set; }

    public string? RejectionReason { get; private set; }

    public string? VoidReason { get; private set; }

    private CommissionCalculation()
    {
    }

    private CommissionCalculation(
        Guid id, Guid tenantId, Guid companyId, Guid salesOrderId, Guid salespersonId, Guid commissionPlanId,
        decimal orderTotal, decimal computedAmount, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        SalesOrderId = salesOrderId;
        SalespersonId = salespersonId;
        CommissionPlanId = commissionPlanId;
        OrderTotal = orderTotal;
        ComputedAmount = computedAmount;
        Status = CommissionCalculationStatus.Pending;
        MarkCreated(createdBy);
    }

    public static CommissionCalculation Create(
        Guid tenantId, Guid companyId, Guid salesOrderId, Guid salespersonId, Guid commissionPlanId,
        decimal orderTotal, decimal computedAmount, Guid createdBy)
    {
        if (orderTotal < 0)
        {
            throw new DomainException("COMMISSION_CALCULATION_ORDER_TOTAL_INVALID", "OrderTotal cannot be negative.");
        }

        if (computedAmount < 0)
        {
            throw new DomainException("COMMISSION_CALCULATION_COMPUTED_AMOUNT_INVALID", "ComputedAmount cannot be negative.");
        }

        var calculation = new CommissionCalculation(
            Guid.NewGuid(), tenantId, companyId, salesOrderId, salespersonId, commissionPlanId, orderTotal, computedAmount, createdBy);

        calculation.RaiseDomainEvent(new CommissionCalculationCreated(
            calculation.Id, tenantId, companyId, salesOrderId, salespersonId, commissionPlanId, computedAmount));

        return calculation;
    }

    /// <summary>The sales-manager review step Commission.md's Business Rules call for: a direct,
    /// permission-gated status change (Sales.CommissionCalculation.Approve) rather than full Workflow-
    /// module integration - see Sales/README.md's Commission section for why (in short: a single
    /// reviewer approving/rejecting one computed fact has no branching/parallel/sequential approval
    /// chain to model, unlike Quotation/SalesReturn/InvoiceRequest's own multi-step approvals).</summary>
    public void Approve(Guid actorId)
    {
        if (Status != CommissionCalculationStatus.Pending)
        {
            throw new BusinessRuleViolationException("COMMISSION_CALCULATION_INVALID_TRANSITION", "Only a Pending commission calculation can be approved.");
        }

        Status = CommissionCalculationStatus.Approved;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CommissionCalculationApproved(Id, ComputedAmount));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != CommissionCalculationStatus.Pending)
        {
            throw new BusinessRuleViolationException("COMMISSION_CALCULATION_INVALID_TRANSITION", "Only a Pending commission calculation can be rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("COMMISSION_CALCULATION_REJECTION_REASON_REQUIRED", "A rejection reason is required.");
        }

        RejectionReason = reason.Trim();
        Status = CommissionCalculationStatus.Rejected;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CommissionCalculationRejected(Id, RejectionReason));
    }

    /// <summary>Commission's own scope stops here - "Approved, ready for Finance to pay" (Commission.md's
    /// Business Rules). Settle is a record-keeping marker that Finance's own not-yet-existing AP/payroll
    /// posting (Phase 7) has actually paid this commission; Commission itself never posts a payment.</summary>
    public void Settle(Guid actorId)
    {
        if (Status != CommissionCalculationStatus.Approved)
        {
            throw new BusinessRuleViolationException("COMMISSION_CALCULATION_INVALID_TRANSITION", "Only an Approved commission calculation can be settled.");
        }

        Status = CommissionCalculationStatus.Settled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CommissionCalculationSettled(Id));
    }

    /// <summary>Administrative override for a Pending or Approved calculation that must no longer stand
    /// (e.g. the source Sales Order was later cancelled/returned) - distinct from Reject, which is only
    /// available pre-approval. A Settled calculation cannot be Voided (it has already been recorded as
    /// paid by Finance; correcting it is Finance's own reversal process, out of Commission's scope).</summary>
    public void Void(string reason, Guid actorId)
    {
        if (Status is not (CommissionCalculationStatus.Pending or CommissionCalculationStatus.Approved))
        {
            throw new BusinessRuleViolationException("COMMISSION_CALCULATION_INVALID_TRANSITION", "Only a Pending or Approved commission calculation can be voided.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("COMMISSION_CALCULATION_VOID_REASON_REQUIRED", "A void reason is required.");
        }

        VoidReason = reason.Trim();
        Status = CommissionCalculationStatus.Voided;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CommissionCalculationVoided(Id, VoidReason));
    }
}
