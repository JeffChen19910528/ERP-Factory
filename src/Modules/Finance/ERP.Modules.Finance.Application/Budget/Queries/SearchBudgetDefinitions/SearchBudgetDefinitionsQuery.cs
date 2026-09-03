using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Budget.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Budget.Queries.SearchBudgetDefinitions;

public sealed record SearchBudgetDefinitionsQuery(
    Guid CompanyId, PagedQueryParameters Parameters, Guid? FiscalYearId, string? Scenario, string? Status)
    : IQuery<PagedResult<BudgetDefinitionDto>>;

public interface IBudgetDefinitionSearchReadStore
{
    Task<PagedResult<BudgetDefinitionDto>> SearchAsync(SearchBudgetDefinitionsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchBudgetDefinitionsQueryHandler(IBudgetDefinitionSearchReadStore readStore)
    : IRequestHandler<SearchBudgetDefinitionsQuery, PagedResult<BudgetDefinitionDto>>
{
    public Task<PagedResult<BudgetDefinitionDto>> Handle(SearchBudgetDefinitionsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
