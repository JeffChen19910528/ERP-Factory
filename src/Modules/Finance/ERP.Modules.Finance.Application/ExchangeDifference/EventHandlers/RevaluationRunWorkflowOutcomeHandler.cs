using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.ExchangeDifference.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using AccountStatus = global::ERP.Modules.Finance.Domain.Accounts.AccountStatus;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IRevaluationRunRepository = global::ERP.Modules.Finance.Domain.ExchangeDifference.IRevaluationRunRepository;
using RevaluationResultOutcome = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationResultOutcome;
using RevaluationRunAggregate = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationRun;

namespace ERP.Modules.Finance.Application.ExchangeDifference.EventHandlers;

/// <summary>
/// Reacts to the Workflow module's ApprovalOutcomeAnnounced notification for a Revaluation Run - mirrors
/// DepreciationRunWorkflowOutcomeHandler exactly. This is the only place RevaluationRun.Post()/
/// MarkResultPosted()/MarkResultFailed() are ever called from - there is no public Post API endpoint
/// (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md, Lifecycle - "Post").
///
/// CRITICAL (Risk 1/2, the exact double-posting lesson the Depreciation sprint's own Critical bug taught):
/// every eligibility re-check for every Result happens BEFORE any Voucher is created. A Result whose
/// re-validation fails is marked Failed and excluded from the consolidated posting set - it never aborts the
/// whole Run, and it is never a reason a Voucher gets created on its behalf.
/// </summary>
public sealed class RevaluationRunWorkflowOutcomeHandler(
    IRevaluationRunRepository runRepository, IAccountRepository accountRepository, IFiscalYearRepository fiscalYearRepository,
    ExchangeDifferencePostingService postingService, IUnitOfWork unitOfWork) : INotificationHandler<ApprovalOutcomeAnnounced>
{
    private const string TargetModule = "Finance.RevaluationRun";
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

    private async Task PostRunAsync(RevaluationRunAggregate run, CancellationToken cancellationToken)
    {
        // Step 2: the Exchange Gain/Loss Accounts may have been deactivated since Create - re-validated here,
        // BEFORE any per-result work, because there is nowhere valid to post the contra side if either fails
        // (Edge Cases: "Exchange Gain/Loss Account deactivated between Create and Post" -> whole Run rejected).
        global::ERP.Modules.Finance.Domain.Accounts.Account gainAccount;
        global::ERP.Modules.Finance.Domain.Accounts.Account lossAccount;
        try
        {
            gainAccount = await ExchangeDifferenceAccountValidation.ValidateExchangeAccountAsync(
                accountRepository, run.CompanyId, run.ExchangeGainAccountId, cancellationToken);
            lossAccount = await ExchangeDifferenceAccountValidation.ValidateExchangeAccountAsync(
                accountRepository, run.CompanyId, run.ExchangeLossAccountId, cancellationToken);
        }
        catch (BusinessRuleViolationException ex)
        {
            run.Reject($"The configured Exchange Gain/Loss Account is no longer valid: {ex.Message}", SystemActorId);
            runRepository.Update(run);
            return;
        }

        var postable = new List<(Guid ResultId, Guid AccountId, global::ERP.Modules.Finance.Domain.Accounts.AccountGroup AccountGroup,
            decimal ExchangeDifferenceAmount, Guid? CurrencyId)>();

        // Step 1: every eligibility re-check for every Result completes here, before any Voucher is created
        // (Risk 1/2). Accounts already loaded in this scan are reused so N results on one Account cost one
        // repository round trip.
        var accountCache = new Dictionary<Guid, global::ERP.Modules.Finance.Domain.Accounts.Account?>();

        // Idempotency (Business Rule 11): no Posted, not-Reversed Result may already exist for the same
        // (Account, FiscalPeriod) / settlement - re-checked here, immediately before posting, because this
        // Run's own Results may have been Eligible at Create time but a competing Run could have posted the
        // same claim since. The filtered unique index remains the concurrent-transaction backstop this
        // pre-check cannot cover (Idempotency).
        var claimedKeys = (await runRepository.GetClaimedIdempotencyKeysAsync(run.CompanyId, cancellationToken)).ToHashSet();

        foreach (var result in run.Results.Where(r => r.Outcome == RevaluationResultOutcome.Eligible))
        {
            if (claimedKeys.Contains(result.ExpectedIdempotencyKey))
            {
                run.MarkResultFailed(result.Id, "ACCOUNT_ALREADY_REVALUED_FOR_PERIOD", SystemActorId);
                continue;
            }

            if (!accountCache.TryGetValue(result.AccountId, out var account))
            {
                account = await accountRepository.GetByIdAsync(result.AccountId, cancellationToken);
                accountCache[result.AccountId] = account;
            }

            if (account is null || account.CompanyId != run.CompanyId || account.Status != AccountStatus.Active || !account.IsPostingAllowed)
            {
                run.MarkResultFailed(result.Id, "ACCOUNT_NOT_POSTING_ALLOWED", SystemActorId);
                continue;
            }

            try
            {
                await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, run.CompanyId, result.FiscalPeriodId, cancellationToken);
            }
            catch (Exception ex) when (ex is EntityNotFoundException or BusinessRuleViolationException)
            {
                run.MarkResultFailed(result.Id, ex.Message, SystemActorId);
                continue;
            }

            postable.Add((result.Id, result.AccountId, result.AccountGroup, result.ExchangeDifferenceAmount, result.CurrencyId));
        }

        // Step 3: if nothing survives, Reject with a summarizing reason and create NO Voucher.
        if (postable.Count == 0)
        {
            run.Reject("No eligible Results could be posted - see each Result's own FailureReason.", SystemActorId);
            runRepository.Update(run);
            return;
        }

        // Step 4: build ONE consolidated Voucher for the whole Run.
        var consolidatedLines = ExchangeDifferencePostingService.BuildConsolidatedLines(
            postable.Select(p => (p.AccountId, p.AccountGroup, p.ExchangeDifferenceAmount, p.CurrencyId)),
            gainAccount.Id, lossAccount.Id);

        // Step 5: post it through CreateVoucherCommand + VoucherPostingService.PostAsync.
        var voucherId = await postingService.PostAsync(
            $"FXR-{run.RunNumber}", run.RevaluationDate, run.FiscalPeriodId, $"Foreign Currency Revaluation {run.RunNumber}", consolidatedLines,
            SystemActorId, cancellationToken);

        // Step 6: mark each surviving Result Posted and the Run Posted, sharing the same VoucherId.
        foreach (var (resultId, _, _, _, _) in postable)
        {
            run.MarkResultPosted(resultId, voucherId, SystemActorId);
        }

        run.Post(voucherId, SystemActorId);

        runRepository.Update(run);
    }
}
