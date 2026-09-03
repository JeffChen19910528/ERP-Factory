using Microsoft.EntityFrameworkCore;
using IRfDeviceRepository = global::ERP.Modules.RfDevice.Domain.Devices.IRfDeviceRepository;
using RfDeviceAggregate = global::ERP.Modules.RfDevice.Domain.Devices.RfDevice;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.RfDevice.Infrastructure.Persistence.Repositories;

public sealed class RfDeviceRepository(RfDeviceDbContext dbContext) : EfRepository<RfDeviceAggregate, Guid>(dbContext), IRfDeviceRepository
{
    public async Task<bool> ExistsWithCodeAsync(Guid companyId, string deviceCode, CancellationToken cancellationToken = default)
    {
        var normalized = deviceCode.Trim().ToUpperInvariant();
        return await dbContext.RfDevices.AnyAsync(d => d.CompanyId == companyId && d.DeviceCode == normalized, cancellationToken);
    }

}
