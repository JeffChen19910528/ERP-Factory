using System.Data;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Infrastructure.Persistence;
using ERP.Modules.Purchase.Infrastructure.Persistence.Sequences;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Purchase.Infrastructure.ExternalServices;

/// <summary>Generates "RET-{CompanySequence:D6}", mirroring every prior Purchase document's own
/// Serializable-isolation increment pattern exactly (same documented SQLite-isolation-level limitation).</summary>
public sealed class PurchaseReturnNumberGenerator(PurchaseDbContext dbContext) : IPurchaseReturnNumberGenerator
{
    public async Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var sequence = await dbContext.Set<PurchaseReturnNumberSequence>().FirstOrDefaultAsync(s => s.CompanyId == companyId, cancellationToken);
        if (sequence is null)
        {
            sequence = new PurchaseReturnNumberSequence(companyId);
            dbContext.Set<PurchaseReturnNumberSequence>().Add(sequence);
        }

        sequence.Increment();
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return $"RET-{sequence.LastNumber:D6}";
    }
}
