using ERP.SharedKernel.Domain;

namespace ERP.Modules.WarehouseManagement.Domain.Bins.Events;

public sealed record BinCreated(Guid BinId, Guid TenantId, Guid CompanyId, Guid WarehouseId, string Code) : DomainEvent;

public sealed record BinUpdated(Guid BinId) : DomainEvent;

public sealed record BinStatusChanged(Guid BinId, BinStatus PreviousStatus, BinStatus NewStatus) : DomainEvent;

public sealed record BinDeleted(Guid BinId) : DomainEvent;
