using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Reporting.Application.ReportSchedules.Dtos;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportSchedules.Queries.SearchReportSchedules;

public sealed record SearchReportSchedulesQuery(
    Guid TenantId,
    Guid? ReportDefinitionId,
    PagedQueryParameters Parameters) : IQuery<PagedResult<ReportScheduleDto>>;

public interface IReportScheduleSearchReadStore
{
    Task<PagedResult<ReportScheduleDto>> SearchAsync(
        Guid tenantId, Guid? reportDefinitionId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchReportSchedulesQueryHandler(IReportScheduleSearchReadStore readStore)
    : IRequestHandler<SearchReportSchedulesQuery, PagedResult<ReportScheduleDto>>
{
    public Task<PagedResult<ReportScheduleDto>> Handle(SearchReportSchedulesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.TenantId, request.ReportDefinitionId, request.Parameters, cancellationToken);
}
