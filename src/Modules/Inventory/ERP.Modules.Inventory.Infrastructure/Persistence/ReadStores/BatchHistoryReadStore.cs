using ERP.Modules.Inventory.Application.Batches.Queries.GetBatchHistory;
using ERP.Modules.Inventory.Application.Transactions.Dtos;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

/// <summary>Reads InventoryTransaction directly (same module) - every row for this Batch's own (ProductId,
/// BatchNumber), regardless of which feature posted it. Mirrors LotHistoryReadStore exactly, including its
/// own fix for SQLite's inability to translate an ORDER BY on DateTimeOffset (CreatedAt) - the primary sort
/// (TransactionDate) is applied server-side, the full sort (including CreatedAt) client-side.</summary>
public sealed class BatchHistoryReadStore(InventoryDbContext dbContext) : IBatchHistoryReadStore
{
    public async Task<IReadOnlyCollection<InventoryTransactionDto>> GetHistoryAsync(
        Guid companyId, Guid productId, string batchNumber, CancellationToken cancellationToken = default)
    {
        var transactions = await dbContext.InventoryTransactions.AsNoTracking()
            .Where(t => t.CompanyId == companyId && t.ProductId == productId && t.BatchNumber == batchNumber)
            .OrderBy(t => t.TransactionDate)
            .ToListAsync(cancellationToken);

        return transactions
            .OrderBy(t => t.TransactionDate)
            .ThenBy(t => t.CreatedAt)
            .Select(t => new InventoryTransactionDto(
                t.Id, t.ProductId, t.WarehouseId, t.TransactionType.ToString(), t.Direction.ToString(), t.Quantity, t.LotNumber,
                t.BatchNumber, t.ExpirationDate, t.TransactionDate, t.ReferenceType, t.ReferenceId, t.Remark, t.CreatedAt)).ToList();
    }
}
