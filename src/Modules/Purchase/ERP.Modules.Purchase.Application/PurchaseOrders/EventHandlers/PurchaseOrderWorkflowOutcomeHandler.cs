using ERP.BuildingBlocks.Application.Workflow;
using ERP.SharedKernel.Domain;
using MediatR;
using IPurchaseOrderRepository = global::ERP.Modules.Purchase.Domain.PurchaseOrders.IPurchaseOrderRepository;

namespace ERP.Modules.Purchase.Application.PurchaseOrders.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Purchase Orders - mirrors
/// SupplierQuotationWorkflowOutcomeHandler exactly. This is the only place PurchaseOrder.Approve()/Reject()
/// are called from - there is no public Approve/Reject API endpoint. Approving here is the point the company
/// is actually committed to the Supplier.
/// </summary>
public sealed class PurchaseOrderWorkflowOutcomeHandler(
    IPurchaseOrderRepository purchaseOrderRepository, IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Purchase.PurchaseOrder";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var order = await purchaseOrderRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (order is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            order.Approve(SystemActorId);
        }
        else
        {
            order.Reject(notification.Reason ?? "Rejected by workflow.", SystemActorId);
        }

        purchaseOrderRepository.Update(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
