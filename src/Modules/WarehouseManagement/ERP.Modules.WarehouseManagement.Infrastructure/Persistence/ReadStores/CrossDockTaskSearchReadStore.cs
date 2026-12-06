using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Dtos;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Queries.SearchCrossDockTasks;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.ReadStores;

public sealed class CrossDockTaskSearchReadStore(WarehouseManagementDbContext dbContext) : ICrossDockTaskSearchReadStore
{
    public async Task<PagedResult<CrossDockTaskDto>> SearchAsync(SearchCrossDockTasksQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var tasks = dbContext.CrossDockTasks.AsNoTracking().Where(t => t.CompanyId == query.CompanyId).AsQueryable();

        if (query.Status.HasValue)
        {
            tasks = tasks.Where(t => t.Status == query.Status.Value);
        }

        var totalCount = await tasks.LongCountAsync(cancellationToken);

        // See BinSearchReadStore's/PutAwayTaskSearchReadStore's identical comment: SQLite cannot translate
        // any ORDER BY or member access over a DateTimeOffset column, so ordering happens client-side after
        // materializing.
        var materialized = await tasks.ToListAsync(cancellationToken);
        var page = materialized
            .OrderByDescending(t => t.CreatedAt)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToList();

        var items = page.Select(t => new CrossDockTaskDto(
            t.Id, t.WarehouseTaskId, t.SourceBinId, t.DestinationBinId, t.Status.ToString(), t.IsSourceBinConfirmed, t.IsItemConfirmed,
            t.IsDestinationBinConfirmed, t.ConfirmedLotNumber, t.ConfirmedBatchNumber, t.ConfirmedSerialNumbers, t.ExceptionReason,
            t.SourceReferenceType, t.SourceReferenceId, t.DemandReferenceType, t.DemandReferenceId, t.Remark)).ToList();

        return new PagedResult<CrossDockTaskDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
