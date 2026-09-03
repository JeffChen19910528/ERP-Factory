using Microsoft.EntityFrameworkCore;
using BankReconciliationAggregate = global::ERP.Modules.Finance.Domain.Bank.BankReconciliation;
using BankReconciliationStatus = global::ERP.Modules.Finance.Domain.Bank.BankReconciliationStatus;
using IBankReconciliationRepository = global::ERP.Modules.Finance.Domain.Bank.IBankReconciliationRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class BankReconciliationRepository(FinanceDbContext dbContext)
    : EfRepository<BankReconciliationAggregate, Guid>(dbContext), IBankReconciliationRepository
{
    public async override Task<BankReconciliationAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.BankReconciliations.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<BankReconciliationAggregate?> GetLatestCompletedAsync(
        Guid companyId, Guid bankAccountId, CancellationToken cancellationToken = default)
    {
        // Materialized then ordered client-side (rather than OrderByDescending(r => r.CreatedAt) translated
        // server-side) - SQLite cannot translate an ORDER BY over a DateTimeOffset column, and this result
        // set is always small (one row per Completed Bank Reconciliation for one Bank Account).
        var completed = await dbContext.BankReconciliations.Include(r => r.Lines)
            .Where(r => r.CompanyId == companyId && r.BankAccountId == bankAccountId && r.Status == BankReconciliationStatus.Completed)
            .ToListAsync(cancellationToken);

        return completed.OrderByDescending(r => r.CreatedAt).FirstOrDefault();
    }
}
