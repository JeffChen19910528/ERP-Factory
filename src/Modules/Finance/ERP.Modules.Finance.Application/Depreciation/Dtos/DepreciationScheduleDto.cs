namespace ERP.Modules.Finance.Application.Depreciation.Dtos;

public sealed record DepreciationSchedulePeriodDto(
    Guid Id, int PeriodNumber, Guid FiscalPeriodId, DateOnly PeriodStartDate, DateOnly? PeriodEndDate, decimal DepreciationAmount,
    decimal AccumulatedDepreciationAsOf, decimal NetBookValueAsOf, decimal? ActualUnitsProduced, string Status, Guid? DepreciationRunId,
    Guid? VoucherId, bool IsAdjustment, string? AdjustmentReason);

public sealed record DepreciationScheduleDto(
    Guid Id, Guid FixedAssetId, Guid AssetCategoryId, string Method, decimal DepreciableBase, decimal ResidualValue, int? UsefulLifeMonths,
    decimal? DepreciationRate, decimal? TotalProductionUnits, DateOnly DepreciationStartDate, DateOnly? DepreciationEndDate, string Frequency,
    string Status, decimal AccumulatedDepreciation, decimal NetBookValue, IReadOnlyList<DepreciationSchedulePeriodDto> Periods);
