using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Budget.Dtos;
using ERP.Modules.Finance.Application.Budget.Mapping;
using ERP.Modules.Finance.Application.Budget.Queries.SearchBudgetDefinitions;
using Microsoft.EntityFrameworkCore;
using BudgetDefinitionStatus = global::ERP.Modules.Finance.Domain.Budget.BudgetDefinitionStatus;
using BudgetScenario = global::ERP.Modules.Finance.Domain.Budget.BudgetScenario;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class BudgetDefinitionSearchReadStore(FinanceDbContext dbContext) : IBudgetDefinitionSearchReadStore
{
    public async Task<PagedResult<BudgetDefinitionDto>> SearchAsync(
        SearchBudgetDefinitionsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var definitions = dbContext.BudgetDefinitions.AsNoTracking()
            .Include(d => d.Versions)
            .ThenInclude(v => v.Lines)
            .Where(d => d.CompanyId == query.CompanyId)
            .AsQueryable();

        if (query.FiscalYearId.HasValue)
        {
            definitions = definitions.Where(d => d.FiscalYearId == query.FiscalYearId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Scenario) && Enum.TryParse<BudgetScenario>(query.Scenario, true, out var scenario))
        {
            definitions = definitions.Where(d => d.Scenario == scenario);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<BudgetDefinitionStatus>(query.Status, true, out var status))
        {
            definitions = definitions.Where(d => d.Status == status);
        }

        var totalCount = await definitions.LongCountAsync(cancellationToken);

        var materialized = await definitions.ToListAsync(cancellationToken);
        var ordered = materialized.OrderByDescending(d => d.CreatedAt);

        var page = ordered.Skip((parameters.Page - 1) * parameters.PageSize).Take(parameters.PageSize).ToList();

        var items = page.Select(d => d.ToDto()).ToList();

        return new PagedResult<BudgetDefinitionDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
