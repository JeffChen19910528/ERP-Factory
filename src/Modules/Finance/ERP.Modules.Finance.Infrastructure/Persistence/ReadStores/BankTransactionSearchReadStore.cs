using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Bank.Dtos;
using ERP.Modules.Finance.Application.Bank.Mapping;
using ERP.Modules.Finance.Application.Bank.Queries.SearchBankTransactions;
using Microsoft.EntityFrameworkCore;
using BankTransactionStatus = global::ERP.Modules.Finance.Domain.Bank.BankTransactionStatus;
using BankTransactionType = global::ERP.Modules.Finance.Domain.Bank.BankTransactionType;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class BankTransactionSearchReadStore(FinanceDbContext dbContext) : IBankTransactionSearchReadStore
{
    public async Task<PagedResult<BankTransactionDto>> SearchAsync(SearchBankTransactionsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var transactions = dbContext.BankTransactions.AsNoTracking().Where(t => t.CompanyId == query.CompanyId).AsQueryable();

        if (query.BankAccountId.HasValue)
        {
            transactions = transactions.Where(t => t.BankAccountId == query.BankAccountId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.TransactionType) && Enum.TryParse<BankTransactionType>(query.TransactionType, true, out var type))
        {
            transactions = transactions.Where(t => t.TransactionType == type);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<BankTransactionStatus>(query.Status, true, out var status))
        {
            transactions = transactions.Where(t => t.Status == status);
        }

        var totalCount = await transactions.LongCountAsync(cancellationToken);

        var materialized = await transactions.ToListAsync(cancellationToken);
        var ordered = materialized.OrderByDescending(t => t.CreatedAt);

        var page = ordered.Skip((parameters.Page - 1) * parameters.PageSize).Take(parameters.PageSize).ToList();

        var items = page.Select(t => t.ToDto()).ToList();

        return new PagedResult<BankTransactionDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
