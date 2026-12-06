using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Bank.Dtos;
using ERP.Modules.Finance.Application.Bank.Mapping;
using ERP.Modules.Finance.Application.Bank.Queries.SearchBankStatements;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class BankStatementSearchReadStore(FinanceDbContext dbContext) : IBankStatementSearchReadStore
{
    public async Task<PagedResult<BankStatementDto>> SearchAsync(SearchBankStatementsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var statements = dbContext.BankStatements.AsNoTracking().Include(s => s.Lines).Where(s => s.CompanyId == query.CompanyId).AsQueryable();

        if (query.BankAccountId.HasValue)
        {
            statements = statements.Where(s => s.BankAccountId == query.BankAccountId.Value);
        }

        var totalCount = await statements.LongCountAsync(cancellationToken);

        var materialized = await statements.ToListAsync(cancellationToken);
        var ordered = materialized.OrderByDescending(s => s.StatementDate);

        var page = ordered.Skip((parameters.Page - 1) * parameters.PageSize).Take(parameters.PageSize).ToList();

        var items = page.Select(s => s.ToDto()).ToList();

        return new PagedResult<BankStatementDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
