using ERP.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using DepreciationScheduleAggregate = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationSchedule;
using DepreciationSchedulePeriodStatus = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationSchedulePeriodStatus;
using DepreciationScheduleStatus = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationScheduleStatus;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class DepreciationScheduleRepository(FinanceDbContext dbContext)
    : EfRepository<DepreciationScheduleAggregate, Guid>(dbContext), IDepreciationScheduleRepository
{
    public async override Task<DepreciationScheduleAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await IncludePeriods(dbContext.DepreciationSchedules).FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<DepreciationScheduleAggregate?> GetActiveByFixedAssetIdAsync(Guid fixedAssetId, CancellationToken cancellationToken = default) =>
        await IncludePeriods(dbContext.DepreciationSchedules)
            .Where(s => s.FixedAssetId == fixedAssetId && s.Status != DepreciationScheduleStatus.Superseded)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<DepreciationScheduleAggregate>> GetAllByFixedAssetIdAsync(
        Guid fixedAssetId, CancellationToken cancellationToken = default) =>
        await IncludePeriods(dbContext.DepreciationSchedules).Where(s => s.FixedAssetId == fixedAssetId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DepreciationScheduleAggregate>> GetEligibleForRunAsync(
        Guid companyId, Guid? assetCategoryId, IReadOnlyList<Guid>? explicitFixedAssetIds, CancellationToken cancellationToken = default)
    {
        var query = IncludePeriods(dbContext.DepreciationSchedules)
            .Where(s => s.CompanyId == companyId && (s.Status == DepreciationScheduleStatus.Active || s.Status == DepreciationScheduleStatus.FullyDepreciated));

        if (assetCategoryId.HasValue)
        {
            query = query.Where(s => s.AssetCategoryId == assetCategoryId.Value);
        }

        if (explicitFixedAssetIds is not null)
        {
            query = query.Where(s => explicitFixedAssetIds.Contains(s.FixedAssetId));
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<bool> HasDepreciationDueForPeriodAsync(
        Guid companyId, Guid fiscalPeriodId, DateOnly periodEndDate, CancellationToken cancellationToken = default) =>
        await dbContext.DepreciationSchedules
            .Where(s => s.CompanyId == companyId && s.Status == DepreciationScheduleStatus.Active)
            .SelectMany(s => s.Periods)
            .AnyAsync(
                p => p.FiscalPeriodId == fiscalPeriodId && p.Status == DepreciationSchedulePeriodStatus.Scheduled
                    && p.PeriodEndDate != null && p.PeriodEndDate <= periodEndDate,
                cancellationToken);

    private static IQueryable<DepreciationScheduleAggregate> IncludePeriods(IQueryable<DepreciationScheduleAggregate> query) =>
        query.Include(s => s.Periods);
}
