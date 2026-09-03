namespace ERP.Modules.Finance.Application.Depreciation.Dtos;

/// <summary>Every DepreciationSchedulePeriod across every Schedule (including Superseded ones) ever created
/// for one FixedAsset - GetDepreciationHistoryQuery's own result shape.</summary>
public sealed record DepreciationHistoryDto(Guid FixedAssetId, IReadOnlyList<DepreciationScheduleDto> Schedules);
