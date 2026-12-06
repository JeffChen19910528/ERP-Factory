using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.LedgerBalances.Dtos;
using ERP.SharedKernel.Context;
using MediatR;
using AccountGroup = global::ERP.Modules.Finance.Domain.Accounts.AccountGroup;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;

namespace ERP.Modules.Finance.Application.LedgerBalances.Queries.GetIncomeStatementSummary;

/// <summary>Computed read over LedgerBalance joined with Account, grouping every Account's own
/// ClosingBalance for the given Fiscal Period into Revenue/Expense (Financial Dashboard sprint) - mirrors
/// GetTrialBalanceQuery's own join/aggregate pattern exactly, never recalculating General Ledger posting
/// logic.</summary>
public sealed record GetIncomeStatementSummaryQuery(Guid FiscalPeriodId) : IQuery<IncomeStatementSummaryDto>;

public sealed class GetIncomeStatementSummaryQueryHandler(
    ILedgerBalanceRepository ledgerBalanceRepository, IAccountRepository accountRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetIncomeStatementSummaryQuery, IncomeStatementSummaryDto>
{
    public async Task<IncomeStatementSummaryDto> Handle(GetIncomeStatementSummaryQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var balances = await ledgerBalanceRepository.GetByFiscalPeriodAsync(companyId, request.FiscalPeriodId, null, cancellationToken);

        var revenueLines = new List<IncomeStatementLineDto>();
        var expenseLines = new List<IncomeStatementLineDto>();

        var accounts = await accountRepository.GetByIdsAsync(balances.Select(b => b.AccountId).ToList(), cancellationToken);

        foreach (var balance in balances)
        {
            if (!accounts.TryGetValue(balance.AccountId, out var account))
            {
                continue;
            }

            if (account.AccountGroup == AccountGroup.Revenue)
            {
                revenueLines.Add(new IncomeStatementLineDto(account.Id, account.AccountCode, account.AccountName, account.AccountGroup.ToString(), balance.ClosingBalance));
            }
            else if (account.AccountGroup == AccountGroup.Expense)
            {
                expenseLines.Add(new IncomeStatementLineDto(account.Id, account.AccountCode, account.AccountName, account.AccountGroup.ToString(), balance.ClosingBalance));
            }
        }

        var totalRevenue = revenueLines.Sum(l => l.Amount);
        var totalExpense = expenseLines.Sum(l => l.Amount);

        return new IncomeStatementSummaryDto(request.FiscalPeriodId, revenueLines, expenseLines, totalRevenue, totalExpense, totalRevenue - totalExpense);
    }
}
