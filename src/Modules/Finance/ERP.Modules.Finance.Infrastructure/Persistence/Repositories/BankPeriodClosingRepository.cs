using Microsoft.EntityFrameworkCore;
using BankPeriodClosingAggregate = global::ERP.Modules.Finance.Domain.Bank.BankPeriodClosing;
using IBankPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Bank.IBankPeriodClosingRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class BankPeriodClosingRepository(FinanceDbContext dbContext)
    : EfRepository<BankPeriodClosingAggregate, Guid>(dbContext), IBankPeriodClosingRepository
{
    public async Task<bool> ExistsAsync(Guid companyId, Guid bankAccountId, Guid fiscalPeriodId, CancellationToken cancellationToken = default) =>
        await dbContext.BankPeriodClosings.AnyAsync(
            c => c.CompanyId == companyId && c.BankAccountId == bankAccountId && c.FiscalPeriodId == fiscalPeriodId, cancellationToken);
}
