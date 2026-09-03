using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RfDevice.Application.Sessions.Dtos;
using ERP.Modules.RfDevice.Application.Sessions.Services;
using ERP.Modules.RfDevice.Domain.Sessions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using MediatR;

namespace ERP.Modules.RfDevice.Application.Sessions.Queries.GetDeviceOnlineStatus;

/// <summary>Online Status is computed at read time, never stored (Business Rule 3,
/// docs/specifications/usecases/core/RfDeviceFoundation.md) - IsOnline requires an Active Session whose
/// LastHeartbeatAt is within a 2-minute threshold of now.</summary>
public sealed record GetDeviceOnlineStatusQuery(Guid DeviceId) : IQuery<DeviceOnlineStatusDto>;

public sealed class GetDeviceOnlineStatusQueryHandler(IRfDeviceSessionRepository sessionRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetDeviceOnlineStatusQuery, DeviceOnlineStatusDto>
{
    private static readonly TimeSpan OnlineThreshold = TimeSpan.FromMinutes(2);

    public async Task<DeviceOnlineStatusDto> Handle(GetDeviceOnlineStatusQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var session = await sessionRepository.GetActiveByDeviceIdAsync(request.DeviceId, cancellationToken);
        if (session is null || session.CompanyId != companyId)
        {
            return new DeviceOnlineStatusDto(request.DeviceId, false, null, null);
        }

        var isOnline = session.IsOnline(DateTimeOffset.UtcNow, OnlineThreshold);

        return new DeviceOnlineStatusDto(request.DeviceId, isOnline, session.Id, session.LastHeartbeatAt);
    }
}
