using ERP.BuildingBlocks.Application.Workflow;
using ERP.SharedKernel.Domain;
using MediatR;
using IBudgetDefinitionRepository = global::ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository;

namespace ERP.Modules.Finance.Application.Budget.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Budget Definitions - mirrors
/// VoucherWorkflowOutcomeHandler exactly. This is the only place BudgetDefinition.Approve()/Reject() are
/// called from: there is no Finance-side Approve/Reject endpoint or permission on Budget at all, the
/// Workflow module's own generic approve/reject API is the sole path
/// (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 6).
/// </summary>
public sealed class BudgetDefinitionWorkflowOutcomeHandler(
    IBudgetDefinitionRepository budgetDefinitionRepository, IUnitOfWork unitOfWork)
    : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Finance.Budget";
    private const string DefaultRejectionReason = "Rejected by workflow.";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var definition = await budgetDefinitionRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (definition is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            // A non-final approval is one step of a multi-step chain - the Budget only becomes
            // control-ready once the whole chain resolves, the identical rule Voucher applies.
            if (!notification.IsFinal)
            {
                return;
            }

            definition.Approve(SystemActorId);
        }
        else
        {
            definition.Reject(notification.Reason ?? DefaultRejectionReason, SystemActorId);
        }

        budgetDefinitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
