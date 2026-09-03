using ERP.Modules.Inventory.Application.CycleCounts.Commands.CreateCycleCountPlan;

namespace ERP.Modules.Inventory.Api.Contracts;

public sealed record CreateCycleCountPlanRequest(
    Guid WarehouseId, DateOnly PlanDate, string? Remark, IReadOnlyCollection<CreateCycleCountTaskInput> Tasks);

public sealed record RecordPhysicalCountRequest(decimal CountedQuantity, string? Remark);
