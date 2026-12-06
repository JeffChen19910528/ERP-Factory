using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.PurchaseReturns.Dtos;
using ERP.Modules.Purchase.Application.PurchaseReturns.Queries.SearchPurchaseReturns;
using Microsoft.EntityFrameworkCore;
using PurchaseReturnStatus = global::ERP.Modules.Purchase.Domain.PurchaseReturns.PurchaseReturnStatus;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.ReadStores;

public sealed class PurchaseReturnSearchReadStore(PurchaseDbContext dbContext) : IPurchaseReturnSearchReadStore
{
    public async Task<PagedResult<PurchaseReturnDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? goodsReceiptId, CancellationToken cancellationToken = default)
    {
        var query = dbContext.PurchaseReturns.AsNoTracking().Include(r => r.Lines).Where(r => r.CompanyId == companyId).AsQueryable();

        if (goodsReceiptId.HasValue)
        {
            query = query.Where(r => r.GoodsReceiptId == goodsReceiptId.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(r => r.Code.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(r => r.Code) : query.OrderBy(r => r.Code),
            "returnDate" => parameters.Descending ? query.OrderByDescending(r => r.ReturnDate) : query.OrderBy(r => r.ReturnDate),
            _ => query.OrderByDescending(r => r.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var purchaseReturns = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = purchaseReturns.Select(r => new PurchaseReturnDto(
            r.Id, r.Code, r.GoodsReceiptId, r.PurchaseOrderId, r.SupplierId, r.ReturnReason, r.ReturnDate, r.Remark,
            r.Status.ToString(), r.WorkflowInstanceId,
            r.Lines.Select(l => new PurchaseReturnLineDto(
                l.Id, l.SourceGoodsReceiptLineId, l.ProductId, l.WarehouseId, l.Quantity, l.LotNumber, l.BatchNumber, l.Remark)).ToArray()
        )).ToList();

        return new PagedResult<PurchaseReturnDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }

    public async Task<IReadOnlyDictionary<Guid, decimal>> GetReturnedQuantityAsync(
        IReadOnlyCollection<Guid> goodsReceiptLineIds, CancellationToken cancellationToken = default)
    {
        if (goodsReceiptLineIds.Count == 0)
        {
            return new Dictionary<Guid, decimal>();
        }

        var totals = await dbContext.PurchaseReturns.AsNoTracking()
            .Where(r => r.Status != PurchaseReturnStatus.Cancelled)
            .SelectMany(r => r.Lines)
            .Where(l => goodsReceiptLineIds.Contains(l.SourceGoodsReceiptLineId))
            .GroupBy(l => l.SourceGoodsReceiptLineId)
            .Select(g => new { GoodsReceiptLineId = g.Key, Returned = g.Sum(l => l.Quantity) })
            .ToListAsync(cancellationToken);

        return totals.ToDictionary(t => t.GoodsReceiptLineId, t => t.Returned);
    }
}
