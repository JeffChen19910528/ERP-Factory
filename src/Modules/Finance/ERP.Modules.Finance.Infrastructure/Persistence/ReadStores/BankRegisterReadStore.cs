using ERP.Modules.Finance.Application.Bank.Dtos;
using ERP.Modules.Finance.Application.Bank.Queries.GetBankRegister;
using Microsoft.EntityFrameworkCore;
using BankTransactionStatus = global::ERP.Modules.Finance.Domain.Bank.BankTransactionStatus;
using BankTransactionType = global::ERP.Modules.Finance.Domain.Bank.BankTransactionType;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class BankRegisterReadStore(FinanceDbContext dbContext) : IBankRegisterReadStore
{
    public async Task<BankRegisterDto> GetAsync(GetBankRegisterQuery query, CancellationToken cancellationToken = default)
    {
        var transactions = dbContext.BankTransactions.AsNoTracking()
            .Where(t => t.CompanyId == query.CompanyId && t.Status == BankTransactionStatus.Posted)
            .AsQueryable();

        if (query.BankAccountId.HasValue)
        {
            transactions = transactions.Where(t => t.BankAccountId == query.BankAccountId.Value);
        }

        if (query.DateFrom.HasValue)
        {
            transactions = transactions.Where(t => t.TransactionDate >= query.DateFrom.Value);
        }

        if (query.DateTo.HasValue)
        {
            transactions = transactions.Where(t => t.TransactionDate <= query.DateTo.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.TransactionType) && Enum.TryParse<BankTransactionType>(query.TransactionType, true, out var type))
        {
            transactions = transactions.Where(t => t.TransactionType == type);
        }

        var materialized = await transactions.OrderBy(t => t.TransactionDate).ToListAsync(cancellationToken);

        var lines = materialized
            .Select(t => new BankRegisterLineDto(
                t.Id, t.TransactionNumber, t.BankAccountId, t.TransactionType.ToString(), t.TransactionDate, t.Amount, t.Description,
                t.Status.ToString()))
            .ToList();

        var totalDeposits = materialized.Where(t => t.IsIncrease).Sum(t => t.Amount);
        var totalWithdrawals = materialized.Where(t => !t.IsIncrease).Sum(t => t.Amount);

        return new BankRegisterDto(lines, totalDeposits, totalWithdrawals, lines.Count);
    }
}
