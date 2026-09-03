using Microsoft.EntityFrameworkCore;
using IRfScanCommandRepository = global::ERP.Modules.RfDevice.Domain.ScanCommands.IRfScanCommandRepository;
using RfScanCommandAggregate = global::ERP.Modules.RfDevice.Domain.ScanCommands.RfScanCommand;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.RfDevice.Infrastructure.Persistence.Repositories;

public sealed class RfScanCommandRepository(RfDeviceDbContext dbContext) : EfRepository<RfScanCommandAggregate, Guid>(dbContext), IRfScanCommandRepository
{
    public async override Task<RfScanCommandAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.RfScanCommands.Include(c => c.ParsedFields).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<RfScanCommandAggregate?> GetByClientScanIdAsync(Guid deviceId, Guid clientScanId, CancellationToken cancellationToken = default) =>
        await dbContext.RfScanCommands.Include(c => c.ParsedFields)
            .FirstOrDefaultAsync(c => c.DeviceId == deviceId && c.ClientScanId == clientScanId, cancellationToken);

}
