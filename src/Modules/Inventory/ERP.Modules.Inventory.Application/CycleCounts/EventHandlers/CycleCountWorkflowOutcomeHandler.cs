using ERP.BuildingBlocks.Application.Workflow;
using ERP.SharedKernel.Domain;
using MediatR;
using ICycleCountPlanRepository = global::ERP.Modules.Inventory.Domain.CycleCounts.ICycleCountPlanRepository;

namespace ERP.Modules.Inventory.Application.CycleCounts.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Cycle Count Plans. A final
/// Approved outcome only records the authorization decision (Approve()) - it never touches Inventory;
/// physical execution (posting Inventory Adjustments and transitioning to Completed) happens later, via the
/// distinct CompleteCycleCountPlanCommand. A final Rejected outcome transitions straight to Cancelled, the
/// same "no separate Rejected status" reasoning every prior workflow-outcome handler in this platform
/// applies. Mirrors PurchaseReturnWorkflowOutcomeHandler exactly.
/// </summary>
public sealed class CycleCountWorkflowOutcomeHandler(
    ICycleCountPlanRepository planRepository, IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Inventory.CycleCount";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var plan = await planRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (plan is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            plan.Approve(SystemActorId);
        }
        else
        {
            plan.Cancel(SystemActorId);
        }

        planRepository.Update(plan);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
