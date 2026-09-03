using Microsoft.EntityFrameworkCore;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using LedgerBalanceAggregate = global::ERP.Modules.Finance.Domain.LedgerBalances.LedgerBalance;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class LedgerBalanceRepository(FinanceDbContext dbContext) : ILedgerBalanceRepository
{
    public async Task<LedgerBalanceAggregate?> GetByAccountAndPeriodAsync(
        Guid companyId, Guid accountId, Guid fiscalPeriodId, CancellationToken cancellationToken = default) =>
        await dbContext.LedgerBalances.FirstOrDefaultAsync(
            b => b.CompanyId == companyId && b.AccountId == accountId && b.FiscalPeriodId == fiscalPeriodId, cancellationToken);

    public async Task<LedgerBalanceAggregate?> GetLatestExistingAsync(
        Guid companyId, Guid accountId, IReadOnlyList<Guid> fiscalPeriodIdsOrderedByRecency, CancellationToken cancellationToken = default)
    {
        if (fiscalPeriodIdsOrderedByRecency.Count == 0)
        {
            return null;
        }

        var orderedIds = fiscalPeriodIdsOrderedByRecency.ToList();

        var candidates = await dbContext.LedgerBalances
            .Where(b => b.CompanyId == companyId && b.AccountId == accountId && orderedIds.Contains(b.FiscalPeriodId))
            .ToListAsync(cancellationToken);

        return candidates
            .OrderBy(c => orderedIds.IndexOf(c.FiscalPeriodId))
            .FirstOrDefault();
    }

    public async Task<IReadOnlyList<LedgerBalanceAggregate>> GetByFiscalPeriodAsync(
        Guid companyId, Guid fiscalPeriodId, Guid? accountId, CancellationToken cancellationToken = default)
    {
        var query = dbContext.LedgerBalances.Where(b => b.CompanyId == companyId && b.FiscalPeriodId == fiscalPeriodId);

        if (accountId.HasValue)
        {
            query = query.Where(b => b.AccountId == accountId.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public void Add(LedgerBalanceAggregate ledgerBalance) => dbContext.LedgerBalances.Add(ledgerBalance);

    public void Update(LedgerBalanceAggregate ledgerBalance) => dbContext.LedgerBalances.Update(ledgerBalance);
}
