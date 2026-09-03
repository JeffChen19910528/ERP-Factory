using ERP.Modules.Finance.Application.Depreciation.Dtos;
using DepreciationCalculationService = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationCalculationService;
using DepreciationMethod = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationMethod;
using DepreciationRunLineOutcome = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRunLineOutcome;
using DepreciationRunScopeType = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRunScopeType;
using DepreciationScheduleAggregate = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationSchedule;
using DepreciationScheduleStatus = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationScheduleStatus;
using DepreciationSchedulePeriodStatus = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationSchedulePeriodStatus;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;

namespace ERP.Modules.Finance.Application.Depreciation.Services;

/// <summary>
/// Shared, read-only eligibility scan used by both PreviewDepreciationRunQuery (no persistence) and
/// CreateDepreciationRunCommand (persists the Draft Run + Lines from this same computation) -
/// docs/specifications/usecases/finance/DepreciationManagement.md, Lifecycle - "Preview a Run computes, for
/// every eligible Asset in Scope, what would post... without persisting a Voucher or advancing any Schedule
/// Period's own Status - read-only against the calculation engine, safe to call repeatedly."
/// </summary>
public sealed class DepreciationRunPreviewService(IDepreciationScheduleRepository scheduleRepository)
{
    public async Task<DepreciationRunPreviewDto> PreviewAsync(
        Guid companyId, Guid fiscalPeriodId, DateOnly runDate, DepreciationRunScopeType scopeType, Guid? scopeAssetCategoryId,
        IReadOnlyList<Guid> scopeAssetIds, IReadOnlyDictionary<Guid, decimal>? actualUnitsProducedByAssetId, CancellationToken cancellationToken)
    {
        var assetCategoryFilter = scopeType == DepreciationRunScopeType.AssetCategory ? scopeAssetCategoryId : null;
        var explicitAssetFilter = scopeType == DepreciationRunScopeType.ExplicitAssets ? scopeAssetIds : null;

        var schedules = await scheduleRepository.GetEligibleForRunAsync(companyId, assetCategoryFilter, explicitAssetFilter, cancellationToken);

        var lines = new List<DepreciationRunPreviewLineDto>();

        foreach (var schedule in schedules)
        {
            lines.Add(BuildLine(schedule, actualUnitsProducedByAssetId));
        }

        return new DepreciationRunPreviewDto(fiscalPeriodId, runDate, scopeType.ToString(), scopeAssetCategoryId, scopeAssetIds, lines);
    }

    private static DepreciationRunPreviewLineDto BuildLine(
        DepreciationScheduleAggregate schedule, IReadOnlyDictionary<Guid, decimal>? actualUnitsProducedByAssetId)
    {
        if (schedule.Status == DepreciationScheduleStatus.FullyDepreciated)
        {
            return new DepreciationRunPreviewLineDto(
                schedule.FixedAssetId, schedule.Id, null, 0m, DepreciationRunLineOutcome.Skipped.ToString(), "Schedule is fully depreciated.", null);
        }

        var nextPeriod = schedule.Periods
            .Where(p => p.Status == DepreciationSchedulePeriodStatus.Scheduled)
            .OrderBy(p => p.PeriodNumber)
            .FirstOrDefault();

        if (nextPeriod is null)
        {
            return new DepreciationRunPreviewLineDto(
                schedule.FixedAssetId, schedule.Id, null, 0m, DepreciationRunLineOutcome.Skipped.ToString(), "No Scheduled period is available to post.", null);
        }

        if (schedule.Method == DepreciationMethod.UnitsOfProduction)
        {
            if (actualUnitsProducedByAssetId is null || !actualUnitsProducedByAssetId.TryGetValue(schedule.FixedAssetId, out var actualUnits))
            {
                return new DepreciationRunPreviewLineDto(
                    schedule.FixedAssetId, schedule.Id, nextPeriod.Id, 0m, DepreciationRunLineOutcome.Skipped.ToString(),
                    "No production reported for this period.", null);
            }

            var remaining = (schedule.DepreciableBase - schedule.ResidualValue) - schedule.AccumulatedDepreciation;
            var amount = DepreciationCalculationService.UnitsOfProductionAmount(
                schedule.DepreciableBase, schedule.ResidualValue, actualUnits, schedule.TotalProductionUnits ?? 0m, remaining);

            return new DepreciationRunPreviewLineDto(
                schedule.FixedAssetId, schedule.Id, nextPeriod.Id, amount, DepreciationRunLineOutcome.Eligible.ToString(), null, null);
        }

        return new DepreciationRunPreviewLineDto(
            schedule.FixedAssetId, schedule.Id, nextPeriod.Id, nextPeriod.DepreciationAmount, DepreciationRunLineOutcome.Eligible.ToString(), null, null);
    }
}
