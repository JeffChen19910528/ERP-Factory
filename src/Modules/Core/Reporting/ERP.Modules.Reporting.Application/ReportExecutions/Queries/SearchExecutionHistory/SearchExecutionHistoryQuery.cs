using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Reporting.Application.ReportExecutions.Dtos;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportExecutions.Queries.SearchExecutionHistory;

public sealed record SearchExecutionHistoryQuery(
    Guid TenantId,
    Guid? ReportDefinitionId,
    string? Status,
    PagedQueryParameters Parameters) : IQuery<PagedResult<ReportExecutionDto>>;

public interface IReportExecutionSearchReadStore
{
    Task<PagedResult<ReportExecutionDto>> SearchAsync(
        Guid tenantId, Guid? reportDefinitionId, string? status, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchExecutionHistoryQueryHandler(IReportExecutionSearchReadStore readStore)
    : IRequestHandler<SearchExecutionHistoryQuery, PagedResult<ReportExecutionDto>>
{
    public Task<PagedResult<ReportExecutionDto>> Handle(SearchExecutionHistoryQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.TenantId, request.ReportDefinitionId, request.Status, request.Parameters, cancellationToken);
}
