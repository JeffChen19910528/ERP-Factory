using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Mapping;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Queries.SearchDashboardDefinitions;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Dashboard.Infrastructure.Persistence.ReadStores;

public sealed class DashboardDefinitionSearchReadStore(DashboardDbContext dbContext) : IDashboardDefinitionSearchReadStore
{
    public async Task<PagedResult<Application.DashboardDefinitions.Dtos.DashboardDefinitionDto>> SearchAsync(
        Guid tenantId,
        string? category,
        string? status,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.DashboardDefinitions.AsNoTracking().Include(d => d.Widgets).Where(d => d.TenantId == tenantId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(d => d.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<DashboardDefinitionStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(d => d.Status == parsedStatus);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(d => d.Code.Contains(keyword) || d.Name.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(d => d.Code) : query.OrderBy(d => d.Code),
            "createdAt" => parameters.Descending ? query.OrderByDescending(d => d.CreatedAt) : query.OrderBy(d => d.CreatedAt),
            _ => query.OrderBy(d => d.Name)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var definitions = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = definitions.Select(d => d.ToDto()).ToList();

        return new PagedResult<Application.DashboardDefinitions.Dtos.DashboardDefinitionDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
