using Microsoft.EntityFrameworkCore;
using FiscalYearAggregate = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalYear;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class FiscalYearRepository(FinanceDbContext dbContext) : EfRepository<FiscalYearAggregate, Guid>(dbContext), IFiscalYearRepository
{
    public async override Task<FiscalYearAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.FiscalYears.Include(y => y.Periods).FirstOrDefaultAsync(y => y.Id == id, cancellationToken);

    public async Task<IReadOnlyList<FiscalYearAggregate>> GetAllByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await dbContext.FiscalYears.Include(y => y.Periods).Where(y => y.CompanyId == companyId).ToListAsync(cancellationToken);

    public async Task<FiscalYearAggregate?> GetByPeriodDateAsync(Guid companyId, DateOnly onDate, CancellationToken cancellationToken = default) =>
        await dbContext.FiscalYears
            .Include(y => y.Periods)
            .Where(y => y.CompanyId == companyId && y.StartDate <= onDate && onDate <= y.EndDate)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<FiscalYearAggregate?> GetByFiscalPeriodIdAsync(Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default) =>
        await dbContext.FiscalYears
            .Include(y => y.Periods)
            .Where(y => y.CompanyId == companyId && y.Periods.Any(p => p.Id == fiscalPeriodId))
            .FirstOrDefaultAsync(cancellationToken);

}
