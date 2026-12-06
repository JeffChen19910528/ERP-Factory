using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Dtos;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.SearchWarehouseTasks;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.ReadStores;

public sealed class WarehouseTaskSearchReadStore(WarehouseManagementDbContext dbContext) : IWarehouseTaskSearchReadStore
{
    public async Task<PagedResult<WarehouseTaskDto>> SearchAsync(SearchWarehouseTasksQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var tasks = dbContext.WarehouseTasks.AsNoTracking().Where(t => t.CompanyId == query.CompanyId).AsQueryable();

        if (query.WarehouseId.HasValue)
        {
            tasks = tasks.Where(t => t.WarehouseId == query.WarehouseId.Value);
        }

        if (query.ProductId.HasValue)
        {
            tasks = tasks.Where(t => t.ProductId == query.ProductId.Value);
        }

        if (query.TaskType.HasValue)
        {
            tasks = tasks.Where(t => t.TaskType == query.TaskType.Value);
        }

        if (query.Status.HasValue)
        {
            tasks = tasks.Where(t => t.Status == query.Status.Value);
        }

        if (query.Priority.HasValue)
        {
            tasks = tasks.Where(t => t.Priority == query.Priority.Value);
        }

        if (query.AssignedToUserId.HasValue)
        {
            tasks = tasks.Where(t => t.AssignedToUserId == query.AssignedToUserId.Value);
        }

        var totalCount = await tasks.LongCountAsync(cancellationToken);

        // See BinSearchReadStore's identical comment: SQLite cannot translate any ORDER BY or member
        // access over a DateTimeOffset column, so the default sort happens client-side after
        // materializing the filtered set.
        var materialized = await tasks.ToListAsync(cancellationToken);
        IEnumerable<Domain.WarehouseTasks.WarehouseTask> ordered = parameters.Sort switch
        {
            "priority" => parameters.Descending ? materialized.OrderByDescending(t => t.Priority) : materialized.OrderBy(t => t.Priority),
            "status" => parameters.Descending ? materialized.OrderByDescending(t => t.Status) : materialized.OrderBy(t => t.Status),
            _ => materialized.OrderByDescending(t => t.CreatedAt)
        };

        var page = ordered
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToList();

        var items = page.Select(t => new WarehouseTaskDto(
            t.Id, t.TaskType.ToString(), t.WarehouseId, t.ProductId, t.Quantity, t.LotNumber, t.BatchNumber, t.SerialNumbers,
            t.SourceBinId, t.DestinationBinId, t.Priority.ToString(), t.Status.ToString(), t.AssignedToUserId,
            t.AssignedToUserName, t.SourceReferenceType, t.SourceReferenceId, t.Remark)).ToList();

        return new PagedResult<WarehouseTaskDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
