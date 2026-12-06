using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Lots.Dtos;
using ERP.Modules.Inventory.Application.Lots.Queries.SearchLots;
using Microsoft.EntityFrameworkCore;
using LotStatus = global::ERP.Modules.Inventory.Domain.Lots.LotStatus;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

public sealed class LotSearchReadStore(InventoryDbContext dbContext) : ILotSearchReadStore
{
    public async Task<PagedResult<LotDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? productId, string? status, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Lots.AsNoTracking().Where(l => l.CompanyId == companyId).AsQueryable();

        if (productId.HasValue)
        {
            query = query.Where(l => l.ProductId == productId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<LotStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(l => l.Status == parsedStatus);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(l => l.LotNumber.Contains(keyword) || (l.SupplierLotNumber != null && l.SupplierLotNumber.Contains(keyword)));
        }

        query = parameters.Sort switch
        {
            "lotNumber" => parameters.Descending ? query.OrderByDescending(l => l.LotNumber) : query.OrderBy(l => l.LotNumber),
            "expirationDate" => parameters.Descending ? query.OrderByDescending(l => l.ExpirationDate) : query.OrderBy(l => l.ExpirationDate),
            _ => query.OrderByDescending(l => l.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var lots = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = lots.Select(l => new LotDto(
            l.Id, l.ProductId, l.LotNumber, l.ManufacturingDate, l.ExpirationDate, l.SupplierLotNumber, l.Status.ToString(), l.Remark)).ToList();

        return new PagedResult<LotDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
