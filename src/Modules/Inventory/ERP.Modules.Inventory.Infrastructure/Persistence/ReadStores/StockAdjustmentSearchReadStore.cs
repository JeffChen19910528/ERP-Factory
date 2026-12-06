using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.StockAdjustments.Dtos;
using ERP.Modules.Inventory.Application.StockAdjustments.Queries.SearchStockAdjustments;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

public sealed class StockAdjustmentSearchReadStore(InventoryDbContext dbContext) : IStockAdjustmentSearchReadStore
{
    public async Task<PagedResult<StockAdjustmentDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query = dbContext.StockAdjustments.AsNoTracking().Include(a => a.Lines).Where(a => a.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(a => a.Code.Contains(keyword) || a.Reason.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(a => a.Code) : query.OrderBy(a => a.Code),
            _ => query.OrderByDescending(a => a.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var adjustments = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = adjustments.Select(a => new StockAdjustmentDto(
            a.Id, a.Code, a.Reason, a.ReferenceDocumentType, a.ReferenceDocumentId, a.RequestedBy, a.RequestedByName,
            a.Remark, a.Status.ToString(), a.WorkflowInstanceId,
            a.Lines.Select(l => new StockAdjustmentLineDto(
                l.Id, l.ProductId, l.WarehouseId, l.LotNumber, l.BatchNumber, l.Direction.ToString(), l.Quantity, l.Remark)).ToArray()
        )).ToList();

        return new PagedResult<StockAdjustmentDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
