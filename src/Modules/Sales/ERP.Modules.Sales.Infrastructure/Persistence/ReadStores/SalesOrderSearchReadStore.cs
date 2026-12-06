using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.SalesOrders.Dtos;
using ERP.Modules.Sales.Application.SalesOrders.Queries.SearchSalesOrders;
using Microsoft.EntityFrameworkCore;
using SalesOrderStatus = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrderStatus;

namespace ERP.Modules.Sales.Infrastructure.Persistence.ReadStores;

public sealed class SalesOrderSearchReadStore(SalesDbContext dbContext) : ISalesOrderSearchReadStore
{
    public async Task<PagedResult<SalesOrderDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, string? status, CancellationToken cancellationToken = default)
    {
        var query = dbContext.SalesOrders.AsNoTracking().Where(o => o.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(o => o.Code.Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<SalesOrderStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(o => o.Status == parsedStatus);
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(o => o.Code) : query.OrderBy(o => o.Code),
            "orderDate" => parameters.Descending ? query.OrderByDescending(o => o.OrderDate) : query.OrderBy(o => o.OrderDate),
            _ => query.OrderByDescending(o => o.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var orders = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = orders.Select(o => new SalesOrderDto(
            o.Id, o.Code, o.CustomerId, o.WarehouseId, o.CurrencyId, o.PriceListId, o.ExchangeRate, o.OrderDate, o.DeliveryDate,
            o.SalespersonId, o.DepartmentId, o.ProjectId, o.SourceQuotationId, o.Remark, o.Status.ToString(),
            o.DocumentDiscountPercentage.Value, o.LinesSubtotal, o.TotalAmount,
            o.Lines.Select(l => new SalesOrderLineDto(l.Id, l.ProductId, l.Quantity, l.UnitPrice, l.DiscountPercentage.Value, l.TaxProfileId, l.TaxAmount, l.LineWarehouseId, l.Remark, l.LineTotal)).ToArray()
        )).ToList();

        return new PagedResult<SalesOrderDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
