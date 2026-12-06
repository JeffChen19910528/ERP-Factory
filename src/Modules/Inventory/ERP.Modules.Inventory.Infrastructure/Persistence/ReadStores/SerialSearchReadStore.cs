using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Serials.Dtos;
using ERP.Modules.Inventory.Application.Serials.Queries.SearchSerials;
using Microsoft.EntityFrameworkCore;
using SerialStatus = global::ERP.Modules.Inventory.Domain.Serials.SerialStatus;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

public sealed class SerialSearchReadStore(InventoryDbContext dbContext) : ISerialSearchReadStore
{
    public async Task<PagedResult<SerialDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? productId, string? status, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Serials.AsNoTracking().Where(s => s.CompanyId == companyId).AsQueryable();

        if (productId.HasValue)
        {
            query = query.Where(s => s.ProductId == productId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<SerialStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(s => s.Status == parsedStatus);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(s => s.SerialNumber.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "serialNumber" => parameters.Descending ? query.OrderByDescending(s => s.SerialNumber) : query.OrderBy(s => s.SerialNumber),
            _ => query.OrderByDescending(s => s.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var serials = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = serials.Select(s => new SerialDto(s.Id, s.ProductId, s.SerialNumber, s.LotId, s.BatchId, s.Status.ToString(), s.Remark)).ToList();

        return new PagedResult<SerialDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
