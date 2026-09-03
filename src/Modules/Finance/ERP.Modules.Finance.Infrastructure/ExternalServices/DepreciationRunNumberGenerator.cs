using System.Data;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.Sequences;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Finance.Infrastructure.ExternalServices;

/// <summary>
/// Generates "DEP-{Year}-{Sequence:D6}" using a Serializable-isolation transaction around a
/// read-increment-write on DepreciationRunNumberSequence, mirroring AssetNumberGenerator exactly
/// (docs/specifications/usecases/finance/DepreciationManagement.md, Domain Model). Documented limitation:
/// SQLite (the test provider) does not enforce Serializable isolation as strictly as SQL Server - acceptable
/// for this pass's single-process test scope, not a guarantee under real concurrent SQLite load.
/// </summary>
public sealed class DepreciationRunNumberGenerator(FinanceDbContext dbContext) : IDepreciationRunNumberGenerator
{
    public async Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        var year = DateTime.UtcNow.Year;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var sequence = await dbContext.Set<DepreciationRunNumberSequence>()
            .FirstOrDefaultAsync(s => s.CompanyId == companyId && s.Year == year, cancellationToken);
        if (sequence is null)
        {
            sequence = new DepreciationRunNumberSequence(companyId, year);
            dbContext.Set<DepreciationRunNumberSequence>().Add(sequence);
        }

        sequence.Increment();
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return $"DEP-{year}-{sequence.LastNumber:D6}";
    }
}
