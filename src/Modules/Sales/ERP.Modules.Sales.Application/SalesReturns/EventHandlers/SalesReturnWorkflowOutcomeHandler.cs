using ERP.BuildingBlocks.Application.Workflow;
using ERP.SharedKernel.Domain;
using MediatR;
using SalesReturnRepository = global::ERP.Modules.Sales.Domain.SalesReturns.ISalesReturnRepository;

namespace ERP.Modules.Sales.Application.SalesReturns.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Sales Returns
/// (docs/specifications/workflows/ApprovalWorkflow.md: "Business modules submit a WorkflowInstance and
/// react to its Domain Events - they never implement approval state transitions themselves"). This is
/// the only place SalesReturn.Approve()/Reject() are called from - there is no public API endpoint for
/// them anymore (see SalesReturnsController). A non-final Approved notification (an intermediate
/// approval level in a multi-level workflow) is intentionally ignored; only IsFinal transitions this
/// return - the same pattern QuotationWorkflowOutcomeHandler established.
/// </summary>
public sealed class SalesReturnWorkflowOutcomeHandler(
    SalesReturnRepository salesReturnRepository, IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Sales.SalesReturn";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var salesReturn = await salesReturnRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (salesReturn is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            salesReturn.Approve(SystemActorId);
        }
        else
        {
            salesReturn.Reject(notification.Reason ?? "Rejected by workflow.", SystemActorId);
        }

        salesReturnRepository.Update(salesReturn);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
