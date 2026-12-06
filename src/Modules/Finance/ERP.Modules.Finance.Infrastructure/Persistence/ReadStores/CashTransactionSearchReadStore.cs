using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Cash.Dtos;
using ERP.Modules.Finance.Application.Cash.Mapping;
using ERP.Modules.Finance.Application.Cash.Queries.SearchCashTransactions;
using Microsoft.EntityFrameworkCore;
using CashTransactionStatus = global::ERP.Modules.Finance.Domain.Cash.CashTransactionStatus;
using CashTransactionType = global::ERP.Modules.Finance.Domain.Cash.CashTransactionType;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class CashTransactionSearchReadStore(FinanceDbContext dbContext) : ICashTransactionSearchReadStore
{
    public async Task<PagedResult<CashTransactionDto>> SearchAsync(SearchCashTransactionsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var transactions = dbContext.CashTransactions.AsNoTracking().Where(t => t.CompanyId == query.CompanyId).AsQueryable();

        if (query.CashAccountId.HasValue)
        {
            transactions = transactions.Where(t => t.CashAccountId == query.CashAccountId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.TransactionType) && Enum.TryParse<CashTransactionType>(query.TransactionType, true, out var type))
        {
            transactions = transactions.Where(t => t.TransactionType == type);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<CashTransactionStatus>(query.Status, true, out var status))
        {
            transactions = transactions.Where(t => t.Status == status);
        }

        var totalCount = await transactions.LongCountAsync(cancellationToken);

        var materialized = await transactions.ToListAsync(cancellationToken);
        var ordered = materialized.OrderByDescending(t => t.CreatedAt);

        var page = ordered.Skip((parameters.Page - 1) * parameters.PageSize).Take(parameters.PageSize).ToList();

        var items = page.Select(t => t.ToDto()).ToList();

        return new PagedResult<CashTransactionDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
