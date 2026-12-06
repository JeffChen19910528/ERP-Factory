using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.PutAway.Dtos;
using ERP.Modules.WarehouseManagement.Application.PutAway.Queries.SearchPutAwayTasks;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.ReadStores;

public sealed class PutAwayTaskSearchReadStore(WarehouseManagementDbContext dbContext) : IPutAwayTaskSearchReadStore
{
    public async Task<PagedResult<PutAwayTaskDto>> SearchAsync(SearchPutAwayTasksQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var tasks = dbContext.PutAwayTasks.AsNoTracking().Where(t => t.CompanyId == query.CompanyId).AsQueryable();

        if (query.Status.HasValue)
        {
            tasks = tasks.Where(t => t.Status == query.Status.Value);
        }

        var totalCount = await tasks.LongCountAsync(cancellationToken);

        // See BinSearchReadStore's identical comment: SQLite cannot translate any ORDER BY or member
        // access over a DateTimeOffset column, so ordering happens client-side after materializing.
        var materialized = await tasks.ToListAsync(cancellationToken);
        var page = materialized
            .OrderByDescending(t => t.CreatedAt)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToList();

        var items = page.Select(t => new PutAwayTaskDto(
            t.Id, t.WarehouseTaskId, t.Strategy.ToString(), t.SuggestedBinId, t.IsDirected, t.Status.ToString(), t.ConfirmedBinId,
            t.IsItemConfirmed, t.ConfirmedLotNumber, t.ConfirmedBatchNumber, t.ConfirmedSerialNumbers, t.ExceptionReason)).ToList();

        return new PagedResult<PutAwayTaskDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
