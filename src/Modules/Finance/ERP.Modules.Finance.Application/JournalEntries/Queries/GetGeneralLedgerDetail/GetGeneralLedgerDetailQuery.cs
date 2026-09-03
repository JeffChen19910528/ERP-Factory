using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Accounts.Services;
using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using ERP.Modules.Finance.Application.LedgerBalances.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using AccountGroup = global::ERP.Modules.Finance.Domain.Accounts.AccountGroup;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using JournalEntryStatus = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntryStatus;

namespace ERP.Modules.Finance.Application.JournalEntries.Queries.GetGeneralLedgerDetail;

/// <summary>Computed read over posted JournalEntryLines for one Account/Fiscal Period, ordered by posting
/// date, with a running balance - the Account Statement / General Ledger Detail report neither Trial Balance
/// nor Journal Register provides today (docs/specifications/usecases/finance/FinancialReports.md). Only
/// Posted entries are included - Draft/Reversed entries never touched LedgerBalance, so including them would
/// break the report's own "final running balance equals LedgerBalance.ClosingBalance" invariant.</summary>
public sealed record GetGeneralLedgerDetailQuery(Guid AccountId, Guid FiscalPeriodId) : IQuery<GeneralLedgerDetailDto>;

public sealed class GetGeneralLedgerDetailQueryHandler(
    IJournalEntryRepository journalEntryRepository, IAccountRepository accountRepository, ILedgerBalanceRepository ledgerBalanceRepository,
    IFiscalYearRepository fiscalYearRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetGeneralLedgerDetailQuery, GeneralLedgerDetailDto>
{
    public async Task<GeneralLedgerDetailDto> Handle(GetGeneralLedgerDetailQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var account = await accountRepository.GetByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException("Account", request.AccountId);
        account.EnsureBelongsToCompany(companyId);

        var openingBalance = await ResolveOpeningBalanceAsync(companyId, request.AccountId, request.FiscalPeriodId, cancellationToken);

        var entries = await journalEntryRepository.GetByFiscalPeriodAsync(companyId, request.FiscalPeriodId, cancellationToken);

        var matchingLines = entries
            .Where(e => e.Status == JournalEntryStatus.Posted)
            .SelectMany(e => e.Lines.Where(l => l.AccountId == request.AccountId).Select(l => (Entry: e, Line: l)))
            .OrderBy(x => x.Entry.PostingDate)
            .ThenBy(x => x.Entry.Id)
            .ToList();

        var rows = new List<GeneralLedgerDetailRowDto>();
        var runningBalance = openingBalance;

        if (matchingLines.Count == 0)
        {
            rows.Add(new GeneralLedgerDetailRowDto(null, null, null, "Opening Balance", 0m, 0m, runningBalance));
        }
        else
        {
            foreach (var (entry, line) in matchingLines)
            {
                runningBalance = account.AccountGroup switch
                {
                    AccountGroup.Asset or AccountGroup.Expense => runningBalance + line.DebitAmount - line.CreditAmount,
                    _ => runningBalance + line.CreditAmount - line.DebitAmount
                };

                rows.Add(new GeneralLedgerDetailRowDto(
                    entry.Id, entry.PostingDate, entry.JournalType.ToString(), line.Description ?? entry.Description, line.DebitAmount,
                    line.CreditAmount, runningBalance));
            }
        }

        return new GeneralLedgerDetailDto(account.Id, account.AccountCode, account.AccountName, request.FiscalPeriodId, openingBalance, rows, runningBalance);
    }

    /// <summary>The exact LedgerBalance row for this Period, if any, carries this Account's own real
    /// OpeningBalance directly. Otherwise (no postings touched this Account in this Period) falls back to
    /// the most recent existing ClosingBalance from a strictly earlier Period, mirroring
    /// FiscalPeriodAsOfResolver's own as-of resolution (Balance Sheet/Cash Flow Statement).</summary>
    private async Task<decimal> ResolveOpeningBalanceAsync(Guid companyId, Guid accountId, Guid fiscalPeriodId, CancellationToken cancellationToken)
    {
        var exact = await ledgerBalanceRepository.GetByAccountAndPeriodAsync(companyId, accountId, fiscalPeriodId, cancellationToken);
        if (exact is not null)
        {
            return exact.OpeningBalance;
        }

        var context = await FiscalPeriodAsOfResolver.ResolveAsync(fiscalYearRepository, companyId, fiscalPeriodId, cancellationToken);
        var prior = await ledgerBalanceRepository.GetLatestExistingAsync(companyId, accountId, context.StrictlyBeforeOrderedDesc, cancellationToken);
        return prior?.ClosingBalance ?? 0m;
    }
}
