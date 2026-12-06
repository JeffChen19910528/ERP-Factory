using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Reporting.Application.ReportDefinitions.Dtos;
using ERP.Modules.Reporting.Application.ReportDefinitions.Mapping;
using ERP.Modules.Reporting.Application.ReportDefinitions.Queries.SearchReportDefinitions;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Reporting.Infrastructure.Persistence.ReadStores;

public sealed class ReportDefinitionSearchReadStore(ReportingDbContext dbContext) : IReportDefinitionSearchReadStore
{
    public async Task<PagedResult<ReportDefinitionDto>> SearchAsync(
        Guid tenantId,
        string? providerKey,
        string? status,
        string? code,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.ReportDefinitions.AsNoTracking().Where(r => r.TenantId == tenantId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(providerKey))
        {
            query = query.Where(r => r.ProviderKey == providerKey);
        }

        if (!string.IsNullOrWhiteSpace(code))
        {
            query = query.Where(r => r.Code == code);
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ReportDefinitionStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(r => r.Status == parsedStatus);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(r => r.Code.Contains(keyword) || r.Name.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(r => r.Code) : query.OrderBy(r => r.Code),
            "createdAt" => parameters.Descending ? query.OrderByDescending(r => r.CreatedAt) : query.OrderBy(r => r.CreatedAt),
            _ => query.OrderBy(r => r.Name)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var definitions = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = definitions.Select(r => r.ToDto()).ToList();

        return new PagedResult<ReportDefinitionDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
