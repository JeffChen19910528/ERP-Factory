using Microsoft.EntityFrameworkCore;
using BankStatementAggregate = global::ERP.Modules.Finance.Domain.Bank.BankStatement;
using IBankStatementRepository = global::ERP.Modules.Finance.Domain.Bank.IBankStatementRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class BankStatementRepository(FinanceDbContext dbContext) : EfRepository<BankStatementAggregate, Guid>(dbContext), IBankStatementRepository
{
    public async override Task<BankStatementAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.BankStatements.Include(s => s.Lines).FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<BankStatementAggregate?> GetByImportSourceHashAsync(
        Guid companyId, Guid bankAccountId, string importSourceHash, CancellationToken cancellationToken = default) =>
        await dbContext.BankStatements.Include(s => s.Lines)
            .FirstOrDefaultAsync(
                s => s.CompanyId == companyId && s.BankAccountId == bankAccountId && s.ImportSourceHash == importSourceHash,
                cancellationToken);

    public async Task<bool> ExistsWithLineHashAsync(Guid companyId, Guid bankAccountId, string lineHash, CancellationToken cancellationToken = default) =>
        await dbContext.BankStatements
            .Where(s => s.CompanyId == companyId && s.BankAccountId == bankAccountId)
            .SelectMany(s => s.Lines)
            .AnyAsync(l => l.LineHash == lineHash, cancellationToken);
}
