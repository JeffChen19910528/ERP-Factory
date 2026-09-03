using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.CommissionCalculations.Events;

public sealed record CommissionCalculationCreated(
    Guid CommissionCalculationId, Guid TenantId, Guid CompanyId, Guid SalesOrderId, Guid SalespersonId,
    Guid CommissionPlanId, decimal ComputedAmount) : DomainEvent;

public sealed record CommissionCalculationApproved(Guid CommissionCalculationId, decimal ComputedAmount) : DomainEvent;

public sealed record CommissionCalculationRejected(Guid CommissionCalculationId, string Reason) : DomainEvent;

public sealed record CommissionCalculationSettled(Guid CommissionCalculationId) : DomainEvent;

public sealed record CommissionCalculationVoided(Guid CommissionCalculationId, string Reason) : DomainEvent;
