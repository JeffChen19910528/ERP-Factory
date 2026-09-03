using ERP.BuildingBlocks.Application.Workflow;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ClosingType = global::ERP.Modules.Finance.Domain.Closing.ClosingType;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using IYearEndClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IYearEndClosingRepository;

namespace ERP.Modules.Finance.Application.Closing.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for Year-End Closing - mirrors
/// PeriodClosingWorkflowOutcomeHandler exactly. On a final Approved YearClose outcome, calls the pre-existing
/// FiscalYear.PrepareClosing (re-checking its own existing FISCAL_YEAR_HAS_OPEN_PERIODS guard internally, and
/// FISCAL_YEAR_HAS_DRAFT_ENTRIES via the same IJournalEntryRepository.HasDraftEntryForPeriodsAsync helper
/// PrepareFiscalYearClosingCommand already uses, Business Rule 6) followed by the new
/// FiscalYear.CompleteYearEndClosing; on YearReopen, calls the new FiscalYear.ReopenYear (Business Rule 7:
/// every FiscalPeriod's own Status is left untouched). A Rejected outcome leaves FiscalYear completely
/// untouched.
/// </summary>
public sealed class YearEndClosingWorkflowOutcomeHandler(
    IYearEndClosingRepository yearEndClosingRepository, IJournalEntryRepository journalEntryRepository,
    IFiscalYearRepository fiscalYearRepository, IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Finance.YearEndClosing";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var yearEndClosing = await yearEndClosingRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (yearEndClosing is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            var fiscalYear = await fiscalYearRepository.GetByIdAsync(yearEndClosing.FiscalYearId, cancellationToken)
                ?? throw new EntityNotFoundException("FiscalYear", yearEndClosing.FiscalYearId);

            if (yearEndClosing.ClosingType == ClosingType.YearClose)
            {
                var periodIds = fiscalYear.Periods.Select(p => p.Id).ToList();
                var hasDraftEntries = await journalEntryRepository.HasDraftEntryForPeriodsAsync(
                    yearEndClosing.CompanyId, periodIds, cancellationToken);

                fiscalYear.PrepareClosing(hasDraftEntries, SystemActorId);
                fiscalYear.CompleteYearEndClosing(SystemActorId);
            }
            else
            {
                fiscalYear.ReopenYear(SystemActorId);
            }

            yearEndClosing.Approve(SystemActorId);
            yearEndClosing.Execute(SystemActorId);

            fiscalYearRepository.Update(fiscalYear);
        }
        else
        {
            yearEndClosing.Reject(notification.Reason ?? "Rejected by workflow.", SystemActorId);
        }

        yearEndClosingRepository.Update(yearEndClosing);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
