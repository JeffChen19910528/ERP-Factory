namespace ERP.Modules.RfDevice.Application.Sessions.Dtos;

public sealed record RfDeviceSessionDto(
    Guid Id,
    Guid DeviceId,
    Guid UserId,
    string Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    DateTimeOffset LastHeartbeatAt);

public sealed record DeviceOnlineStatusDto(Guid DeviceId, bool IsOnline, Guid? ActiveSessionId, DateTimeOffset? LastHeartbeatAt);
