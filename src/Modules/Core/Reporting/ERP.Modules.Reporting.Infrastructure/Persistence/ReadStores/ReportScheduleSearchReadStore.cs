using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Reporting.Application.ReportSchedules.Dtos;
using ERP.Modules.Reporting.Application.ReportSchedules.Mapping;
using ERP.Modules.Reporting.Application.ReportSchedules.Queries.SearchReportSchedules;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Reporting.Infrastructure.Persistence.ReadStores;

public sealed class ReportScheduleSearchReadStore(ReportingDbContext dbContext) : IReportScheduleSearchReadStore
{
    public async Task<PagedResult<ReportScheduleDto>> SearchAsync(
        Guid tenantId,
        Guid? reportDefinitionId,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.ReportSchedules.AsNoTracking().Where(r => r.TenantId == tenantId).AsQueryable();

        if (reportDefinitionId is not null)
        {
            query = query.Where(r => r.ReportDefinitionId == reportDefinitionId);
        }

        query = parameters.Descending ? query.OrderByDescending(r => r.Name) : query.OrderBy(r => r.Name);

        var totalCount = await query.LongCountAsync(cancellationToken);

        var schedules = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = schedules.Select(r => r.ToDto()).ToList();

        return new PagedResult<ReportScheduleDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
