using Microsoft.EntityFrameworkCore;
using BankAccountAggregate = global::ERP.Modules.Finance.Domain.Bank.BankAccount;
using BankAccountStatus = global::ERP.Modules.Finance.Domain.Bank.BankAccountStatus;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class BankAccountRepository(FinanceDbContext dbContext) : EfRepository<BankAccountAggregate, Guid>(dbContext), IBankAccountRepository
{
    public async Task<bool> ExistsWithCodeInCompanyAsync(
        Guid companyId, string accountCode, Guid? excludeBankAccountId = null, CancellationToken cancellationToken = default) =>
        await dbContext.BankAccounts.AnyAsync(
            a => a.CompanyId == companyId && a.AccountCode == accountCode && (excludeBankAccountId == null || a.Id != excludeBankAccountId),
            cancellationToken);

    public async Task<IReadOnlyList<BankAccountAggregate>> GetAllActiveByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await dbContext.BankAccounts.Where(a => a.CompanyId == companyId && a.Status == BankAccountStatus.Active).ToListAsync(cancellationToken);
}
