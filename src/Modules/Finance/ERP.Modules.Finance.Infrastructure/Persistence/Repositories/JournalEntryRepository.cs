using Microsoft.EntityFrameworkCore;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using JournalEntryAggregate = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntry;
using JournalEntryStatus = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntryStatus;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class JournalEntryRepository(FinanceDbContext dbContext) : EfRepository<JournalEntryAggregate, Guid>(dbContext), IJournalEntryRepository
{
    public async override Task<JournalEntryAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.JournalEntries.Include(e => e.Lines).FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<JournalEntryAggregate>> GetAllByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await dbContext.JournalEntries.Include(e => e.Lines).Where(e => e.CompanyId == companyId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<JournalEntryAggregate>> GetByFiscalPeriodAsync(
        Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default) =>
        await dbContext.JournalEntries.Include(e => e.Lines)
            .Where(e => e.CompanyId == companyId && e.FiscalPeriodId == fiscalPeriodId)
            .ToListAsync(cancellationToken);

    public async Task<bool> HasDraftEntryForPeriodsAsync(
        Guid companyId, IReadOnlyCollection<Guid> fiscalPeriodIds, CancellationToken cancellationToken = default) =>
        await dbContext.JournalEntries.AnyAsync(
            e => e.CompanyId == companyId && fiscalPeriodIds.Contains(e.FiscalPeriodId) && e.Status == JournalEntryStatus.Draft,
            cancellationToken);

}
