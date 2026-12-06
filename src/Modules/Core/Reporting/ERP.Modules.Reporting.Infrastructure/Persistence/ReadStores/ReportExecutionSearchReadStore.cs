using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Reporting.Application.ReportExecutions.Dtos;
using ERP.Modules.Reporting.Application.ReportExecutions.Mapping;
using ERP.Modules.Reporting.Application.ReportExecutions.Queries.SearchExecutionHistory;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Reporting.Infrastructure.Persistence.ReadStores;

public sealed class ReportExecutionSearchReadStore(ReportingDbContext dbContext) : IReportExecutionSearchReadStore
{
    public async Task<PagedResult<ReportExecutionDto>> SearchAsync(
        Guid tenantId,
        Guid? reportDefinitionId,
        string? status,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.ReportExecutions.AsNoTracking().Where(r => r.TenantId == tenantId).AsQueryable();

        if (reportDefinitionId is not null)
        {
            query = query.Where(r => r.ReportDefinitionId == reportDefinitionId);
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ReportExecutionStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(r => r.Status == parsedStatus);
        }

        query = parameters.Descending ? query.OrderByDescending(r => r.RequestedAt) : query.OrderBy(r => r.RequestedAt);

        var totalCount = await query.LongCountAsync(cancellationToken);

        var executions = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = executions.Select(r => r.ToDto()).ToList();

        return new PagedResult<ReportExecutionDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
