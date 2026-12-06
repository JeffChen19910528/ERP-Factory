using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.StockTransfers.Dtos;
using ERP.Modules.Inventory.Application.StockTransfers.Queries.SearchStockTransfers;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

public sealed class StockTransferSearchReadStore(InventoryDbContext dbContext) : IStockTransferSearchReadStore
{
    public async Task<PagedResult<StockTransferDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query = dbContext.StockTransfers.AsNoTracking().Include(t => t.Lines).Where(t => t.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(t => t.Code.Contains(keyword) || t.TransferReason.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(t => t.Code) : query.OrderBy(t => t.Code),
            "transferDate" => parameters.Descending ? query.OrderByDescending(t => t.TransferDate) : query.OrderBy(t => t.TransferDate),
            _ => query.OrderByDescending(t => t.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var transfers = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = transfers.Select(t => new StockTransferDto(
            t.Id, t.Code, t.SourceWarehouseId, t.DestinationWarehouseId, t.TransferReason, t.TransferDate, t.RequestedBy,
            t.RequestedByName, t.Remark, t.Status.ToString(), t.WorkflowInstanceId,
            t.Lines.Select(l => new StockTransferLineDto(
                l.Id, l.ProductId, l.LotNumber, l.BatchNumber, l.SourceZoneCode, l.DestinationZoneCode, l.Quantity, l.Remark)).ToArray()
        )).ToList();

        return new PagedResult<StockTransferDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
