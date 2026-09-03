namespace ERP.Modules.Inventory.Application.CycleCounts.Dtos;

public sealed record CycleCountTaskDto(
    Guid Id,
    Guid ProductId,
    string? LotNumber,
    string? BatchNumber,
    decimal SystemQuantity,
    decimal? CountedQuantity,
    decimal? Variance,
    string Status,
    int RecountCount,
    string? Remark);

public sealed record CycleCountPlanDto(
    Guid Id,
    string Code,
    Guid WarehouseId,
    DateOnly PlanDate,
    Guid PlannedBy,
    string PlannedByName,
    string? Remark,
    string Status,
    Guid? WorkflowInstanceId,
    IReadOnlyCollection<CycleCountTaskDto> Tasks);
