using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Batches.Dtos;
using ERP.Modules.Inventory.Application.Batches.Queries.SearchBatches;
using Microsoft.EntityFrameworkCore;
using BatchStatus = global::ERP.Modules.Inventory.Domain.Batches.BatchStatus;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

public sealed class BatchSearchReadStore(InventoryDbContext dbContext) : IBatchSearchReadStore
{
    public async Task<PagedResult<BatchDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? productId, string? status, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Batches.AsNoTracking().Where(b => b.CompanyId == companyId).AsQueryable();

        if (productId.HasValue)
        {
            query = query.Where(b => b.ProductId == productId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<BatchStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(b => b.Status == parsedStatus);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(b => b.BatchNumber.Contains(keyword) || (b.SupplierBatchNumber != null && b.SupplierBatchNumber.Contains(keyword)));
        }

        query = parameters.Sort switch
        {
            "batchNumber" => parameters.Descending ? query.OrderByDescending(b => b.BatchNumber) : query.OrderBy(b => b.BatchNumber),
            "expirationDate" => parameters.Descending ? query.OrderByDescending(b => b.ExpirationDate) : query.OrderBy(b => b.ExpirationDate),
            _ => query.OrderByDescending(b => b.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var batches = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = batches.Select(b => new BatchDto(
            b.Id, b.ProductId, b.BatchNumber, b.LotId, b.ManufacturingDate, b.ExpirationDate, b.SupplierBatchNumber, b.Status.ToString(), b.Remark)).ToList();

        return new PagedResult<BatchDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
