using Microsoft.EntityFrameworkCore;
using CashPeriodClosingAggregate = global::ERP.Modules.Finance.Domain.Cash.CashPeriodClosing;
using ICashPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Cash.ICashPeriodClosingRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class CashPeriodClosingRepository(FinanceDbContext dbContext) : EfRepository<CashPeriodClosingAggregate, Guid>(dbContext), ICashPeriodClosingRepository
{
    public async Task<bool> ExistsAsync(Guid companyId, Guid cashAccountId, Guid fiscalPeriodId, CancellationToken cancellationToken = default) =>
        await dbContext.CashPeriodClosings.AnyAsync(
            c => c.CompanyId == companyId && c.CashAccountId == cashAccountId && c.FiscalPeriodId == fiscalPeriodId, cancellationToken);

}
