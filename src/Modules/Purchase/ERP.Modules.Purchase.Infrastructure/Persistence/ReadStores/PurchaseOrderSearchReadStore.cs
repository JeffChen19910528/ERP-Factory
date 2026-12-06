using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.PurchaseOrders.Dtos;
using ERP.Modules.Purchase.Application.PurchaseOrders.Queries.SearchPurchaseOrders;
using Microsoft.EntityFrameworkCore;
using PurchaseOrderStatus = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrderStatus;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.ReadStores;

public sealed class PurchaseOrderSearchReadStore(PurchaseDbContext dbContext) : IPurchaseOrderSearchReadStore
{
    public async Task<PagedResult<PurchaseOrderDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? supplierId, Guid? sourceSupplierQuotationId, CancellationToken cancellationToken = default)
    {
        var query = dbContext.PurchaseOrders.AsNoTracking().Include(o => o.Lines).Where(o => o.CompanyId == companyId).AsQueryable();

        if (supplierId.HasValue)
        {
            query = query.Where(o => o.SupplierId == supplierId.Value);
        }

        if (sourceSupplierQuotationId.HasValue)
        {
            query = query.Where(o => o.SourceSupplierQuotationId == sourceSupplierQuotationId.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(o => o.Code.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(o => o.Code) : query.OrderBy(o => o.Code),
            "expectedDeliveryDate" => parameters.Descending ? query.OrderByDescending(o => o.ExpectedDeliveryDate) : query.OrderBy(o => o.ExpectedDeliveryDate),
            _ => query.OrderByDescending(o => o.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var orders = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = orders.Select(o => new PurchaseOrderDto(
            o.Id, o.Code, o.SourceSupplierQuotationId, o.SupplierId, o.BuyerId, o.BuyerName, o.PreviousPurchaseOrderId,
            o.CurrencyId, o.ExchangeRate, o.ExpectedDeliveryDate, o.Incoterms, o.PaymentTerms, o.Remark,
            o.Status.ToString(), o.WorkflowInstanceId,
            o.Lines.Select(l => new PurchaseOrderLineDto(
                l.Id, l.SourceSupplierQuotationLineId, l.ProductId, l.WarehouseId, l.Quantity, l.UnitPrice,
                l.DiscountPercentage, l.TaxProfileId, l.LineTotal, l.ReceivedQuantity, l.GetOutstandingQuantity())).ToArray()
        )).ToList();

        return new PagedResult<PurchaseOrderDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }

    public async Task<IReadOnlyDictionary<Guid, decimal>> GetOrderedQuantityAsync(
        IReadOnlyCollection<Guid> supplierQuotationLineIds, CancellationToken cancellationToken = default)
    {
        if (supplierQuotationLineIds.Count == 0)
        {
            return new Dictionary<Guid, decimal>();
        }

        var totals = await dbContext.PurchaseOrders.AsNoTracking()
            .Where(o => o.Status != PurchaseOrderStatus.Cancelled)
            .SelectMany(o => o.Lines)
            .Where(l => l.SourceSupplierQuotationLineId != null && supplierQuotationLineIds.Contains(l.SourceSupplierQuotationLineId!.Value))
            .GroupBy(l => l.SourceSupplierQuotationLineId!.Value)
            .Select(g => new { SupplierQuotationLineId = g.Key, Ordered = g.Sum(l => l.Quantity) })
            .ToListAsync(cancellationToken);

        return totals.ToDictionary(t => t.SupplierQuotationLineId, t => t.Ordered);
    }
}
