using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.CycleCounts.Dtos;
using ERP.Modules.Inventory.Application.CycleCounts.Queries.SearchCycleCountPlans;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

public sealed class CycleCountPlanSearchReadStore(InventoryDbContext dbContext) : ICycleCountPlanSearchReadStore
{
    public async Task<PagedResult<CycleCountPlanDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? warehouseId, CancellationToken cancellationToken = default)
    {
        var query = dbContext.CycleCountPlans.AsNoTracking().Include(p => p.Tasks).Where(p => p.CompanyId == companyId).AsQueryable();

        if (warehouseId.HasValue)
        {
            query = query.Where(p => p.WarehouseId == warehouseId.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(p => p.Code.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(p => p.Code) : query.OrderBy(p => p.Code),
            "planDate" => parameters.Descending ? query.OrderByDescending(p => p.PlanDate) : query.OrderBy(p => p.PlanDate),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var plans = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = plans.Select(p => new CycleCountPlanDto(
            p.Id, p.Code, p.WarehouseId, p.PlanDate, p.PlannedBy, p.PlannedByName, p.Remark, p.Status.ToString(), p.WorkflowInstanceId,
            p.Tasks.Select(t => new CycleCountTaskDto(
                t.Id, t.ProductId, t.LotNumber, t.BatchNumber, t.SystemQuantity, t.CountedQuantity, t.Variance,
                t.Status.ToString(), t.RecountCount, t.Remark)).ToArray()
        )).ToList();

        return new PagedResult<CycleCountPlanDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
