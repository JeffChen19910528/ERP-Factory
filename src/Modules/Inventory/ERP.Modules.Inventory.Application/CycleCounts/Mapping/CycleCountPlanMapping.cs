using ERP.Modules.Inventory.Application.CycleCounts.Dtos;
using CycleCountPlanAggregate = global::ERP.Modules.Inventory.Domain.CycleCounts.CycleCountPlan;

namespace ERP.Modules.Inventory.Application.CycleCounts.Mapping;

public static class CycleCountPlanMapping
{
    public static CycleCountPlanDto ToDto(this CycleCountPlanAggregate plan) => new(
        plan.Id,
        plan.Code,
        plan.WarehouseId,
        plan.PlanDate,
        plan.PlannedBy,
        plan.PlannedByName,
        plan.Remark,
        plan.Status.ToString(),
        plan.WorkflowInstanceId,
        plan.Tasks.Select(t => new CycleCountTaskDto(
            t.Id, t.ProductId, t.LotNumber, t.BatchNumber, t.SystemQuantity, t.CountedQuantity, t.Variance,
            t.Status.ToString(), t.RecountCount, t.Remark)).ToArray());

    public static CountSheetDto ToCountSheetDto(this CycleCountPlanAggregate plan) => new(
        plan.Id,
        plan.Code,
        plan.WarehouseId,
        plan.PlanDate,
        plan.Tasks.Select(t => new CountSheetLineDto(t.Id, t.ProductId, t.LotNumber, t.BatchNumber, t.Status.ToString())).ToArray());
}
