using System.Data;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Infrastructure.Persistence;
using ERP.Modules.Purchase.Infrastructure.Persistence.Sequences;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Purchase.Infrastructure.ExternalServices;

/// <summary>
/// Generates "RFQ-{CompanySequence:D6}" using a Serializable-isolation transaction around a
/// read-increment-write on RfqNumberSequence, to avoid a duplicate-Code race under concurrent Create calls -
/// a stronger guarantee than PurchaseRequestRepository.CodeExistsAsync's own check-only approach, needed
/// here because RFQ numbering must be contiguous/gap-tolerant rather than merely unique. Documented
/// limitation: SQLite (the test provider) does not enforce Serializable isolation as strictly as SQL Server -
/// acceptable for this pass's single-process test scope, not a guarantee under real concurrent SQLite load.
/// </summary>
public sealed class RfqNumberGenerator(PurchaseDbContext dbContext) : IRfqNumberGenerator
{
    public async Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var sequence = await dbContext.Set<RfqNumberSequence>().FirstOrDefaultAsync(s => s.CompanyId == companyId, cancellationToken);
        if (sequence is null)
        {
            sequence = new RfqNumberSequence(companyId);
            dbContext.Set<RfqNumberSequence>().Add(sequence);
        }

        sequence.Increment();
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return $"RFQ-{sequence.LastNumber:D6}";
    }
}
