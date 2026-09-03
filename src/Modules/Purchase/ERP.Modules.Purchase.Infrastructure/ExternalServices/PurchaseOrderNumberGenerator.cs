using System.Data;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Infrastructure.Persistence;
using ERP.Modules.Purchase.Infrastructure.Persistence.Sequences;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Purchase.Infrastructure.ExternalServices;

/// <summary>Generates "PO-{CompanySequence:D6}", mirroring RfqNumberGenerator's/
/// SupplierQuotationNumberGenerator's own Serializable-isolation increment pattern exactly (same documented
/// SQLite-isolation-level limitation).</summary>
public sealed class PurchaseOrderNumberGenerator(PurchaseDbContext dbContext) : IPurchaseOrderNumberGenerator
{
    public async Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var sequence = await dbContext.Set<PurchaseOrderNumberSequence>().FirstOrDefaultAsync(s => s.CompanyId == companyId, cancellationToken);
        if (sequence is null)
        {
            sequence = new PurchaseOrderNumberSequence(companyId);
            dbContext.Set<PurchaseOrderNumberSequence>().Add(sequence);
        }

        sequence.Increment();
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return $"PO-{sequence.LastNumber:D6}";
    }
}
