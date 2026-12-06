using ERP.Modules.Finance.Application.Cash.Dtos;
using ERP.Modules.Finance.Application.Cash.Queries.GetCashRegister;
using Microsoft.EntityFrameworkCore;
using CashTransactionStatus = global::ERP.Modules.Finance.Domain.Cash.CashTransactionStatus;
using CashTransactionType = global::ERP.Modules.Finance.Domain.Cash.CashTransactionType;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class CashRegisterReadStore(FinanceDbContext dbContext) : ICashRegisterReadStore
{
    public async Task<CashRegisterDto> GetAsync(GetCashRegisterQuery query, CancellationToken cancellationToken = default)
    {
        var transactions = dbContext.CashTransactions.AsNoTracking()
            .Where(t => t.CompanyId == query.CompanyId && t.Status == CashTransactionStatus.Posted)
            .AsQueryable();

        if (query.CashAccountId.HasValue)
        {
            transactions = transactions.Where(t => t.CashAccountId == query.CashAccountId.Value);
        }

        if (query.DateFrom.HasValue)
        {
            transactions = transactions.Where(t => t.TransactionDate >= query.DateFrom.Value);
        }

        if (query.DateTo.HasValue)
        {
            transactions = transactions.Where(t => t.TransactionDate <= query.DateTo.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.TransactionType) && Enum.TryParse<CashTransactionType>(query.TransactionType, true, out var type))
        {
            transactions = transactions.Where(t => t.TransactionType == type);
        }

        var materialized = await transactions.OrderBy(t => t.TransactionDate).ToListAsync(cancellationToken);

        var lines = materialized
            .Select(t => new CashRegisterLineDto(
                t.Id, t.TransactionNumber, t.CashAccountId, t.TransactionType.ToString(), t.TransactionDate, t.Amount, t.Description,
                t.Status.ToString()))
            .ToList();

        var totalReceipts = materialized.Where(t => t.IsIncrease).Sum(t => t.Amount);
        var totalPayments = materialized.Where(t => !t.IsIncrease).Sum(t => t.Amount);

        return new CashRegisterDto(lines, totalReceipts, totalPayments, lines.Count);
    }
}
