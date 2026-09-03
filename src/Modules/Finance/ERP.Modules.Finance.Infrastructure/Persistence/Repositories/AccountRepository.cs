using Microsoft.EntityFrameworkCore;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class AccountRepository(FinanceDbContext dbContext) : EfRepository<AccountAggregate, Guid>(dbContext), IAccountRepository
{
    public async Task<bool> ExistsWithCodeInCompanyAsync(
        Guid companyId, string accountCode, Guid? excludeAccountId = null, CancellationToken cancellationToken = default)
    {
        var normalizedCode = accountCode.Trim().ToUpperInvariant();

        return await dbContext.Accounts.AnyAsync(
            a => a.CompanyId == companyId && a.AccountCode == normalizedCode && (excludeAccountId == null || a.Id != excludeAccountId),
            cancellationToken);
    }

    public async Task<IReadOnlyList<AccountAggregate>> GetAllByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await dbContext.Accounts.Where(a => a.CompanyId == companyId).ToListAsync(cancellationToken);

}
