using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Warehouse.Application.Warehouses.Dtos;
using ERP.Modules.Warehouse.Application.Warehouses.Queries.SearchWarehouses;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Warehouse.Infrastructure.Persistence.ReadStores;

public sealed class WarehouseSearchReadStore(WarehouseDbContext dbContext) : IWarehouseSearchReadStore
{
    public async Task<PagedResult<WarehouseDto>> SearchAsync(
        Guid companyId,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Warehouses.AsNoTracking().Where(w => w.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(w => w.Code.Contains(keyword) || w.Name.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(w => w.Code) : query.OrderBy(w => w.Code),
            "createdAt" => parameters.Descending ? query.OrderByDescending(w => w.CreatedAt) : query.OrderBy(w => w.CreatedAt),
            _ => query.OrderBy(w => w.Name)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var warehouses = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = warehouses.Select(w => new WarehouseDto(
            w.Id, w.Code, w.Name, w.Type.ToString(), w.Status.ToString(), w.IsDefault, w.Line1, w.City, w.PostalCode, w.CountryCode,
            w.Zones.Select(z => new WarehouseZoneDto(z.Id, z.Code, z.Name)).ToArray()
        )).ToList();

        return new PagedResult<WarehouseDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
