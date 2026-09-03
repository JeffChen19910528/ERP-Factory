namespace ERP.Modules.Sales.Application.CommissionCalculations.Dtos;

public sealed record CommissionCalculationDto(
    Guid Id,
    Guid SalesOrderId,
    Guid SalespersonId,
    Guid CommissionPlanId,
    decimal OrderTotal,
    decimal ComputedAmount,
    string Status,
    string? RejectionReason,
    string? VoidReason,
    DateTimeOffset CreatedAt);
