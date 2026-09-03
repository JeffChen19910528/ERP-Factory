using System.Data;
using ERP.Modules.Inventory.Application.StockAdjustments.Services;
using ERP.Modules.Inventory.Infrastructure.Persistence;
using ERP.Modules.Inventory.Infrastructure.Persistence.Sequences;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.ExternalServices;

/// <summary>Generates "ADJ-{CompanySequence:D6}", mirroring CycleCountNumberGenerator's own Serializable-
/// isolation increment pattern exactly (same documented SQLite-isolation-level limitation).</summary>
public sealed class StockAdjustmentNumberGenerator(InventoryDbContext dbContext) : IStockAdjustmentNumberGenerator
{
    public async Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var sequence = await dbContext.Set<StockAdjustmentNumberSequence>().FirstOrDefaultAsync(s => s.CompanyId == companyId, cancellationToken);
        if (sequence is null)
        {
            sequence = new StockAdjustmentNumberSequence(companyId);
            dbContext.Set<StockAdjustmentNumberSequence>().Add(sequence);
        }

        sequence.Increment();
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return $"ADJ-{sequence.LastNumber:D6}";
    }
}
