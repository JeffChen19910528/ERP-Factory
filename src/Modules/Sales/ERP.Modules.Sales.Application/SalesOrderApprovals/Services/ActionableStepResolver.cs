using ERP.SharedKernel.Exceptions;
using ApprovalStepStatus = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.ApprovalStepStatus;
using SalesOrderApprovalAggregate = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.SalesOrderApproval;

namespace ERP.Modules.Sales.Application.SalesOrderApprovals.Services;

/// <summary>Shared by Approve/Reject/Delegate/Escalate command handlers - resolves which step a caller
/// meant when they did not supply an explicit StepNumber (only valid when exactly one step is
/// actionable at the chain's current level; a parallel group requires the caller to be explicit).</summary>
internal static class ActionableStepResolver
{
    public static int ResolveSingleActionableStep(SalesOrderApprovalAggregate approval)
    {
        var actionable = approval.Steps
            .Where(s => s.Level == approval.CurrentLevel && s.Status is ApprovalStepStatus.Pending or ApprovalStepStatus.Delegated)
            .ToList();

        if (actionable.Count != 1)
        {
            throw new DomainException(
                "APPROVAL_STEP_NUMBER_REQUIRED",
                $"There are {actionable.Count} actionable steps at level {approval.CurrentLevel}; specify StepNumber explicitly.");
        }

        return actionable[0].StepNumber;
    }
}
