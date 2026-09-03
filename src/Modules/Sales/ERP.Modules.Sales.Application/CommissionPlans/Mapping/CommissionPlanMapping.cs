using ERP.Modules.Sales.Application.CommissionPlans.Dtos;
using CommissionPlanAggregate = global::ERP.Modules.Sales.Domain.CommissionPlans.CommissionPlan;

namespace ERP.Modules.Sales.Application.CommissionPlans.Mapping;

public static class CommissionPlanMapping
{
    public static CommissionPlanDto ToDto(this CommissionPlanAggregate plan) =>
        new(
            plan.Id,
            plan.Code,
            plan.Name,
            plan.SalespersonId,
            plan.SalespersonCategory,
            plan.EffectiveFrom,
            plan.EffectiveTo,
            plan.Priority,
            plan.Tiers.Select(t => new CommissionRateTierDto(t.FromAmount, t.ToAmount, t.RatePercentage)).ToArray(),
            plan.Status.ToString(),
            plan.Version,
            plan.PreviousVersionId,
            plan.RuleDefinitionId,
            plan.CreatedAt);
}
