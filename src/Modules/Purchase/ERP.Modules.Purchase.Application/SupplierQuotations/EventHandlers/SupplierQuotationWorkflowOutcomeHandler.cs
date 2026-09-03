using ERP.BuildingBlocks.Application.Workflow;
using ERP.SharedKernel.Domain;
using MediatR;
using ISupplierQuotationRepository = global::ERP.Modules.Purchase.Domain.SupplierQuotations.ISupplierQuotationRepository;

namespace ERP.Modules.Purchase.Application.SupplierQuotations.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Supplier Quotations - mirrors
/// PurchaseRequestWorkflowOutcomeHandler/QuotationWorkflowOutcomeHandler exactly. This is the only place
/// SupplierQuotation.Accept()/Reject() are called from - there is no public Accept/Reject API endpoint.
/// </summary>
public sealed class SupplierQuotationWorkflowOutcomeHandler(
    ISupplierQuotationRepository supplierQuotationRepository, IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Purchase.SupplierQuotation";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var quotation = await supplierQuotationRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (quotation is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            quotation.Accept(SystemActorId);
        }
        else
        {
            quotation.Reject(notification.Reason ?? "Rejected by workflow.", SystemActorId);
        }

        supplierQuotationRepository.Update(quotation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
