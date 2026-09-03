using Microsoft.EntityFrameworkCore;
using CashReconciliationAggregate = global::ERP.Modules.Finance.Domain.Cash.CashReconciliation;
using ReconciliationStatus = global::ERP.Modules.Finance.Domain.Cash.ReconciliationStatus;
using ICashReconciliationRepository = global::ERP.Modules.Finance.Domain.Cash.ICashReconciliationRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class CashReconciliationRepository(FinanceDbContext dbContext) : EfRepository<CashReconciliationAggregate, Guid>(dbContext), ICashReconciliationRepository
{
    public async override Task<CashReconciliationAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.CashReconciliations.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<CashReconciliationAggregate?> GetLatestCompletedAsync(
        Guid companyId, Guid cashAccountId, CancellationToken cancellationToken = default) =>
        await dbContext.CashReconciliations.Include(r => r.Lines)
            .Where(r => r.CompanyId == companyId && r.CashAccountId == cashAccountId && r.Status == ReconciliationStatus.Completed)
            .OrderByDescending(r => r.StatementDate)
            .FirstOrDefaultAsync(cancellationToken);

}
