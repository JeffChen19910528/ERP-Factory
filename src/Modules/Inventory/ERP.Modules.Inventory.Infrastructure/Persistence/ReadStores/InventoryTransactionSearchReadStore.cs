using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Transactions.Dtos;
using ERP.Modules.Inventory.Application.Transactions.Queries.SearchInventoryTransactions;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

public sealed class InventoryTransactionSearchReadStore(InventoryDbContext dbContext) : IInventoryTransactionSearchReadStore
{
    public async Task<PagedResult<InventoryTransactionDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? productId, Guid? warehouseId, string? referenceType,
        Guid? referenceId, CancellationToken cancellationToken = default)
    {
        var query = dbContext.InventoryTransactions.AsNoTracking().Where(t => t.CompanyId == companyId).AsQueryable();

        if (productId.HasValue)
        {
            query = query.Where(t => t.ProductId == productId.Value);
        }

        if (warehouseId.HasValue)
        {
            query = query.Where(t => t.WarehouseId == warehouseId.Value);
        }

        if (!string.IsNullOrWhiteSpace(referenceType))
        {
            query = query.Where(t => t.ReferenceType == referenceType);
        }

        if (referenceId.HasValue)
        {
            query = query.Where(t => t.ReferenceId == referenceId.Value);
        }

        query = query.OrderByDescending(t => t.CreatedAt);

        var totalCount = await query.LongCountAsync(cancellationToken);

        var transactions = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = transactions.Select(t => new InventoryTransactionDto(
            t.Id, t.ProductId, t.WarehouseId, t.TransactionType.ToString(), t.Direction.ToString(), t.Quantity, t.LotNumber,
            t.BatchNumber, t.ExpirationDate, t.TransactionDate, t.ReferenceType, t.ReferenceId, t.Remark, t.CreatedAt)).ToList();

        return new PagedResult<InventoryTransactionDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
