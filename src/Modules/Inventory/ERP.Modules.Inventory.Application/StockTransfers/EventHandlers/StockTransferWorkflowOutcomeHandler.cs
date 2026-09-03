using ERP.BuildingBlocks.Application.Workflow;
using ERP.SharedKernel.Domain;
using MediatR;
using IStockTransferRepository = global::ERP.Modules.Inventory.Domain.StockTransfers.IStockTransferRepository;

namespace ERP.Modules.Inventory.Application.StockTransfers.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Stock Transfers. A final
/// Approved outcome only records the authorization decision (Approve()) - it never touches Inventory;
/// physical execution (posting Issue+Receipt transactions and transitioning to Completed) happens later,
/// via the distinct CompleteStockTransferCommand. A final Rejected outcome transitions straight to
/// Cancelled. Mirrors StockAdjustmentWorkflowOutcomeHandler/CycleCountWorkflowOutcomeHandler exactly.
/// </summary>
public sealed class StockTransferWorkflowOutcomeHandler(
    IStockTransferRepository transferRepository, IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Inventory.StockTransfer";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var transfer = await transferRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (transfer is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            transfer.Approve(SystemActorId);
        }
        else
        {
            transfer.Cancel(SystemActorId);
        }

        transferRepository.Update(transfer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
