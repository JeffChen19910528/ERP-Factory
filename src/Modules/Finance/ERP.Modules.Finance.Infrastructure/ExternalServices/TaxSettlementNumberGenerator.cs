using System.Data;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.Sequences;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Finance.Infrastructure.ExternalServices;

/// <summary>Generates "TXS-{Year}-{Sequence:D6}", mirroring TaxPostingNumberGenerator exactly.</summary>
public sealed class TaxSettlementNumberGenerator(FinanceDbContext dbContext) : ITaxSettlementNumberGenerator
{
    public async Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        var year = DateTime.UtcNow.Year;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var sequence = await dbContext.Set<TaxSettlementNumberSequence>()
            .FirstOrDefaultAsync(s => s.CompanyId == companyId && s.Year == year, cancellationToken);
        if (sequence is null)
        {
            sequence = new TaxSettlementNumberSequence(companyId, year);
            dbContext.Set<TaxSettlementNumberSequence>().Add(sequence);
        }

        sequence.Increment();
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return $"TXS-{year}-{sequence.LastNumber:D6}";
    }
}
