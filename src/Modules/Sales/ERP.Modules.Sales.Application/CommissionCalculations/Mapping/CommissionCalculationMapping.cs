using ERP.Modules.Sales.Application.CommissionCalculations.Dtos;
using CommissionCalculationAggregate = global::ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation;

namespace ERP.Modules.Sales.Application.CommissionCalculations.Mapping;

public static class CommissionCalculationMapping
{
    public static CommissionCalculationDto ToDto(this CommissionCalculationAggregate calculation) =>
        new(
            calculation.Id,
            calculation.SalesOrderId,
            calculation.SalespersonId,
            calculation.CommissionPlanId,
            calculation.OrderTotal,
            calculation.ComputedAmount,
            calculation.Status.ToString(),
            calculation.RejectionReason,
            calculation.VoidReason,
            calculation.CreatedAt);
}
