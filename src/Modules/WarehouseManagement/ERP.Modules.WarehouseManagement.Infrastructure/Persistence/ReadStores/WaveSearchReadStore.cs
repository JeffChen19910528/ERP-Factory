using ERP.Modules.WarehouseManagement.Application.Waves.Dtos;
using ERP.Modules.WarehouseManagement.Application.Waves.Mapping;
using ERP.Modules.WarehouseManagement.Application.Waves.Queries.SearchWaves;
using ERP.BuildingBlocks.Application.Queries;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.ReadStores;

public sealed class WaveSearchReadStore(WarehouseManagementDbContext dbContext) : IWaveSearchReadStore
{
    public async Task<PagedResult<WaveDto>> SearchAsync(SearchWavesQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var waves = dbContext.Waves.AsNoTracking().Include(w => w.Lines).Where(w => w.CompanyId == query.CompanyId).AsQueryable();

        if (query.Status.HasValue)
        {
            waves = waves.Where(w => w.Status == query.Status.Value);
        }

        var totalCount = await waves.LongCountAsync(cancellationToken);

        // SQLite (used by this module's own integration tests) cannot translate any ORDER BY or member
        // access over a DateTimeOffset column - the same limitation PickListSearchReadStore's own ordering
        // already works around. Materialize first, then order/page client-side.
        var materialized = await waves.ToListAsync(cancellationToken);
        var page = materialized
            .OrderByDescending(w => w.CreatedAt)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToList();

        var items = page.Select(w => w.ToDto()).ToList();

        return new PagedResult<WaveDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
