using ERP.BuildingBlocks.Application.Workflow;
using ERP.SharedKernel.Domain;
using MediatR;
using IPurchaseReturnRepository = global::ERP.Modules.Purchase.Domain.PurchaseReturns.IPurchaseReturnRepository;

namespace ERP.Modules.Purchase.Application.PurchaseReturns.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Purchase Returns. Unlike
/// every prior Purchase workflow-outcome handler, this one never touches Inventory - a final Approved
/// outcome only records the authorization decision (Approve()); physical execution (posting Inventory
/// Issue transactions and transitioning to Returned) happens later, via the distinct
/// CompletePurchaseReturnCommand. A final Rejected outcome transitions straight to Cancelled, the same
/// "no separate Rejected status" reasoning every prior Purchase document applies.
/// </summary>
public sealed class PurchaseReturnWorkflowOutcomeHandler(
    IPurchaseReturnRepository purchaseReturnRepository, IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Purchase.PurchaseReturn";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var purchaseReturn = await purchaseReturnRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (purchaseReturn is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            purchaseReturn.Approve(SystemActorId);
        }
        else
        {
            purchaseReturn.Cancel(SystemActorId);
        }

        purchaseReturnRepository.Update(purchaseReturn);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
