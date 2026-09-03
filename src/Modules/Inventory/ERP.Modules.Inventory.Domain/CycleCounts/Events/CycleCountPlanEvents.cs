using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.CycleCounts.Events;

public sealed record CycleCountPlanCreated(Guid CycleCountPlanId, Guid TenantId, Guid CompanyId, string Code, Guid WarehouseId) : DomainEvent;

public sealed record CycleCountPlanSubmitted(Guid CycleCountPlanId) : DomainEvent;

public sealed record CycleCountPlanApproved(Guid CycleCountPlanId) : DomainEvent;

public sealed record CycleCountPlanCompleted(Guid CycleCountPlanId, Guid TenantId, Guid PlannedBy) : DomainEvent;

public sealed record CycleCountPlanCancelled(Guid CycleCountPlanId, Guid TenantId, Guid PlannedBy) : DomainEvent;
