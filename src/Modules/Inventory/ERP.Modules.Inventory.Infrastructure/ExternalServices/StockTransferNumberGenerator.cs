using System.Data;
using ERP.Modules.Inventory.Application.StockTransfers.Services;
using ERP.Modules.Inventory.Infrastructure.Persistence;
using ERP.Modules.Inventory.Infrastructure.Persistence.Sequences;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.ExternalServices;

/// <summary>Generates "TRF-{CompanySequence:D6}", mirroring StockAdjustmentNumberGenerator's own
/// Serializable-isolation increment pattern exactly.</summary>
public sealed class StockTransferNumberGenerator(InventoryDbContext dbContext) : IStockTransferNumberGenerator
{
    public async Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var sequence = await dbContext.Set<StockTransferNumberSequence>().FirstOrDefaultAsync(s => s.CompanyId == companyId, cancellationToken);
        if (sequence is null)
        {
            sequence = new StockTransferNumberSequence(companyId);
            dbContext.Set<StockTransferNumberSequence>().Add(sequence);
        }

        sequence.Increment();
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return $"TRF-{sequence.LastNumber:D6}";
    }
}
