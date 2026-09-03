using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Reporting.Application.ReportDefinitions.Dtos;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportDefinitions.Queries.SearchReportDefinitions;

public sealed record SearchReportDefinitionsQuery(
    Guid TenantId,
    string? ProviderKey,
    string? Status,
    string? Code,
    PagedQueryParameters Parameters) : IQuery<PagedResult<ReportDefinitionDto>>;

public interface IReportDefinitionSearchReadStore
{
    Task<PagedResult<ReportDefinitionDto>> SearchAsync(
        Guid tenantId, string? providerKey, string? status, string? code, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchReportDefinitionsQueryHandler(IReportDefinitionSearchReadStore readStore)
    : IRequestHandler<SearchReportDefinitionsQuery, PagedResult<ReportDefinitionDto>>
{
    public Task<PagedResult<ReportDefinitionDto>> Handle(SearchReportDefinitionsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.TenantId, request.ProviderKey, request.Status, request.Code, request.Parameters, cancellationToken);
}
