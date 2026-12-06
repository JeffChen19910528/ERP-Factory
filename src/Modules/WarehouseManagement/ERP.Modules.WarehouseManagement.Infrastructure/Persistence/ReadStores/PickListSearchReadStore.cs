using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.Picking.Dtos;
using ERP.Modules.WarehouseManagement.Application.Picking.Mapping;
using ERP.Modules.WarehouseManagement.Application.Picking.Queries.SearchPickLists;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.ReadStores;

public sealed class PickListSearchReadStore(WarehouseManagementDbContext dbContext) : IPickListSearchReadStore
{
    public async Task<PagedResult<PickListDto>> SearchAsync(SearchPickListsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var pickLists = dbContext.PickLists.AsNoTracking().Include(p => p.Lines).Where(p => p.CompanyId == query.CompanyId).AsQueryable();

        if (query.Status.HasValue)
        {
            pickLists = pickLists.Where(p => p.Status == query.Status.Value);
        }

        var totalCount = await pickLists.LongCountAsync(cancellationToken);

        // SQLite (used by this module's own integration tests) cannot translate any ORDER BY or member
        // access over a DateTimeOffset column - the same limitation BinSearchReadStore/
        // PutAwayTaskSearchReadStore already worked around. Materialize first, then order/page client-side.
        var materialized = await pickLists.ToListAsync(cancellationToken);
        var page = materialized
            .OrderByDescending(p => p.CreatedAt)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToList();

        var items = page.Select(p => p.ToDto()).ToList();

        return new PagedResult<PickListDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
