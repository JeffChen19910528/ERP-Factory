using ERP.BuildingBlocks.Application.Workflow;
using ERP.SharedKernel.Domain;
using MediatR;
using QuotationRepository = global::ERP.Modules.Sales.Domain.Quotations.IQuotationRepository;

namespace ERP.Modules.Sales.Application.Quotations.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Quotations
/// (docs/specifications/workflows/ApprovalWorkflow.md: "Business modules submit a WorkflowInstance and
/// react to its Domain Events - they never implement approval state transitions themselves"). This is
/// the only place Quotation.Approve()/Reject() are called from - there is no public API endpoint for
/// them anymore (see QuotationsController). A non-final Approved notification (an intermediate
/// approval level in a multi-level workflow) is intentionally ignored; only IsFinal transitions this
/// Quotation.
/// </summary>
public sealed class QuotationWorkflowOutcomeHandler(
    QuotationRepository quotationRepository, IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Sales.Quotation";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var quotation = await quotationRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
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

            quotation.Approve(SystemActorId);
        }
        else
        {
            quotation.Reject(notification.Reason ?? "Rejected by workflow.", SystemActorId);
        }

        quotationRepository.Update(quotation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
