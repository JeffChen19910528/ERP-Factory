using System.Data;
using ERP.Modules.Inventory.Application.CycleCounts.Services;
using ERP.Modules.Inventory.Infrastructure.Persistence;
using ERP.Modules.Inventory.Infrastructure.Persistence.Sequences;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.Infrastructure.ExternalServices;

/// <summary>Generates "CC-{CompanySequence:D6}", mirroring Purchase's own Serializable-isolation increment
/// pattern exactly (same documented SQLite-isolation-level limitation).</summary>
public sealed class CycleCountNumberGenerator(InventoryDbContext dbContext) : ICycleCountNumberGenerator
{
    public async Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var sequence = await dbContext.Set<CycleCountNumberSequence>().FirstOrDefaultAsync(s => s.CompanyId == companyId, cancellationToken);
        if (sequence is null)
        {
            sequence = new CycleCountNumberSequence(companyId);
            dbContext.Set<CycleCountNumberSequence>().Add(sequence);
        }

        sequence.Increment();
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return $"CC-{sequence.LastNumber:D6}";
    }
}
