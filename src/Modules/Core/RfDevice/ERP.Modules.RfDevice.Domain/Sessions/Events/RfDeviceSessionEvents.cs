using ERP.SharedKernel.Domain;

namespace ERP.Modules.RfDevice.Domain.Sessions.Events;

public sealed record RfDeviceSessionStarted(Guid RfDeviceSessionId, Guid TenantId, Guid CompanyId, Guid DeviceId, Guid UserId) : DomainEvent;

public sealed record RfDeviceSessionEnded(Guid RfDeviceSessionId, Guid DeviceId) : DomainEvent;

public sealed record RfDeviceSessionHeartbeatRecorded(Guid RfDeviceSessionId, DateTimeOffset HeartbeatAt) : DomainEvent;
