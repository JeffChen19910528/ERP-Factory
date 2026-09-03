namespace ERP.Modules.Finance.Domain.Depreciation;

/// <summary>Application-layer-computed input (from a Preview) that <see cref="DepreciationRun.Create"/>
/// snapshots into one owned <see cref="DepreciationRunLine"/> per Asset in Scope.</summary>
public sealed record DepreciationRunLineInput(
    Guid FixedAssetId, Guid DepreciationScheduleId, Guid? DepreciationSchedulePeriodId, decimal DepreciationAmount,
    DepreciationRunLineOutcome Outcome, string? SkipReason, string? FailureReason);
