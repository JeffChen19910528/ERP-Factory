using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.SalesReturns.Dtos;
using ERP.Modules.Sales.Application.SalesReturns.Queries.SearchSalesReturns;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Sales.Infrastructure.Persistence.ReadStores;

public sealed class SalesReturnSearchReadStore(SalesDbContext dbContext) : ISalesReturnSearchReadStore
{
    public async Task<PagedResult<SalesReturnDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query = dbContext.SalesReturns.AsNoTracking().Where(r => r.CompanyId == companyId).AsQueryable();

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

        var returns = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = returns.Select(r => new SalesReturnDto(
            r.Id, r.Code, r.SalesOrderId, r.CustomerId, r.WarehouseId, r.ReturnDate, r.Reason, r.Status.ToString(), r.WorkflowInstanceId, r.TotalAmount,
            r.Lines.Select(l => new SalesReturnLineDto(l.Id, l.SalesOrderLineId, l.ProductId, l.Quantity, l.UnitPrice, l.Reason, l.LineTotal)).ToArray()
        )).ToList();

        return new PagedResult<SalesReturnDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
