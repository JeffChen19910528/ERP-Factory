using ERP.SharedKernel.Domain;

namespace ERP.Modules.Warehouse.Domain.Warehouses.Events;

public sealed record WarehouseCreated(Guid WarehouseId, Guid TenantId, Guid CompanyId, string Code, string Name) : DomainEvent;

public sealed record WarehouseUpdated(Guid WarehouseId) : DomainEvent;

public sealed record WarehouseActivated(Guid WarehouseId) : DomainEvent;

public sealed record WarehouseDeactivated(Guid WarehouseId) : DomainEvent;

public sealed record WarehouseArchived(Guid WarehouseId) : DomainEvent;

public sealed record WarehouseSetAsDefault(Guid WarehouseId) : DomainEvent;
