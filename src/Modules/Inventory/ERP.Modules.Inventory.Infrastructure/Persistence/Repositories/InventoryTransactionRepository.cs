using Microsoft.EntityFrameworkCore;
using IInventoryTransactionRepository = global::ERP.Modules.Inventory.Domain.Transactions.IInventoryTransactionRepository;
using InventoryTransactionEntity = global::ERP.Modules.Inventory.Domain.Transactions.InventoryTransaction;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;

public sealed class InventoryTransactionRepository(InventoryDbContext dbContext) : EfRepository<InventoryTransactionEntity, Guid>(dbContext), IInventoryTransactionRepository
{
    public Task<InventoryTransactionEntity?> GetByReferenceAsync(
        Guid companyId, string referenceType, Guid referenceId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default) =>
        dbContext.InventoryTransactions.FirstOrDefaultAsync(
            t => t.CompanyId == companyId && t.ReferenceType == referenceType && t.ReferenceId == referenceId
                 && t.ProductId == productId && t.WarehouseId == warehouseId,
            cancellationToken);

    public async Task<IReadOnlyList<InventoryTransactionEntity>> GetOrderedByProductWarehouseAsync(
        Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default)
    {
        // Ordered client-side (not via ORDER BY in SQL) - CreatedAt is a DateTimeOffset, which the SQLite
        // provider used by this module's own test suite cannot translate in ORDER BY. SQL Server has no such
        // limitation, but ordering the same way in both keeps behavior identical across providers.
        var transactions = await dbContext.InventoryTransactions
            .Where(t => t.CompanyId == companyId && t.ProductId == productId && t.WarehouseId == warehouseId)
            .ToListAsync(cancellationToken);

        return transactions.OrderBy(t => t.TransactionDate).ThenBy(t => t.CreatedAt).ThenBy(t => t.Id).ToList();
    }

}
