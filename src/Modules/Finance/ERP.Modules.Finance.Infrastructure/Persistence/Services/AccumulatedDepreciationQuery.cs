using ERP.Modules.Finance.Application.Common.Ports;
using Microsoft.EntityFrameworkCore;
using DepreciationSchedulePeriodStatus = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationSchedulePeriodStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Services;

/// <summary>
/// A simple EF query over DepreciationSchedulePeriod rows, same DbContext, no HTTP hop - the concrete
/// implementation of the port FixedAssetPostingService.PostDisposalAsync's own additive enhancement calls
/// (docs/specifications/usecases/finance/DepreciationManagement.md, Integration Points). Sums every
/// Posted+Adjusted period across every one of the Asset's own Schedules with a PeriodStartDate on/before
/// asOfDate - an Asset with no Depreciation Schedule at all returns 0, never throws.
/// </summary>
public sealed class AccumulatedDepreciationQuery(FinanceDbContext dbContext) : IAccumulatedDepreciationQuery
{
    public async Task<decimal> GetAsOfAsync(Guid companyId, Guid fixedAssetId, DateOnly asOfDate, CancellationToken cancellationToken = default)
    {
        var schedules = await dbContext.DepreciationSchedules
            .Include(s => s.Periods)
            .Where(s => s.CompanyId == companyId && s.FixedAssetId == fixedAssetId)
            .ToListAsync(cancellationToken);

        return schedules
            .SelectMany(s => s.Periods)
            .Where(p =>
                (p.Status == DepreciationSchedulePeriodStatus.Posted || p.Status == DepreciationSchedulePeriodStatus.Adjusted)
                && p.PeriodStartDate <= asOfDate)
            .Sum(p => p.DepreciationAmount);
    }
}
