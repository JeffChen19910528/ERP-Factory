using ERP.Modules.RfDevice.Application.Sessions.Dtos;
using ERP.Modules.RfDevice.Domain.Sessions;

namespace ERP.Modules.RfDevice.Application.Sessions.Mapping;

public static class RfDeviceSessionMapping
{
    public static RfDeviceSessionDto ToDto(this RfDeviceSession session) => new(
        session.Id, session.DeviceId, session.UserId, session.Status.ToString(), session.StartedAt, session.EndedAt, session.LastHeartbeatAt);
}
