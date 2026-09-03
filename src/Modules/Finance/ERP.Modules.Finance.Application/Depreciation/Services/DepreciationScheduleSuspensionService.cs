using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;

namespace ERP.Modules.Finance.Application.Depreciation.Services;

/// <summary>
/// Called by FixedAssetDisposalWorkflowOutcomeHandler immediately after Dispose()/Retire() succeeds
/// (docs/specifications/usecases/finance/DepreciationManagement.md, Lifecycle - Disposal/Retirement
/// suspension, Business Rule 9). No-ops if the Asset was never configured for Depreciation - that is not an
/// error, most Assets in a real ERP tenant may never have an active Schedule.
///
/// Intentionally has no IUnitOfWork/SaveChangesAsync of its own - the caller (e.g.
/// FixedAssetDisposalWorkflowOutcomeHandler) commits once at the end of its own Handle method, through the
/// same scoped FinanceDbContext this service's repository also uses; calling SaveChangesAsync here would
/// commit the caller's still-in-flight FixedAsset changes prematurely.
/// </summary>
public sealed class DepreciationScheduleSuspensionService(IDepreciationScheduleRepository scheduleRepository)
{
    public async Task SuspendForAssetAsync(Guid fixedAssetId, Guid actorId, CancellationToken cancellationToken)
    {
        var schedule = await scheduleRepository.GetActiveByFixedAssetIdAsync(fixedAssetId, cancellationToken);
        if (schedule is null)
        {
            return;
        }

        schedule.Suspend(actorId);
        scheduleRepository.Update(schedule);
    }
}
