using ERP.Modules.Inventory.Application.Transactions.Dtos;
using ERP.Modules.Inventory.Application.Transactions.Queries.GetStockBalance;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

/// <summary>Stock Balance Calculation - sums OnHandQuantity/ReservedQuantity across every lot-scoped
/// StockItem row for one Product/Warehouse. A Product never received at this Warehouse returns a zero
/// balance, not an error (SumAsync over an empty sequence is 0, not null, for a non-nullable decimal
/// selector).</summary>
public sealed class StockBalanceReadStore(InventoryDbContext dbContext) : IStockBalanceReadStore
{
    public async Task<StockBalanceDto> GetBalanceAsync(Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default)
    {
        var query = dbContext.StockItems.AsNoTracking().Where(s => s.CompanyId == companyId && s.ProductId == productId && s.WarehouseId == warehouseId);

        var onHand = await query.SumAsync(s => s.OnHandQuantity, cancellationToken);
        var reserved = await query.SumAsync(s => s.ReservedQuantity, cancellationToken);

        return new StockBalanceDto(productId, warehouseId, onHand, reserved, onHand - reserved);
    }
}
