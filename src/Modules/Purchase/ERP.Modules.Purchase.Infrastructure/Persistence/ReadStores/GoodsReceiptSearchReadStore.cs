using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.GoodsReceipts.Dtos;
using ERP.Modules.Purchase.Application.GoodsReceipts.Queries.SearchGoodsReceipts;
using Microsoft.EntityFrameworkCore;
using GoodsReceiptStatus = global::ERP.Modules.Purchase.Domain.GoodsReceipts.GoodsReceiptStatus;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.ReadStores;

public sealed class GoodsReceiptSearchReadStore(PurchaseDbContext dbContext) : IGoodsReceiptSearchReadStore
{
    public async Task<PagedResult<GoodsReceiptDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? purchaseOrderId, CancellationToken cancellationToken = default)
    {
        var query = dbContext.GoodsReceipts.AsNoTracking().Include(r => r.Lines).Where(r => r.CompanyId == companyId).AsQueryable();

        if (purchaseOrderId.HasValue)
        {
            query = query.Where(r => r.PurchaseOrderId == purchaseOrderId.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(r => r.Code.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(r => r.Code) : query.OrderBy(r => r.Code),
            "receiptDate" => parameters.Descending ? query.OrderByDescending(r => r.ReceiptDate) : query.OrderBy(r => r.ReceiptDate),
            _ => query.OrderByDescending(r => r.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var receipts = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = receipts.Select(r => new GoodsReceiptDto(
            r.Id, r.Code, r.PurchaseOrderId, r.ReceiverId, r.ReceiverName, r.ReceiptDate, r.InspectionStatus.ToString(),
            r.Remark, r.Status.ToString(), r.WorkflowInstanceId,
            r.Lines.Select(l => new GoodsReceiptLineDto(
                l.Id, l.SourcePurchaseOrderLineId, l.ProductId, l.WarehouseId, l.Quantity, l.LotNumber, l.BatchNumber,
                l.SerialNumbers, l.Remark)).ToArray()
        )).ToList();

        return new PagedResult<GoodsReceiptDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }

    public async Task<IReadOnlyDictionary<Guid, decimal>> GetReceivedQuantityAsync(
        IReadOnlyCollection<Guid> purchaseOrderLineIds, CancellationToken cancellationToken = default)
    {
        if (purchaseOrderLineIds.Count == 0)
        {
            return new Dictionary<Guid, decimal>();
        }

        var totals = await dbContext.GoodsReceipts.AsNoTracking()
            .Where(r => r.Status != GoodsReceiptStatus.Cancelled)
            .SelectMany(r => r.Lines)
            .Where(l => purchaseOrderLineIds.Contains(l.SourcePurchaseOrderLineId))
            .GroupBy(l => l.SourcePurchaseOrderLineId)
            .Select(g => new { PurchaseOrderLineId = g.Key, Received = g.Sum(l => l.Quantity) })
            .ToListAsync(cancellationToken);

        return totals.ToDictionary(t => t.PurchaseOrderLineId, t => t.Received);
    }
}
