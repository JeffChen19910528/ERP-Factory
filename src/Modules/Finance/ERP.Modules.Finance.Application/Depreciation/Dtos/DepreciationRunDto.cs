namespace ERP.Modules.Finance.Application.Depreciation.Dtos;

public sealed record DepreciationRunLineDto(
    Guid Id, Guid FixedAssetId, Guid DepreciationScheduleId, Guid? DepreciationSchedulePeriodId, decimal DepreciationAmount, string Outcome,
    string? SkipReason, string? FailureReason, Guid? VoucherId);

public sealed record DepreciationRunDto(
    Guid Id, string RunNumber, Guid FiscalPeriodId, DateOnly RunDate, string ScopeType, Guid? ScopeAssetCategoryId,
    IReadOnlyList<Guid> ScopeAssetIds, string Status, Guid? WorkflowInstanceId, string? RejectionReason,
    IReadOnlyList<DepreciationRunLineDto> Lines);

/// <summary>A single Preview line, computed but never persisted (PreviewDepreciationRunQuery) - separate from
/// DepreciationRunLineDto so Preview never implies a stored Id.</summary>
public sealed record DepreciationRunPreviewLineDto(
    Guid FixedAssetId, Guid DepreciationScheduleId, Guid? DepreciationSchedulePeriodId, decimal DepreciationAmount, string Outcome,
    string? SkipReason, string? FailureReason);

public sealed record DepreciationRunPreviewDto(
    Guid FiscalPeriodId, DateOnly RunDate, string ScopeType, Guid? ScopeAssetCategoryId, IReadOnlyList<Guid> ScopeAssetIds,
    IReadOnlyList<DepreciationRunPreviewLineDto> Lines);
