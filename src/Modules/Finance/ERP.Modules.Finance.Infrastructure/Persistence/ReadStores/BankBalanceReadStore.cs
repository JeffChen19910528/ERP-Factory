using ERP.Modules.Finance.Application.Bank.Dtos;
using ERP.Modules.Finance.Application.Bank.Queries.GetBankBalance;
using ERP.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;
using BankTransactionStatus = global::ERP.Modules.Finance.Domain.Bank.BankTransactionStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class BankBalanceReadStore(FinanceDbContext dbContext) : IBankBalanceReadStore
{
    public async Task<BankBalanceDto> GetAsync(GetBankBalanceQuery query, CancellationToken cancellationToken = default)
    {
        var account = await dbContext.BankAccounts.AsNoTracking().FirstOrDefaultAsync(
            a => a.Id == query.BankAccountId && a.CompanyId == query.CompanyId, cancellationToken)
            ?? throw new EntityNotFoundException("BankAccount", query.BankAccountId);

        var postedDelta = await dbContext.BankTransactions.AsNoTracking()
            .Where(t => t.CompanyId == query.CompanyId && t.BankAccountId == query.BankAccountId && t.Status == BankTransactionStatus.Posted)
            .ToListAsync(cancellationToken);

        var currentBalance = account.OpeningBalance + postedDelta.Sum(t => t.SignedAmount);

        return new BankBalanceDto(account.Id, account.AccountCode, account.AccountName, account.OpeningBalance, currentBalance);
    }
}
