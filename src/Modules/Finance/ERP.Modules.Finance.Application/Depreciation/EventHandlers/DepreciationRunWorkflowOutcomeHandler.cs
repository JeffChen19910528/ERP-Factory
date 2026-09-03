using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Depreciation.Services;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using AssetCategoryStatus = global::ERP.Modules.Finance.Domain.FixedAssets.AssetCategoryStatus;
using DepreciationRunLineOutcome = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRunLineOutcome;
using DepreciationScheduleAggregate = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationSchedule;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IAssetCategoryRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository;
using IDepreciationRunRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationRunRepository;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Depreciation.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for a Depreciation Run - mirrors
/// FixedAssetCapitalizationWorkflowOutcomeHandler exactly. This is the only place DepreciationRun.Post()/
/// DepreciationSchedule.MarkPeriodPosted() are ever called from - there is no public Post API endpoint
/// (docs/specifications/usecases/finance/DepreciationManagement.md, Lifecycle - "Post").
///
/// On a final Approval: builds one (ExpenseAccountId, AccumulatedAccountId, Amount) tuple per Eligible Line by
/// reading that Line's own Schedule/AssetCategory, re-validating Business Rule 11's Account configuration at
/// Post time (a Category's Depreciation Accounts deactivated after Schedule-Create is a documented Edge Case)
/// - a Line whose re-validation fails is marked Failed rather than aborting the whole Run, then
/// BuildConsolidatedLines/PostAsync posts once for every still-Eligible Line, and every Eligible Line's own
/// Schedule Period is marked Posted with the shared VoucherId/RunId. On Rejected: Reject(reason), no Schedule
/// touched.
/// </summary>
public sealed class DepreciationRunWorkflowOutcomeHandler(
    IDepreciationRunRepository runRepository, IDepreciationScheduleRepository scheduleRepository, IAssetCategoryRepository categoryRepository,
    IAccountRepository accountRepository, IFiscalYearRepository fiscalYearRepository, DepreciationPostingService postingService,
    IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Finance.DepreciationRun";
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(ApprovalOutcomeAnnounced notification, CancellationToken cancellationToken)
    {
        if (notification.TargetModule != TargetModule)
        {
            return;
        }

        var run = await runRepository.GetByWorkflowInstanceIdAsync(notification.WorkflowInstanceId, cancellationToken);
        if (run is null)
        {
            return;
        }

        if (notification.IsApproved)
        {
            if (!notification.IsFinal)
            {
                return;
            }

            await PostRunAsync(run, cancellationToken);
        }
        else
        {
            run.Reject(notification.Reason ?? "Rejected by workflow.", SystemActorId);
            runRepository.Update(run);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task PostRunAsync(global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRun run, CancellationToken cancellationToken)
    {
        var touchedSchedules = new Dictionary<Guid, DepreciationScheduleAggregate>();
        var postable = new List<(global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRunLine Line, Guid ExpenseAccountId, Guid AccumulatedAccountId)>();

        foreach (var line in run.Lines.Where(l => l.Outcome == DepreciationRunLineOutcome.Eligible))
        {
            if (line.DepreciationSchedulePeriodId is null)
            {
                run.MarkLineFailed(line.Id, "No Schedule Period was targeted for this Line.", SystemActorId);
                continue;
            }

            if (!touchedSchedules.TryGetValue(line.DepreciationScheduleId, out var schedule))
            {
                schedule = await scheduleRepository.GetByIdAsync(line.DepreciationScheduleId, cancellationToken);
                if (schedule is null)
                {
                    run.MarkLineFailed(line.Id, "The Depreciation Schedule could not be found.", SystemActorId);
                    continue;
                }

                touchedSchedules[schedule.Id] = schedule;
            }

            var category = await categoryRepository.GetByIdAsync(schedule.AssetCategoryId, cancellationToken);
            if (category is null || category.Status != AssetCategoryStatus.Active
                || category.AccumulatedDepreciationAccountId is null || category.DepreciationExpenseAccountId is null)
            {
                run.MarkLineFailed(line.Id, "DEPRECIATION_ACCOUNTS_NOT_CONFIGURED", SystemActorId);
                continue;
            }

            // Idempotency (Business Rule 2/3, Acceptance Criterion 4): the targeted Period's own current
            // Status must be checked and rejected BEFORE any Voucher is created - checking only inside
            // MarkPeriodPosted, after PostAsync has already committed a real accounting posting, would let a
            // second independent Run double-post before its own guard ever fires. This pre-check makes that
            // structurally impossible: a Period no longer Scheduled is marked Skipped/Failed here and simply
            // excluded from `postable`, so PostAsync is never called on its behalf at all.
            var targetPeriod = schedule.Periods.FirstOrDefault(p => p.Id == line.DepreciationSchedulePeriodId.Value);
            if (targetPeriod is null)
            {
                run.MarkLineFailed(line.Id, "The targeted Depreciation Schedule Period could not be found.", SystemActorId);
                continue;
            }

            if (targetPeriod.Status != global::ERP.Modules.Finance.Domain.Depreciation.DepreciationSchedulePeriodStatus.Scheduled)
            {
                run.MarkLineFailed(line.Id, "DEPRECIATION_PERIOD_ALREADY_POSTED", SystemActorId);
                continue;
            }

            // Business Rule 4 (closed periods reject postings): the Run's own header FiscalPeriodId being
            // Open (already checked by CreateVoucherCommandHandler when the consolidated Voucher posts) is
            // NOT the same guarantee as the targeted Period's own FiscalPeriodId still being Open - a Period
            // can carry a different, earlier FiscalPeriod than the Run's own posting date. Re-checked here,
            // per-Line, so one closed Period fails only that Line rather than the whole Run (security review
            // finding, 2026-08-28).
            try
            {
                await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, run.CompanyId, targetPeriod.FiscalPeriodId, cancellationToken);
            }
            catch (Exception ex) when (ex is EntityNotFoundException or BusinessRuleViolationException)
            {
                run.MarkLineFailed(line.Id, ex.Message, SystemActorId);
                continue;
            }

            try
            {
                var expenseAccount = await AssetCategoryAccountValidation.ValidatePostingAccountAsync(
                    accountRepository, run.CompanyId, category.DepreciationExpenseAccountId.Value, cancellationToken);
                var accumulatedAccount = await AssetCategoryAccountValidation.ValidatePostingAccountAsync(
                    accountRepository, run.CompanyId, category.AccumulatedDepreciationAccountId.Value, cancellationToken);

                postable.Add((line, expenseAccount.Id, accumulatedAccount.Id));
            }
            catch (Exception ex) when (ex is EntityNotFoundException or BusinessRuleViolationException)
            {
                run.MarkLineFailed(line.Id, ex.Message, SystemActorId);
            }
        }

        if (postable.Count == 0)
        {
            run.Reject("No eligible Lines could be posted - see each Line's own FailureReason.", SystemActorId);
            runRepository.Update(run);
            foreach (var schedule in touchedSchedules.Values)
            {
                scheduleRepository.Update(schedule);
            }

            return;
        }

        var consolidatedLines = DepreciationPostingService.BuildConsolidatedLines(
            postable.Select(p => (p.ExpenseAccountId, p.AccumulatedAccountId, p.Line.DepreciationAmount, (Guid?)null)));

        var voucherId = await postingService.PostAsync(
            $"DEP-{run.RunNumber}", run.RunDate, run.FiscalPeriodId, $"Depreciation Run {run.RunNumber}", consolidatedLines, SystemActorId,
            cancellationToken);

        foreach (var (line, _, _) in postable)
        {
            var schedule = touchedSchedules[line.DepreciationScheduleId];
            schedule.MarkPeriodPosted(line.DepreciationSchedulePeriodId!.Value, run.Id, voucherId, SystemActorId);
            run.MarkLinePosted(line.Id, voucherId, line.DepreciationSchedulePeriodId.Value, SystemActorId);
        }

        run.Post(voucherId, SystemActorId);

        foreach (var schedule in touchedSchedules.Values)
        {
            scheduleRepository.Update(schedule);
        }

        runRepository.Update(run);
    }
}
