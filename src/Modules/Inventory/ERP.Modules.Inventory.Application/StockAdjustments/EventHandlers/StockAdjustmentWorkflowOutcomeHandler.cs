using ERP.BuildingBlocks.Application.Workflow;
using ERP.SharedKernel.Domain;
using MediatR;
using IStockAdjustmentRepository = global::ERP.Modules.Inventory.Domain.StockAdjustments.IStockAdjustmentRepository;

namespace ERP.Modules.Inventory.Application.StockAdjustments.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Stock Adjustments. A final
/// Approved outcome only records the authorization decision (Approve()) - it never touches Inventory;
/// physical execution (posting Inventory Adjustments and transitioning to Completed) happens later, via the
/// distinct CompleteStockAdjustmentCommand. A final Rejected outcome transitions straight to Cancelled, the
/// same "no separate Rejected status" reasoning every prior workflow-outcome handler in this platform
/// applies. Mirrors CycleCountWorkflowOutcomeHandler exactly.
/// </summary>
public sealed class StockAdjustmentWorkflowOutcomeHandler(
    IStockAdjustmentRepository adjustmentRepository, IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Inventory.StockAdjustment";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var adjustment = await adjustmentRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (adjustment is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            adjustment.Approve(SystemActorId);
        }
        else
        {
            adjustment.Cancel(SystemActorId);
        }

        adjustmentRepository.Update(adjustment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
