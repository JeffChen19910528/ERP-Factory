using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Dtos;
using MediatR;

namespace ERP.Modules.RuleEngine.Application.RuleDefinitions.Queries.SearchRuleDefinitions;

public sealed record SearchRuleDefinitionsQuery(
    Guid TenantId,
    string? Category,
    string? Status,
    string? Code,
    PagedQueryParameters Parameters) : IQuery<PagedResult<RuleDefinitionDto>>;

public interface IRuleDefinitionSearchReadStore
{
    Task<PagedResult<RuleDefinitionDto>> SearchAsync(
        Guid tenantId, string? category, string? status, string? code, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchRuleDefinitionsQueryHandler(IRuleDefinitionSearchReadStore readStore)
    : IRequestHandler<SearchRuleDefinitionsQuery, PagedResult<RuleDefinitionDto>>
{
    public Task<PagedResult<RuleDefinitionDto>> Handle(SearchRuleDefinitionsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.TenantId, request.Category, request.Status, request.Code, request.Parameters, cancellationToken);
}
