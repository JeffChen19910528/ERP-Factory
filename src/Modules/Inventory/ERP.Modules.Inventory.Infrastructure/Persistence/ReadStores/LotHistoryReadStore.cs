using ERP.Modules.Inventory.Application.Lots.Queries.GetLotHistory;
using ERP.Modules.Inventory.Application.Transactions.Dtos;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

/// <summary>Reads InventoryTransaction directly (same module) - every row for this Lot's own (ProductId,
/// LotNumber), regardless of which feature posted it (Goods Receipt/Purchase Return/Cycle Count/Stock
/// Adjustment/Stock Transfer all already tag their own ReferenceType, already stored here).</summary>
public sealed class LotHistoryReadStore(InventoryDbContext dbContext) : ILotHistoryReadStore
{
    public async Task<IReadOnlyCollection<InventoryTransactionDto>> GetHistoryAsync(
        Guid companyId, Guid productId, string lotNumber, CancellationToken cancellationToken = default)
    {
        var transactions = await dbContext.InventoryTransactions.AsNoTracking()
            .Where(t => t.CompanyId == companyId && t.ProductId == productId && t.LotNumber == lotNumber)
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
