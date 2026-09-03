using ERP.Modules.Finance.Application.Depreciation.Dtos;
using DepreciationRunAggregate = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRun;
using DepreciationRunLineAggregate = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRunLine;
using DepreciationScheduleAggregate = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationSchedule;
using DepreciationSchedulePeriodAggregate = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationSchedulePeriod;

namespace ERP.Modules.Finance.Application.Depreciation.Mapping;

public static class DepreciationMapping
{
    public static DepreciationSchedulePeriodDto ToDto(this DepreciationSchedulePeriodAggregate period) =>
        new(
            period.Id, period.PeriodNumber, period.FiscalPeriodId, period.PeriodStartDate, period.PeriodEndDate, period.DepreciationAmount,
            period.AccumulatedDepreciationAsOf, period.NetBookValueAsOf, period.ActualUnitsProduced, period.Status.ToString(),
            period.DepreciationRunId, period.VoucherId, period.IsAdjustment, period.AdjustmentReason);

    public static DepreciationScheduleDto ToDto(this DepreciationScheduleAggregate schedule) =>
        new(
            schedule.Id, schedule.FixedAssetId, schedule.AssetCategoryId, schedule.Method.ToString(), schedule.DepreciableBase,
            schedule.ResidualValue, schedule.UsefulLifeMonths, schedule.DepreciationRate, schedule.TotalProductionUnits,
            schedule.DepreciationStartDate, schedule.DepreciationEndDate, schedule.Frequency.ToString(), schedule.Status.ToString(),
            schedule.AccumulatedDepreciation, schedule.NetBookValue, schedule.Periods.Select(p => p.ToDto()).ToList());

    public static DepreciationRunLineDto ToDto(this DepreciationRunLineAggregate line) =>
        new(
            line.Id, line.FixedAssetId, line.DepreciationScheduleId, line.DepreciationSchedulePeriodId, line.DepreciationAmount,
            line.Outcome.ToString(), line.SkipReason, line.FailureReason, line.VoucherId);

    public static DepreciationRunDto ToDto(this DepreciationRunAggregate run) =>
        new(
            run.Id, run.RunNumber, run.FiscalPeriodId, run.RunDate, run.ScopeType.ToString(), run.ScopeAssetCategoryId, run.ScopeAssetIds,
            run.Status.ToString(), run.WorkflowInstanceId, run.RejectionReason, run.Lines.Select(l => l.ToDto()).ToList());
}
