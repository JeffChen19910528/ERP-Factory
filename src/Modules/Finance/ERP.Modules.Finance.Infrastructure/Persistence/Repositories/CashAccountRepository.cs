using Microsoft.EntityFrameworkCore;
using CashAccountAggregate = global::ERP.Modules.Finance.Domain.Cash.CashAccount;
using CashAccountStatus = global::ERP.Modules.Finance.Domain.Cash.CashAccountStatus;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class CashAccountRepository(FinanceDbContext dbContext) : EfRepository<CashAccountAggregate, Guid>(dbContext), ICashAccountRepository
{
    public async Task<bool> ExistsWithCodeInCompanyAsync(
        Guid companyId, string accountCode, Guid? excludeCashAccountId = null, CancellationToken cancellationToken = default) =>
        await dbContext.CashAccounts.AnyAsync(
            a => a.CompanyId == companyId && a.AccountCode == accountCode && (excludeCashAccountId == null || a.Id != excludeCashAccountId),
            cancellationToken);

    public async Task<IReadOnlyList<CashAccountAggregate>> GetAllActiveByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await dbContext.CashAccounts.Where(a => a.CompanyId == companyId && a.Status == CashAccountStatus.Active).ToListAsync(cancellationToken);
}
