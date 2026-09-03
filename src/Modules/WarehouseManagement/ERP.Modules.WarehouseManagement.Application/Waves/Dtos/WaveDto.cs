namespace ERP.Modules.WarehouseManagement.Application.Waves.Dtos;

public sealed record WaveLineDto(Guid Id, Guid PickListId, Guid ShipmentId);

public sealed record WaveDto(
    Guid Id,
    Guid WarehouseId,
    string Priority,
    string Status,
    string? Remark,
    IReadOnlyCollection<WaveLineDto> Lines);

public sealed record WaveHistoryEntryDto(Guid Id, string EventType, string Detail, DateTimeOffset OccurredAt, Guid? ActorId);

/// <summary>One computed grouped row of GetWaveConsolidatedLinesQuery (Business Rule 5, docs/specifications/
/// usecases/warehouse/WavePicking.md) - never persisted, always aggregated at query time from Picking's own
/// already-existing PickListLine rows.</summary>
public sealed record WaveConsolidatedLineDto(
    Guid ProductId,
    Guid? SuggestedBinId,
    decimal TotalRequestedQuantity,
    IReadOnlyCollection<Guid> ContributingShipmentIds,
    IReadOnlyCollection<Guid> ContributingPickListLineIds);

/// <summary>One Zone's worth of GetWaveZonePickViewQuery rows (Amendment, Business Rule 13, docs/
/// specifications/usecases/warehouse/WavePicking.md) - the same Consolidated Pick view rows, grouped by the
/// resolved Bin's own ZoneCode. Zone is the literal string "Unassigned" for rows whose SuggestedBinId is null
/// (Manual-strategy Lines never resolve one), never dropped.</summary>
public sealed record WaveZoneGroupDto(string Zone, IReadOnlyCollection<WaveConsolidatedLineDto> Lines);

/// <summary>One row of GetWaveRouteQuery's suggested pick sequence (Amendment, Business Rule 14) - the same
/// Consolidated Pick view row plus the resolved Bin's own location path, for display. BinCode/Zone/Aisle/
/// Rack/Shelf are null for rows with no resolved SuggestedBinId (Manual strategy), which sort last.</summary>
public sealed record WaveRouteLineDto(
    WaveConsolidatedLineDto Line,
    string? BinCode,
    string? ZoneCode,
    string? AisleCode,
    string? RackCode,
    string? ShelfCode);
