using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Accounts.Dtos;
using ERP.Modules.Finance.Application.Accounts.Queries.SearchAccounts;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class AccountSearchReadStore(FinanceDbContext dbContext) : IAccountSearchReadStore
{
    public async Task<PagedResult<AccountDto>> SearchAsync(SearchAccountsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var accounts = dbContext.Accounts.AsNoTracking().Where(a => a.CompanyId == query.CompanyId).AsQueryable();

        if (query.ParentAccountId.HasValue)
        {
            accounts = accounts.Where(a => a.ParentAccountId == query.ParentAccountId.Value);
        }

        if (query.AccountGroup.HasValue)
        {
            accounts = accounts.Where(a => a.AccountGroup == query.AccountGroup.Value);
        }

        if (query.AccountCategory.HasValue)
        {
            accounts = accounts.Where(a => a.AccountCategory == query.AccountCategory.Value);
        }

        if (query.AccountType.HasValue)
        {
            accounts = accounts.Where(a => a.AccountType == query.AccountType.Value);
        }

        if (query.Status.HasValue)
        {
            accounts = accounts.Where(a => a.Status == query.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            accounts = accounts.Where(a => a.AccountCode.Contains(keyword) || a.AccountName.Contains(keyword));
        }

        var totalCount = await accounts.LongCountAsync(cancellationToken);

        // SQLite (this platform's integration-test provider) cannot translate ORDER BY over a
        // DateTimeOffset column, so the default sort is applied client-side after materializing the
        // filtered set - mirrors WarehouseManagement's own BinSearchReadStore convention exactly.
        var materialized = await accounts.ToListAsync(cancellationToken);
        IEnumerable<Domain.Accounts.Account> ordered = parameters.Sort switch
        {
            "code" => parameters.Descending ? materialized.OrderByDescending(a => a.AccountCode) : materialized.OrderBy(a => a.AccountCode),
            "name" => parameters.Descending ? materialized.OrderByDescending(a => a.AccountName) : materialized.OrderBy(a => a.AccountName),
            _ => materialized.OrderByDescending(a => a.CreatedAt)
        };

        var page = ordered
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToList();

        var items = page.Select(a => new AccountDto(
            a.Id, a.AccountCode, a.AccountName, a.AccountGroup.ToString(), a.AccountCategory.ToString(), a.AccountType.ToString(),
            a.ParentAccountId, a.IsPostingAllowed, a.CurrencyId, a.Status.ToString(), a.EffectiveDate, a.ClosingDate, a.Remark)).ToList();

        return new PagedResult<AccountDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
