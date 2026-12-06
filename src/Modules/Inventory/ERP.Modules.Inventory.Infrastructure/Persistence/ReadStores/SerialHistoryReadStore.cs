using ERP.Modules.Inventory.Application.Serials.Queries.GetSerialHistory;
using ERP.Modules.Inventory.Application.Transactions.Dtos;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

/// <summary>Reads InventoryTransaction directly (same module) - materializes Company+Product-scoped rows
/// server-side, then filters by exact SerialNumbers membership client-side (never a SQL LIKE/substring
/// match), then sorts fully client-side (mirrors LotHistoryReadStore/BatchHistoryReadStore's own fix for
/// SQLite's inability to translate an ORDER BY on DateTimeOffset).</summary>
public sealed class SerialHistoryReadStore(InventoryDbContext dbContext) : ISerialHistoryReadStore
{
    public async Task<IReadOnlyCollection<InventoryTransactionDto>> GetHistoryAsync(
        Guid companyId, Guid productId, string serialNumber, CancellationToken cancellationToken = default)
    {
        var transactions = await dbContext.InventoryTransactions.AsNoTracking()
            .Where(t => t.CompanyId == companyId && t.ProductId == productId)
            .OrderBy(t => t.TransactionDate)
            .ToListAsync(cancellationToken);

        return transactions
            .Where(t => t.SerialNumbers.Contains(serialNumber))
            .OrderBy(t => t.TransactionDate)
            .ThenBy(t => t.CreatedAt)
            .Select(t => new InventoryTransactionDto(
                t.Id, t.ProductId, t.WarehouseId, t.TransactionType.ToString(), t.Direction.ToString(), t.Quantity, t.LotNumber,
                t.BatchNumber, t.ExpirationDate, t.TransactionDate, t.ReferenceType, t.ReferenceId, t.Remark, t.CreatedAt)).ToList();
    }
}
