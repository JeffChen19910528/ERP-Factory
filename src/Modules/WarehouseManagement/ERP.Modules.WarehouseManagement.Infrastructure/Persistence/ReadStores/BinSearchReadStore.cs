using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.Bins.Dtos;
using ERP.Modules.WarehouseManagement.Application.Bins.Queries.SearchBins;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.ReadStores;

public sealed class BinSearchReadStore(WarehouseManagementDbContext dbContext) : IBinSearchReadStore
{
    public async Task<PagedResult<BinDto>> SearchAsync(SearchBinsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var bins = dbContext.Bins.AsNoTracking().Where(b => b.CompanyId == query.CompanyId).AsQueryable();

        if (query.WarehouseId.HasValue)
        {
            bins = bins.Where(b => b.WarehouseId == query.WarehouseId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.ZoneCode))
        {
            bins = bins.Where(b => b.ZoneCode == query.ZoneCode);
        }

        if (!string.IsNullOrWhiteSpace(query.AisleCode))
        {
            bins = bins.Where(b => b.AisleCode == query.AisleCode);
        }

        if (!string.IsNullOrWhiteSpace(query.RackCode))
        {
            bins = bins.Where(b => b.RackCode == query.RackCode);
        }

        if (!string.IsNullOrWhiteSpace(query.ShelfCode))
        {
            bins = bins.Where(b => b.ShelfCode == query.ShelfCode);
        }

        if (query.BinType.HasValue)
        {
            bins = bins.Where(b => b.BinType == query.BinType.Value);
        }

        if (query.Status.HasValue)
        {
            bins = bins.Where(b => b.Status == query.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            bins = bins.Where(b => b.Code.Contains(keyword));
        }

        var totalCount = await bins.LongCountAsync(cancellationToken);

        // SQLite (this platform's integration-test provider) cannot translate ORDER BY over a
        // DateTimeOffset column, or any member access on it (including .UtcTicks), so the default
        // sort is applied client-side after materializing the filtered set. SQL Server (production)
        // has no such limitation, but consistent behavior across providers matters more here than
        // pushing every sort server-side; filtering/counting above still runs server-side.
        var materialized = await bins.ToListAsync(cancellationToken);
        IEnumerable<Domain.Bins.Bin> ordered = parameters.Sort switch
        {
            "code" => parameters.Descending ? materialized.OrderByDescending(b => b.Code) : materialized.OrderBy(b => b.Code),
            "warehouseId" => parameters.Descending ? materialized.OrderByDescending(b => b.WarehouseId) : materialized.OrderBy(b => b.WarehouseId),
            _ => materialized.OrderByDescending(b => b.CreatedAt)
        };

        var page = ordered
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToList();

        var items = page.Select(b => new BinDto(
            b.Id, b.WarehouseId, b.Code, b.ZoneCode, b.AisleCode, b.RackCode, b.ShelfCode, b.BinType.ToString(),
            b.Status.ToString(), b.CapacityMaxQuantity, b.CapacityUnitOfMeasure, b.Remark, b.IsAvailable)).ToList();

        return new PagedResult<BinDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
