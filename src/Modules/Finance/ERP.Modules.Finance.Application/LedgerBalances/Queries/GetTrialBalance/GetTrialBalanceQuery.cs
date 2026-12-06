using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.LedgerBalances.Dtos;
using ERP.SharedKernel.Context;
using MediatR;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;

namespace ERP.Modules.Finance.Application.LedgerBalances.Queries.GetTrialBalance;

/// <summary>Computed read over LedgerBalance joined with Account, one row per Account with a LedgerBalance
/// row for the given Period, plus a footer asserting sum(Debit totals) == sum(Credit totals) (Business Rule
/// 8, docs/specifications/usecases/finance/GeneralLedger.md).</summary>
public sealed record GetTrialBalanceQuery(Guid FiscalPeriodId) : IQuery<TrialBalanceDto>;

public sealed class GetTrialBalanceQueryHandler(ILedgerBalanceRepository ledgerBalanceRepository, IAccountRepository accountRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetTrialBalanceQuery, TrialBalanceDto>
{
    public async Task<TrialBalanceDto> Handle(GetTrialBalanceQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var balances = await ledgerBalanceRepository.GetByFiscalPeriodAsync(companyId, request.FiscalPeriodId, null, cancellationToken);

        var rows = new List<TrialBalanceRowDto>();
        var accounts = await accountRepository.GetByIdsAsync(balances.Select(b => b.AccountId).ToList(), cancellationToken);

        foreach (var balance in balances)
        {
            if (!accounts.TryGetValue(balance.AccountId, out var account))
            {
                continue;
            }

            rows.Add(new TrialBalanceRowDto(
                account.Id, account.AccountCode, account.AccountName, account.AccountGroup.ToString(), balance.PeriodDebitTotal,
                balance.PeriodCreditTotal, balance.ClosingBalance));
        }

        return new TrialBalanceDto(request.FiscalPeriodId, rows, rows.Sum(r => r.PeriodDebitTotal), rows.Sum(r => r.PeriodCreditTotal));
    }
}
