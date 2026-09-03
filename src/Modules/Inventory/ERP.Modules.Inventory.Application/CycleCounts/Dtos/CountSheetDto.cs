namespace ERP.Modules.Inventory.Application.CycleCounts.Dtos;

/// <summary>A field-ready projection of a Plan's own Tasks - not a separate persisted aggregate (see
/// docs/specifications/usecases/inventory/CycleCount.md's "Count Sheet is not a separate persisted
/// aggregate" rule). Line shape deliberately omits Variance/CountedQuantity (those belong to
/// CycleCountPlanDto's own Tasks once counting has happened) - a Count Sheet is what a counter takes into
/// the field before counting.</summary>
public sealed record CountSheetLineDto(Guid TaskId, Guid ProductId, string? LotNumber, string? BatchNumber, string Status);

public sealed record CountSheetDto(Guid CycleCountPlanId, string Code, Guid WarehouseId, DateOnly PlanDate, IReadOnlyCollection<CountSheetLineDto> Lines);
