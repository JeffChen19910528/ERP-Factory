using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Dtos;
using MediatR;

namespace ERP.Modules.Dashboard.Application.DashboardDefinitions.Queries.SearchDashboardDefinitions;

public sealed record SearchDashboardDefinitionsQuery(
    Guid TenantId,
    string? Category,
    string? Status,
    PagedQueryParameters Parameters) : IQuery<PagedResult<DashboardDefinitionDto>>;

public interface IDashboardDefinitionSearchReadStore
{
    Task<PagedResult<DashboardDefinitionDto>> SearchAsync(
        Guid tenantId, string? category, string? status, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchDashboardDefinitionsQueryHandler(IDashboardDefinitionSearchReadStore readStore)
    : IRequestHandler<SearchDashboardDefinitionsQuery, PagedResult<DashboardDefinitionDto>>
{
    public Task<PagedResult<DashboardDefinitionDto>> Handle(SearchDashboardDefinitionsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.TenantId, request.Category, request.Status, request.Parameters, cancellationToken);
}
