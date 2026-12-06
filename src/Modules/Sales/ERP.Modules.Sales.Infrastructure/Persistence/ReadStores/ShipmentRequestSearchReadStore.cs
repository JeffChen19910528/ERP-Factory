using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.ShipmentRequests.Dtos;
using ERP.Modules.Sales.Application.ShipmentRequests.Queries.SearchShipmentRequests;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Sales.Infrastructure.Persistence.ReadStores;

public sealed class ShipmentRequestSearchReadStore(SalesDbContext dbContext) : IShipmentRequestSearchReadStore
{
    public async Task<PagedResult<ShipmentRequestDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query = dbContext.ShipmentRequests.AsNoTracking().Where(s => s.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(s => s.Code.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(s => s.Code) : query.OrderBy(s => s.Code),
            _ => query.OrderByDescending(s => s.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var requests = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = requests.Select(s => new ShipmentRequestDto(
            s.Id, s.Code, s.SalesOrderId, s.WarehouseId, s.RequestedShipDate, s.Remark, s.Status.ToString(),
            s.Lines.Select(l => new ShipmentRequestLineDto(l.Id, l.SalesOrderLineId, l.ProductId, l.Quantity)).ToArray()
        )).ToList();

        return new PagedResult<ShipmentRequestDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
