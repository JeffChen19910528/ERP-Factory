using ERP.SharedKernel.Exceptions;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using JournalEntryAggregate = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntry;
using LedgerBalanceAggregate = global::ERP.Modules.Finance.Domain.LedgerBalances.LedgerBalance;

namespace ERP.Modules.Finance.Application.LedgerBalances.Services;

/// <summary>
/// The only place a LedgerBalance row is ever mutated (Business Rule 6/13, docs/specifications/usecases/
/// finance/GeneralLedger.md) - called exclusively from PostJournalEntryCommandHandler/
/// ReverseJournalEntryCommandHandler, whether the caller is a Finance Manager's manual Post or Finance's own
/// internal automatic-posting event handler (same command path, no bypass). Updates one LedgerBalance row
/// per distinct AccountId touched by the entry's own Lines, carrying OpeningBalance forward from the most
/// recent prior period's own ClosingBalance (0 for an Account's first-ever period).
/// </summary>
public sealed class LedgerBalancePostingService(
    ILedgerBalanceRepository ledgerBalanceRepository, IAccountRepository accountRepository, IFiscalYearRepository fiscalYearRepository)
{
    public async Task ApplyPostedEntryAsync(JournalEntryAggregate entry, Guid tenantId, Guid companyId, Guid actorId, CancellationToken cancellationToken)
    {
        var priorPeriodIds = await GetPriorFiscalPeriodIdsOrderedByRecencyAsync(companyId, entry.FiscalPeriodId, cancellationToken);

        foreach (var group in entry.Lines.GroupBy(l => l.AccountId))
        {
            var accountId = group.Key;
            var debitTotal = group.Sum(l => l.DebitAmount);
            var creditTotal = group.Sum(l => l.CreditAmount);

            var account = await accountRepository.GetByIdAsync(accountId, cancellationToken)
                ?? throw new EntityNotFoundException("Account", accountId);

            var balance = await ledgerBalanceRepository.GetByAccountAndPeriodAsync(companyId, accountId, entry.FiscalPeriodId, cancellationToken);

            if (balance is null)
            {
                var prior = await ledgerBalanceRepository.GetLatestExistingAsync(companyId, accountId, priorPeriodIds, cancellationToken);
                var openingBalance = prior?.ClosingBalance ?? 0m;

                balance = LedgerBalanceAggregate.CreateForFirstTouch(tenantId, companyId, accountId, entry.FiscalPeriodId, openingBalance, actorId);
                balance.ApplyPosting(debitTotal, creditTotal, account.AccountGroup, actorId);
                ledgerBalanceRepository.Add(balance);
            }
            else
            {
                balance.ApplyPosting(debitTotal, creditTotal, account.AccountGroup, actorId);
                ledgerBalanceRepository.Update(balance);
            }
        }
    }

    /// <summary>Every FiscalPeriod across every FiscalYear this Company has ever opened, other than the
    /// entry's own FiscalPeriod, ordered by StartDate descending (most recent first) - correctness over raw
    /// query-count efficiency, mirroring this feature's own documented "not specially engineered for
    /// performance beyond the standard baseline" scope (Edge Cases).</summary>
    private async Task<IReadOnlyList<Guid>> GetPriorFiscalPeriodIdsOrderedByRecencyAsync(
        Guid companyId, Guid excludingFiscalPeriodId, CancellationToken cancellationToken)
    {
        var fiscalYears = await fiscalYearRepository.GetAllByCompanyAsync(companyId, cancellationToken);

        return fiscalYears
            .SelectMany(y => y.Periods)
            .Where(p => p.Id != excludingFiscalPeriodId)
            .OrderByDescending(p => p.StartDate)
            .Select(p => p.Id)
            .ToList();
    }
}
