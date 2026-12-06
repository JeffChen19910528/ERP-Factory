using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Cash.Dtos;
using ERP.Modules.Finance.Application.Cash.Mapping;
using ERP.Modules.Finance.Application.Cash.Queries.SearchCashAccounts;
using Microsoft.EntityFrameworkCore;
using CashAccountStatus = global::ERP.Modules.Finance.Domain.Cash.CashAccountStatus;
using CashAccountType = global::ERP.Modules.Finance.Domain.Cash.CashAccountType;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class CashAccountSearchReadStore(FinanceDbContext dbContext) : ICashAccountSearchReadStore
{
    public async Task<PagedResult<CashAccountDto>> SearchAsync(SearchCashAccountsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var accounts = dbContext.CashAccounts.AsNoTracking().Where(a => a.CompanyId == query.CompanyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.CashAccountType) && Enum.TryParse<CashAccountType>(query.CashAccountType, true, out var type))
        {
            accounts = accounts.Where(a => a.CashAccountType == type);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<CashAccountStatus>(query.Status, true, out var status))
        {
            accounts = accounts.Where(a => a.Status == status);
        }

        var totalCount = await accounts.LongCountAsync(cancellationToken);

        var materialized = await accounts.ToListAsync(cancellationToken);
        var ordered = materialized.OrderBy(a => a.AccountCode);

        var page = ordered.Skip((parameters.Page - 1) * parameters.PageSize).Take(parameters.PageSize).ToList();

        var items = page.Select(a => a.ToDto()).ToList();

        return new PagedResult<CashAccountDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
