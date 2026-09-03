using ERP.BuildingBlocks.Application.Workflow;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ClosingType = global::ERP.Modules.Finance.Domain.Closing.ClosingType;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IPeriodClosingRepository;

namespace ERP.Modules.Finance.Application.Closing.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Period Closing - mirrors
/// FixedAssetCapitalizationWorkflowOutcomeHandler exactly. This is the ONLY place FiscalYear.CloseFiscalPeriod/
/// ReopenFiscalPeriod are called from on behalf of Financial Closing, and the ONLY place PeriodClosing.Execute
/// is called (docs/specifications/usecases/finance/FinancialClosing.md, Lifecycle - Execute). A Rejected
/// outcome leaves FiscalPeriod/FiscalYear completely untouched (Lifecycle).
/// </summary>
public sealed class PeriodClosingWorkflowOutcomeHandler(
    IPeriodClosingRepository periodClosingRepository, IFiscalYearRepository fiscalYearRepository, IUnitOfWork unitOfWork)
    : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Finance.PeriodClosing";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var periodClosing = await periodClosingRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (periodClosing is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            var fiscalYear = await fiscalYearRepository.GetByFiscalPeriodIdAsync(periodClosing.CompanyId, periodClosing.FiscalPeriodId, cancellationToken)
                ?? throw new EntityNotFoundException("FiscalPeriod", periodClosing.FiscalPeriodId);

            if (periodClosing.ClosingType == ClosingType.PeriodClose)
            {
                fiscalYear.CloseFiscalPeriod(periodClosing.FiscalPeriodId, SystemActorId);
            }
            else
            {
                fiscalYear.ReopenFiscalPeriod(periodClosing.FiscalPeriodId, SystemActorId);
            }

            periodClosing.Approve(SystemActorId);
            periodClosing.Execute(SystemActorId);

            fiscalYearRepository.Update(fiscalYear);
        }
        else
        {
            periodClosing.Reject(notification.Reason ?? "Rejected by workflow.", SystemActorId);
        }

        periodClosingRepository.Update(periodClosing);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
