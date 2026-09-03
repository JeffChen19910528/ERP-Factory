using ERP.SharedKernel.Domain;

namespace ERP.Modules.RfDevice.Domain.Devices.Events;

public sealed record RfDeviceRegistered(Guid RfDeviceId, Guid TenantId, Guid CompanyId, string DeviceCode, RfDeviceType DeviceType) : DomainEvent;

public sealed record RfDeviceUpdated(Guid RfDeviceId) : DomainEvent;

public sealed record RfDeviceStatusChanged(Guid RfDeviceId, RfDeviceStatus NewStatus) : DomainEvent;

public sealed record RfDeviceAssigned(Guid RfDeviceId, Guid? AssignedToUserId, Guid? AssignedToWarehouseId) : DomainEvent;

public sealed record RfDeviceUnassigned(Guid RfDeviceId) : DomainEvent;
