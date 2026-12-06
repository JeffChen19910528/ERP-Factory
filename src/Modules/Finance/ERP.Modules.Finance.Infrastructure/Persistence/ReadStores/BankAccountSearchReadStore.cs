using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Bank.Dtos;
using ERP.Modules.Finance.Application.Bank.Mapping;
using ERP.Modules.Finance.Application.Bank.Queries.SearchBankAccounts;
using Microsoft.EntityFrameworkCore;
using BankAccountStatus = global::ERP.Modules.Finance.Domain.Bank.BankAccountStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class BankAccountSearchReadStore(FinanceDbContext dbContext) : IBankAccountSearchReadStore
{
    public async Task<PagedResult<BankAccountDto>> SearchAsync(SearchBankAccountsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var accounts = dbContext.BankAccounts.AsNoTracking().Where(a => a.CompanyId == query.CompanyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<BankAccountStatus>(query.Status, true, out var status))
        {
            accounts = accounts.Where(a => a.Status == status);
        }

        var totalCount = await accounts.LongCountAsync(cancellationToken);

        var materialized = await accounts.ToListAsync(cancellationToken);
        var ordered = materialized.OrderBy(a => a.AccountCode);

        var page = ordered.Skip((parameters.Page - 1) * parameters.PageSize).Take(parameters.PageSize).ToList();

        var items = page.Select(a => a.ToDto()).ToList();

        return new PagedResult<BankAccountDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
