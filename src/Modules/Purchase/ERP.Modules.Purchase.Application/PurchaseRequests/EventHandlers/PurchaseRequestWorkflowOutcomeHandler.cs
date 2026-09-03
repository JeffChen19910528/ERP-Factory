using ERP.BuildingBlocks.Application.Workflow;
using ERP.SharedKernel.Domain;
using MediatR;
using PurchaseRequestRepository = global::ERP.Modules.Purchase.Domain.PurchaseRequests.IPurchaseRequestRepository;

namespace ERP.Modules.Purchase.Application.PurchaseRequests.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Purchase Requests (business
/// modules submit a WorkflowInstance and react to its outcome - they never implement approval state
/// transitions themselves). This is the only place PurchaseRequest.Approve()/Reject() are called from -
/// there is no public API endpoint for them (see PurchaseRequestsController). A non-final Approved
/// notification (an intermediate approval level in a multi-level workflow) is intentionally ignored; only
/// IsFinal transitions this Purchase Request.
/// </summary>
public sealed class PurchaseRequestWorkflowOutcomeHandler(
    PurchaseRequestRepository purchaseRequestRepository, IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Purchase.PurchaseRequest";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var purchaseRequest = await purchaseRequestRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (purchaseRequest is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            purchaseRequest.Approve(SystemActorId);
        }
        else
        {
            purchaseRequest.Reject(notification.Reason ?? "Rejected by workflow.", SystemActorId);
        }

        purchaseRequestRepository.Update(purchaseRequest);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
