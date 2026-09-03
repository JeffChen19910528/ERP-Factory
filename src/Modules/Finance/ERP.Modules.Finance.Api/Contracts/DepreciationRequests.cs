using DepreciationFrequency = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationFrequency;
using DepreciationMethod = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationMethod;
using DepreciationRunScopeType = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRunScopeType;

namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateDepreciationScheduleRequest(
    Guid FixedAssetId, DepreciationMethod Method, decimal ResidualValue, int? UsefulLifeMonths, decimal? DepreciationRate,
    decimal? TotalProductionUnits, DateOnly DepreciationStartDate, DepreciationFrequency Frequency);

public sealed record CreateDepreciationAdjustmentRequest(decimal Amount, string Reason, DateOnly PeriodDate);

public sealed record PreviewDepreciationRunRequest(
    Guid FiscalPeriodId, DateOnly RunDate, DepreciationRunScopeType ScopeType, Guid? ScopeAssetCategoryId, IReadOnlyList<Guid>? ScopeAssetIds,
    IReadOnlyDictionary<Guid, decimal>? ActualUnitsProducedByAssetId);

public sealed record CreateDepreciationRunRequest(
    Guid FiscalPeriodId, DateOnly RunDate, DepreciationRunScopeType ScopeType, Guid? ScopeAssetCategoryId, IReadOnlyList<Guid>? ScopeAssetIds,
    IReadOnlyDictionary<Guid, decimal>? ActualUnitsProducedByAssetId);

public sealed record ReverseDepreciationPeriodRequest(Guid DepreciationScheduleId, DateOnly ReversalPostingDate);
