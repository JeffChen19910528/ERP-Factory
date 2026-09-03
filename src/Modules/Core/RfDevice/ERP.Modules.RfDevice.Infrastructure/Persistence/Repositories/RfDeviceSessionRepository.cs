using ERP.Modules.RfDevice.Domain.Sessions;
using Microsoft.EntityFrameworkCore;
using IRfDeviceSessionRepository = global::ERP.Modules.RfDevice.Domain.Sessions.IRfDeviceSessionRepository;
using RfDeviceSessionAggregate = global::ERP.Modules.RfDevice.Domain.Sessions.RfDeviceSession;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.RfDevice.Infrastructure.Persistence.Repositories;

public sealed class RfDeviceSessionRepository(RfDeviceDbContext dbContext) : EfRepository<RfDeviceSessionAggregate, Guid>(dbContext), IRfDeviceSessionRepository
{
    public async Task<RfDeviceSessionAggregate?> GetActiveByDeviceIdAsync(Guid deviceId, CancellationToken cancellationToken = default) =>
        await dbContext.RfDeviceSessions.FirstOrDefaultAsync(
            s => s.DeviceId == deviceId && s.Status == RfDeviceSessionStatus.Active, cancellationToken);

}
