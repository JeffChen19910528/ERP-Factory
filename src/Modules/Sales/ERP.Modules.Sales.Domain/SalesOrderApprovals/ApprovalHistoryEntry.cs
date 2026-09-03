using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.SalesOrderApprovals;

/// <summary>
/// Child entity - one immutable, append-only audit record. Stores exactly what CLAUDE.md's Audit
/// Rules and this feature's own Audit requirement call for: Approver, Decision, Reason, Timestamp,
/// Previous Status, New Status. Never updated or removed once written.
/// </summary>
public sealed class ApprovalHistoryEntry : Entity<Guid>
{
    public Guid SalesOrderApprovalId { get; private set; }

    public int? StepNumber { get; private set; }

    public Guid ApproverId { get; private set; }

    public ApprovalDecision Decision { get; private set; }

    public string? Reason { get; private set; }

    public DateTimeOffset DecidedAt { get; private set; }

    public SalesOrderApprovalStatus PreviousStatus { get; private set; }

    public SalesOrderApprovalStatus NewStatus { get; private set; }

    private ApprovalHistoryEntry()
    {
    }

    internal ApprovalHistoryEntry(
        Guid salesOrderApprovalId, int? stepNumber, Guid approverId, ApprovalDecision decision, string? reason,
        SalesOrderApprovalStatus previousStatus, SalesOrderApprovalStatus newStatus)
        : base(Guid.NewGuid())
    {
        SalesOrderApprovalId = salesOrderApprovalId;
        StepNumber = stepNumber;
        ApproverId = approverId;
        Decision = decision;
        Reason = reason;
        DecidedAt = DateTimeOffset.UtcNow;
        PreviousStatus = previousStatus;
        NewStatus = newStatus;
    }
}
