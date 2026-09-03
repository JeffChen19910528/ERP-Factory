using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.SalesOrderApprovals;

/// <summary>
/// Child entity - one required approval within the chain. Steps sharing the same `Level` form a
/// parallel group (all must reach Approved before the chain advances). `AssignedApproverId` is
/// nullable because the chain is resolved by role, not by a specific person, until either someone
/// acts (any user holding `ApproverRole`) or the step is explicitly Delegated to a specific approver.
/// </summary>
public sealed class ApprovalStep : Entity<Guid>
{
    public Guid SalesOrderApprovalId { get; private set; }

    public int StepNumber { get; private set; }

    public int Level { get; private set; }

    public string ApproverRole { get; private set; } = null!;

    public ApprovalStepStatus Status { get; private set; }

    public Guid? AssignedApproverId { get; private set; }

    public Guid? DecidedByApproverId { get; private set; }

    public DateTimeOffset? DueAt { get; private set; }

    private ApprovalStep()
    {
    }

    internal ApprovalStep(Guid salesOrderApprovalId, int stepNumber, int level, string approverRole, DateTimeOffset? dueAt)
        : base(Guid.NewGuid())
    {
        SalesOrderApprovalId = salesOrderApprovalId;
        StepNumber = stepNumber;
        Level = level;
        ApproverRole = approverRole;
        Status = ApprovalStepStatus.Pending;
        DueAt = dueAt;
    }

    internal void Approve(Guid approverId)
    {
        Status = ApprovalStepStatus.Approved;
        DecidedByApproverId = approverId;
    }

    internal void Reject(Guid approverId)
    {
        Status = ApprovalStepStatus.Rejected;
        DecidedByApproverId = approverId;
    }

    internal void Delegate(Guid toApproverId)
    {
        Status = ApprovalStepStatus.Delegated;
        AssignedApproverId = toApproverId;
    }

    /// <summary>Resets a decided step back to Pending for a fresh approval cycle (re-approval after
    /// modification) while the step definition itself (role/level) is unchanged.</summary>
    internal void ResetForResubmission()
    {
        Status = ApprovalStepStatus.Pending;
        DecidedByApproverId = null;
    }
}
