using ERP.Modules.Finance.Application.Cash.Dtos;
using ERP.Modules.Finance.Application.Cash.Queries.GetCashBalance;
using ERP.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;
using CashTransactionStatus = global::ERP.Modules.Finance.Domain.Cash.CashTransactionStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class CashBalanceReadStore(FinanceDbContext dbContext) : ICashBalanceReadStore
{
    public async Task<CashBalanceDto> GetAsync(GetCashBalanceQuery query, CancellationToken cancellationToken = default)
    {
        var account = await dbContext.CashAccounts.AsNoTracking().FirstOrDefaultAsync(
            a => a.Id == query.CashAccountId && a.CompanyId == query.CompanyId, cancellationToken)
            ?? throw new EntityNotFoundException("CashAccount", query.CashAccountId);

        var postedDelta = await dbContext.CashTransactions.AsNoTracking()
            .Where(t => t.CompanyId == query.CompanyId && t.CashAccountId == query.CashAccountId && t.Status == CashTransactionStatus.Posted)
            .ToListAsync(cancellationToken);

        var currentBalance = account.OpeningBalance + postedDelta.Sum(t => t.SignedAmount);

        return new CashBalanceDto(account.Id, account.AccountCode, account.AccountName, account.OpeningBalance, currentBalance);
    }
}
