using ERP.BuildingBlocks.Application.Workflow;
using ERP.SharedKernel.Domain;
using MediatR;
using InvoiceRequestRepository = global::ERP.Modules.Sales.Domain.InvoiceRequests.IInvoiceRequestRepository;

namespace ERP.Modules.Sales.Application.InvoiceRequests.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Invoice Requests
/// (docs/specifications/workflows/ApprovalWorkflow.md: "Business modules submit a WorkflowInstance and
/// react to its Domain Events - they never implement approval state transitions themselves"). This is
/// the only place InvoiceRequest.Approve()/Reject() are called from - there is no public API endpoint
/// for them (see InvoiceRequestsController). A non-final Approved notification (an intermediate
/// approval level in a multi-level workflow) is intentionally ignored; only IsFinal transitions this
/// request - the same pattern QuotationWorkflowOutcomeHandler/SalesReturnWorkflowOutcomeHandler
/// established.
/// </summary>
public sealed class InvoiceRequestWorkflowOutcomeHandler(
    InvoiceRequestRepository invoiceRequestRepository, IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Sales.InvoiceRequest";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var invoiceRequest = await invoiceRequestRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (invoiceRequest is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            invoiceRequest.Approve(SystemActorId);
        }
        else
        {
            invoiceRequest.Reject(notification.Reason ?? "Rejected by workflow.", SystemActorId);
        }

        invoiceRequestRepository.Update(invoiceRequest);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
